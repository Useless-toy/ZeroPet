global using System;
global using System.Collections.Generic;
global using System.Linq;
global using System.IO;
global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Media;
global using System.Windows.Media.Imaging;
global using System.Windows.Input;
global using System.Windows.Threading;
global using System.Globalization;
global using static System.Math;
global using WF = System.Windows.Forms;
global using DP = System.Drawing.Point;
global using DR = System.Drawing.Rectangle;
using System.Windows.Media.Effects;

namespace ZeroPet;

public enum Act
{
    Idle, Wave, Pat, Wink, Hug, Eat, Tea, Read, Sleep, Dance, Jump, Walk, Lift, Shock, Star, Think, Sad, Sit, Cheer, Focus, Game, Spin, Yawn, Sprout
}
public record struct Pose(Act A, double Time = 0, double X = 0, double Y = 0, int Suit = 0, double Elapsed = 0, double Talk = 0, bool Still = false, int Accessory = 0, double Speed = 0, int Direction = 1);
public partial class Art
{
    public const int W = 320, H = 360;
    static readonly Dictionary<string, Brush> brushes = new();
    static readonly Dictionary<(string, double), Pen> pens = new();
    static readonly Dictionary<string, Geometry> paths = new();
    static Color C(string hex) => (Color)ColorConverter.ConvertFromString("#" + hex);
    public static Brush Ink(string color)
    {
        if (brushes.TryGetValue(color, out var b))
            return b;
        var codes = color.TrimStart('!', '~').Split('/');
        if (codes.Length == 1)
            b = new SolidColorBrush(C(codes[0]));
        else
        {
            var grad = new GradientStopCollection();
            for (int i = 0; i < codes.Length; i++)
                grad.Add(new(C(codes[i]), (double)i / (codes.Length - 1)));
            b = color.StartsWith('~') ? new RadialGradientBrush(grad) :
                new LinearGradientBrush(grad, new Point(0, 0), color.StartsWith('!') ? new Point(1, 0) : new Point(0, 1));
        }
        b.Freeze();
        brushes[color] = b;
        return b;
    }
    static Pen? Stroke(string? c, double n)
    {
        if (c == null || n == 0)
            return null;
        if (!pens.TryGetValue((c, n), out var p))
        {
            p = new Pen(Ink(c), n) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            p.Freeze();
            pens[(c, n)] = p;
        }
        return p;
    }
    public static Geometry Path(string s)
    {
        if (!paths.TryGetValue(s, out var g))
        {
            g = Geometry.Parse(s);
            g.Freeze();
            paths[s] = g;
        }
        return g;
    }
    DrawingContext d;
    Pose pose;
    Act a => pose.A;
    double t => pose.Still ? 0.86 : pose.Time;
    double e => pose.Still ? 0.32 : pose.Elapsed;
    bool winter => pose.Suit == 1;
    bool plum => pose.Suit == 2;
    bool happy => a is Act.Pat or Act.Hug or Act.Cheer or Act.Dance or Act.Eat;
    const string line = "423955", hairEdge = "565075", skin = "FFF6E7/FFE7D9/FFD0C8", skinEdge = "A45967";
    const string hair = "FFFFFF/F1F1FF/D8DBFB/B7BBE5/9295CC", hairShade = "BDC4EF/9298D2/676BA7";
    const string blush = "~A8FF8193/61FF92A5/00FF9EA6";
    const string navy = "474962/2B2B43/191930", blue = "83C9FF/417DFF/3546B3", gold = "FFF5B1/FFCC65/B76B30";
    const string ivory = "FFFFFF/FFF5DE/EAC6B3", red = "FC6351/D62738/8F1230";
    void P(string path, string? fill, string? edge = null, double w = 2.4) => d.DrawGeometry(fill == null ? null : Ink(fill), Stroke(edge, w), Path(path));
    void L(string path, string c, double w = 2) => P(path, null, c, w);
    void O(double x, double y, double rx, double ry, string? color, string? edge = null, double w = 2) => d.DrawEllipse(color == null ? null : Ink(color), Stroke(edge, w), new Point(x, y), rx, ry);
    void R(double x, double y, double w, double h, double r, string c, string? edge = null, double n = 2) => d.DrawRoundedRectangle(Ink(c), Stroke(edge, n), new Rect(x, y, w, h), r, r);
    void Move(double x, double y) => d.PushTransform(new TranslateTransform(x, y));
    void Tilt(double ang, double x = 0, double y = 0) => d.PushTransform(new RotateTransform(ang, x, y));
    void Size(double x, double y, double cx = 0, double cy = 0) => d.PushTransform(new ScaleTransform(x, y, cx, cy));
    void Flip(int s) => Size(s, 1, 160, 0);
    void Pop(int n = 1)
    {
        for (int i = 0; i < n; i++)
            d.Pop();
    }
    void Fade(double f) => d.PushOpacity(Clamp(f, 0, 1));
    void Star(double x, double y, double size, string c = "FFF7AF/FFBB36", string? edge = null, double angle = 0)
    {
        Move(x, y);
        Tilt(angle);
        Size(size / 10, size / 10);
        P("M0,-11 C2,-3 3,-2 10,0 C3,2 2,3 0,11 C-2,3 -3,2 -10,0 C-3,-2 -2,-3 0,-11Z", c, edge, 1.7);
        Pop(3);
    }
    void Heart(double x, double y, double r, double angle = 0)
    {
        Move(x, y);
        Tilt(angle);
        Size(r / 10, r / 10);
        P("M0,9 C-3,6 -13,-1 -9,-7 Q-5,-12 0,-6 Q5,-12 9,-7 C13,-1 3,6 0,9Z", "FFB1C9/FF547A", "FFFFFF", 1.4);
        O(-5, -4, 1.6, 2, "FFFFFF");
        Pop(3);
    }
    readonly double screen;
    public Art(DrawingContext dc, double displayScale = 1)
    {
        d = dc;
        screen = displayScale;
    }
    void Particles(double dy)
    {
        if (a == Act.Sprout)
        {
            for (int i = 0; i < 4; i++)
            {
                double f = (e * .95 + i * .25) % 1;
                Fade(Sin(PI * f));
                Star(160 + (i % 2 == 0 ? -1 : 1) * (28 + 35 * f), 60 + 9 * i - 46 * f, 6 + 3 * Sin(PI * f), i % 2 == 0 ? gold : "FFC9F1/EB6491", "FFFFFF", 30 * e + i * 21);
                Pop();
            }
        }
        if (a == Act.Sleep)
        {
            for (int i = 0; i < 3; i++)
            {
                double f = (e * .32 + i / 3d) % 1;
                Fade(Sin(f * PI));
                Move(256 + 22 * f, 117 - 84 * f);
                Size(1.3 - .55 * f, 1.3 - .55 * f);
                Tilt(8);
                L("M-9,-9 h18 L-9,9 h18", "FFFFFF", 7);
                L("M-9,-9 h18 L-9,9 h18", "6B72CA", 4);
                Pop(4);
            }
        }
        if (a == Act.Shock || a == Act.Lift)
        {
            Move(271, 58 + Sin(e * 12) * 4);
            Tilt(18);
            R(-5, -17, 10, 24, 4, "FFBD48", "FFFFFF", 2.4);
            O(0, 16, 5, 5, "FF8258", "FFFFFF", 2);
            Pop(2);
        }
        if (a == Act.Think)
        {
            Move(269, 51 + Sin(e * 4) * 3);
            L("M-10,-6 C-8,-23 16,-16 7,-5 Q0,-1 0,5", "FFFFFF", 9);
            L("M-10,-6 C-8,-23 16,-16 7,-5 Q0,-1 0,5", "8598F5", 5);
            O(0, 15, 4, 4, "8292F3", "FFFFFF");
            Pop();
        }
        if (a is Act.Pat or Act.Wink or Act.Hug or Act.Star or Act.Cheer or Act.Dance or Act.Jump or Act.Spin or Act.Wave or Act.Eat)
        {
            for (int i = 0; i < 6; i++)
            {
                double f = (e * .68 + i * .37) % 1;
                double x = 160 + (i % 2 == 0 ? -1 : 1) * (99 + f * 26 + 8 * Sin(e * 3 + i)), y = 165 - i * 12 - f * 92 + dy;
                Fade(Sin(PI * f));
                if (a is Act.Pat or Act.Hug or Act.Wink)
                    Heart(x, y, 8 + 6 * Sin(PI * f), Cos(i * 4) * 25);
                else
                    Star(x, y, 6 + 6 * Sin(PI * f), i % 3 == 1 ? "B9FFFF/558AF5" : gold, "FFFFFF", i * 13 + e * 33);
                Pop();
            }
        }
    }
}

public sealed class Actor : FrameworkElement
{
    public Actor()
    {
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }
    public bool Shadow { get; set; } = true;
    public Pose Current;
    protected override void OnRender(DrawingContext dc)
    {
        dc.PushTransform(new ScaleTransform(ActualWidth / Art.W, ActualHeight / Art.H));
        new Art(dc, ActualWidth / Art.W * VisualTreeHelper.GetDpi(this).DpiScaleX).Draw(Current, Shadow);
        dc.Pop();
    }
    public void Render(Pose p)
    {
        Current = p;
        InvalidateVisual();
    }
}
