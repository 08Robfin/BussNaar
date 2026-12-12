using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

record Route(string Name, [property: JsonPropertyName("stop_id")] string Id,
             string Line, string Dest, string Stop = "")
{
    public bool Valid => !string.IsNullOrWhiteSpace(Line) && !string.IsNullOrWhiteSpace(Dest)
        && Id?.StartsWith("NSR:StopPlace:") == true;
}
record Settings(Route? Route = null, bool? Dark = null, string? Accent = null);
record Stop(string Id, string Name);
record Departure(string Line, string Dest, DateTimeOffset At, bool Live)
{
    public int Minutes(DateTimeOffset now) => Math.Max(0, (int)(At-now).TotalMinutes);
    public bool Matches(Route route) => Line.Equals(route.Line, StringComparison.OrdinalIgnoreCase)
        && Dest.Equals(route.Dest, StringComparison.OrdinalIgnoreCase);
}

static class Entur
{
    static readonly HttpClient client = new() { Timeout = TimeSpan.FromSeconds(12) };
    static Entur() => client.DefaultRequestHeaders.Add("ET-Client-Name","student_vennesla-bussnaar_app");

    static string Field(JsonElement item, params string[] path)
    {
        foreach (var part in path)
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty(part, out item)) return "";
        return item.ValueKind == JsonValueKind.String ? item.GetString()!.Trim() : "";
    }

    public static async Task<Stop[]> Search(string query, CancellationToken token)
    {
        var url = "https://api.entur.io/geocoder/v1/autocomplete?lang=no&layers=venue&text=";
        var data = await client.GetFromJsonAsync<JsonElement>(url + Uri.EscapeDataString(query), token);
        return data.GetProperty("features").EnumerateArray().Select(f => {
            var p = f.GetProperty("properties");
            var id = Field(p,"id");
            var name = Field(p,"name");
            var area = Field(p,"locality");
            return new Stop(id.Length > 0 ? id : Field(f,"id"),
                area.Length > 0 && area != name ? $"{name}, {area}" : name);
        }).Where(s => s.Id.StartsWith("NSR:StopPlace:") && s.Name.Length > 0)
          .DistinctBy(s => s.Id).ToArray();
    }

    const string Query = """
        query Departures($id: String!) {
          stopPlace(id: $id) {
            estimatedCalls(timeRange:86400, numberOfDepartures:150) {
              expectedDepartureTime realtime cancellation
              destinationDisplay { frontText }
              serviceJourney { journeyPattern { line { publicCode } } }
            }
          }
        }
        """;

    public static async Task<Departure[]> Calls(string id, CancellationToken token)
    {
        using var response = await client.PostAsJsonAsync("https://api.entur.io/journey-planner/v3/graphql",
            new { query = Query, variables = new { id } }, token);
        response.EnsureSuccessStatusCode();
        return Decode(await response.Content.ReadFromJsonAsync<JsonElement>(token));
    }

    internal static Departure[] Decode(JsonElement data)
    {
        if (data.TryGetProperty("errors", out _)) throw new JsonException("Entur query failed");
        var calls = data.GetProperty("data").GetProperty("stopPlace").GetProperty("estimatedCalls");
        var results = new List<Departure>();
        foreach (var c in calls.EnumerateArray())
        {
            if (c.TryGetProperty("cancellation", out var cancel) && cancel.ValueKind == JsonValueKind.True) continue;
            var line = Field(c,"serviceJourney","journeyPattern","line","publicCode");
            var dest = Field(c,"destinationDisplay","frontText");
            if (line.Length > 0 && dest.Length > 0 && DateTimeOffset.TryParse(Field(c,"expectedDepartureTime"),out var at))
                results.Add(new(line,dest,at,c.TryGetProperty("realtime",out var live) && live.ValueKind == JsonValueKind.True));
        }
        return results.OrderBy(c => c.At).ToArray();
    }
}
