using System;
using System.Linq;
using System.Drawing;

sealed record AccentColor(string Id, string Name, Color Fill)
{
    public static readonly AccentColor Default = new("lilac", "Lilla", Color.FromArgb(203, 185, 245));
    public static readonly AccentColor[] Choices =
    [
        Default,
        new("blue", "Blå", Color.FromArgb(160, 204, 255)),
        new("mint", "Mint", Color.FromArgb(160, 222, 187)),
        new("rose", "Rosa", Color.FromArgb(245, 180, 211)),
        new("peach", "Fersken", Color.FromArgb(255, 188, 161)),
        new("gold", "Gul", Color.FromArgb(255, 221, 144))
    ];

    public static AccentColor Find(string? id) => Choices.FirstOrDefault(color => color.Id == id) ?? Default;

    public Color Blend(Color background, double fraction) => Color.FromArgb(
        Mix(background.R, Fill.R, fraction),
        Mix(background.G, Fill.G, fraction),
        Mix(background.B, Fill.B, fraction));

    static int Mix(int background, int accent, double fraction) =>
        (int)Math.Round(background + (accent - background) * fraction);
}
