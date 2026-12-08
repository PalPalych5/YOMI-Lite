using Avalonia.Media;

namespace YomiLite.Rendering.Renderers;

public sealed class ArenaPalette
{
    public static ArenaPalette Default { get; } =
        new("#1C2530", "#19212B", "#48576A", "#73839A", "#AAB5C4", "#69B7FF", "#FF7070");

    public static ArenaPalette Black { get; } =
        new("#141414", "#0D0D0D", "#353535", "#707070", "#B0B0B0", "#79C5FF", "#FF7F88");

    public static ArenaPalette Light { get; } =
        new("#EAEAE6", "#E4E4DF", "#C7C7BF", "#62665F", "#494D46", "#14587B", "#912E48");

    private ArenaPalette(string background, string outside, string grid, string wall, string floor,
        string playerOne, string playerTwo)
    {
        Background = Brush(background);
        Outside = Brush(outside);
        Grid = new Pen(Brush(grid), 0.7);
        Ground = new Pen(Brush(wall), 1);
        Wall = new Pen(Brush(wall), 1, new DashStyle([4, 4], 0));
        Boundary = new Pen(Brush(floor), 1.5);
        PlayerOne = Brush(playerOne);
        PlayerTwo = Brush(playerTwo);
    }

    internal IBrush Background { get; }
    internal IBrush Outside { get; }
    internal Pen Grid { get; }
    internal Pen Ground { get; }
    internal Pen Wall { get; }
    internal Pen Boundary { get; }
    internal IBrush PlayerOne { get; }
    internal IBrush PlayerTwo { get; }

    private static IBrush Brush(string color) => new SolidColorBrush(Color.Parse(color));
}
