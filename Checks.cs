using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

sealed partial class Program
{
    static class Checks
    {
        public static int Run()
        {
            try {
                var config = JsonSerializer.Deserialize<Settings>("""
                    {"route":{"name":"Hjem","stop_id":"NSR:StopPlace:123","line":"10","dest":"Sentrum"}}
                    """,json)!;
                var route=config.Route!;
                var now=DateTimeOffset.Parse("2026-12-12T12:00:00+01:00");
                var sample=JsonSerializer.SerializeToElement(new {data=new { stopPlace=new {
                    estimatedCalls=Enumerable.Range(1,8).Select(i=>new {
                        expectedDepartureTime=now.AddMinutes(i),realtime=true,cancellation=i==2,
                        destinationDisplay=new {frontText=i==3?"Vest":"Sentrum"},
                        serviceJourney=new {journeyPattern=new {line=new {publicCode=i==4?"11":"10"}}}
                    }).Reverse()
                }}});
                var list=Entur.Decode(sample).Where(c=>c.Matches(route)).ToArray();
                if(!route.Valid || config.Dark!=null || !list.Select(c=>c.Minutes(now)).SequenceEqual(new[]{1,5,6,7,8}))
                    throw new Exception("Route or departure test failed");
                var app=new Program { saved=config,draft=route,ShutdownMode=ShutdownMode.OnExplicitShutdown };
                app.UpdateTrayIcon("4", false, AccentColor.Default);
                using var lightIcon = app.tray.Icon!.ToBitmap();
                app.UpdateTrayIcon("4", true, AccentColor.Default);
                using var darkIcon = app.tray.Icon!.ToBitmap();
                var mint = AccentColor.Find("mint");
                app.UpdateTrayIcon("4", true, mint);
                using var mintIcon = app.tray.Icon!.ToBitmap();
                if (lightIcon.GetPixel(2, 2).A != 0 || darkIcon.GetPixel(2, 2).A != 0
                    || lightIcon.GetPixel(9, 32) == darkIcon.GetPixel(9, 32)
                    || darkIcon.GetPixel(9, 32) == mintIcon.GetPixel(9, 32))
                    throw new Exception("Tray icon corners, theme or accent switch failed");
                var chosen = JsonSerializer.Deserialize<Settings>(
                    JsonSerializer.Serialize(config with { Accent = mint.Id }, json), json);
                if (AccentColor.Find(config.Accent) != AccentColor.Default || AccentColor.Find(chosen?.Accent) != mint)
                    throw new Exception("Accent migration or persistence failed");
                var departing = new Departure("10", "Sentrum", now.AddMinutes(38), true);
                string minutes = TrayNumber(departing.Minutes(now));
                app.UpdateTrayIcon(minutes, true, mint);
                using var countdown = app.tray.Icon!.ToBitmap();
                bool HasDigit(int startX) => Enumerable.Range(startX, 14).Any(x =>
                    Enumerable.Range(12, 40).Any(y => countdown.GetPixel(x, y).ToArgb() == mint.Fill.ToArgb()));
                if (minutes != "38" || !HasDigit(7) || !HasDigit(43))
                    throw new Exception("Tray icon did not draw both digits of the 38-minute countdown");
                if (TrayNumber(99) != "99" || TrayNumber(100) != LongWaitIcon || TrayNumber(157) != LongWaitIcon)
                    throw new Exception("Long waits must show the clock starting at 100 minutes");
                app.UpdateTrayIcon(TrayNumber(157), true, mint);
                using var longWait = app.tray.Icon!.ToBitmap();
                if (longWait.GetPixel(32, 15).ToArgb() != mint.Fill.ToArgb())
                    throw new Exception("Tray icon did not draw the clock for a long wait");
                app.tray.Icon?.Dispose();
                app.tray.Dispose();
                app.Create(false);
                app.Page(0);
                app.Snapshot("welcome");
                app.dark=true;
                app.accent=mint;
                app.Page(1);
                app.Snapshot("theme");
                app.Page(4);
                app.Snapshot("confirm");
                app.Create(true); app.dark=true;
                app.body=new(){Margin=new Thickness(22)};
                app.window!.Content=app.body;
                app.fetched=now;
                app.ShowCalls(route,list,now,"");
                app.Snapshot("board");
                app.Shutdown();
                return 0;
            } catch(Exception ex) { File.WriteAllText("check-error.txt",ex.ToString()); return 1; }
        }
    }

    void Snapshot(string name)
    {
        var element=(FrameworkElement)window!.Content;
        var size=new Size(window.Width-18,window.Height-40);
        window.Content = null;
        var frame = new System.Windows.Controls.Border { Background = Ground, Child = element };
        try
        {
            frame.Measure(size);
            frame.Arrange(new Rect(size));
            frame.UpdateLayout();
            var bitmap=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);
            bitmap.Render(frame);
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream=File.Create(name+".png");
            encoder.Save(stream);
        }
        finally
        {
            frame.Child = null;
            window.Content = element;
        }
    }
}
