using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Shapes;
using static ZeroPet.Art;
namespace ZeroPet;

public static class UI
{
    public const string Accent = "4963E9", Text = "242947", Muted = "717A99", Tint = "EDF1FF", Line = "E5E9F6", Pale = "F5F7FD";
    public static readonly FontFamily Icons = new("Segoe Fluent Icons, Segoe MDL2 Assets");
    public static readonly FontFamily Latin = new("Segoe UI Variable Display, Segoe UI");
    static BitmapImage? wall;
    static string dimensions = "";
    public static string WallSize
    {
        get
        {
            _ = Sky;
            return dimensions;
        }
    }
    public static BitmapImage Sky
    {
        get
        {
            if (wall != null)
                return wall;
            using var stream = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/BlueHour.png")).Stream;
            using (var r = new BinaryReader(stream, System.Text.Encoding.UTF8, true))
            {
                stream.Position = 16;
                int Side() => System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(r.ReadInt32());
                dimensions = Side() + " × " + Side();
            }
            stream.Position = 0;
            var img = new BitmapImage();
            img.BeginInit();
            img.StreamSource = stream;
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.DecodePixelWidth = 1080;
            img.EndInit();
            img.Freeze();
            return wall = img;
        }
    }
    public static TextBlock Label(string? value, double size = 13, string color = Text, bool strong = false) => new()
    {
        Text = value ?? "",
        FontSize = size,
        FontWeight = strong ? FontWeights.SemiBold : FontWeights.Normal,
        Foreground = Ink(color),
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis
    };
    public static TextBlock Glyph(string code, double size = 17, string color = Accent)
    {
        var b = Label(code, size, color);
        b.FontFamily = Icons;
        b.TextTrimming = TextTrimming.None;
        b.HorizontalAlignment = HorizontalAlignment.Center;
        return b;
    }
    public static T Hint<T>(this T el, string hint) where T : FrameworkElement
    {
        el.ToolTip = hint;
        AutomationProperties.SetName(el, hint);
        return el;
    }
    public static T Gap<T>(this T el, double top = 0, double right = 0, double bottom = 0, double left = 0) where T : FrameworkElement
    {
        el.Margin = new Thickness(left, top, right, bottom);
        return el;
    }
    public static T Centered<T>(this T el) where T : FrameworkElement
    {
        el.HorizontalAlignment = HorizontalAlignment.Center;
        return el;
    }
    public static StackPanel Stack(params UIElement[] kids)
    {
        var s = new StackPanel();
        foreach (var child in kids)
            s.Children.Add(child);
        return s;
    }
    public static StackPanel Row(params UIElement[] kids)
    {
        var s = Stack(kids);
        s.Orientation = Orientation.Horizontal;
        return s;
    }
    public static Grid Col(params (double width, UIElement child)[] kids)
    {
        var g = new Grid();
        int n = 0;
        foreach (var (w, child) in kids)
        {
            g.ColumnDefinitions.Add(new()
            {
                Width = w > 0 ? new GridLength(w) : w < 0 ? new GridLength(-w, GridUnitType.Star) : GridLength.Auto
            });
            Grid.SetColumn(child, n++);
            g.Children.Add(child);
        }
        return g;
    }
    public static UniformGrid Tiles(int count, double gap, params FrameworkElement[] kids)
    {
        var u = new UniformGrid { Columns = count, Margin = new Thickness(-gap / 2) };
        foreach (var c in kids)
        {
            c.Margin = new Thickness(gap / 2);
            u.Children.Add(c);
        }
        return u;
    }
    public static Border Box(UIElement child, string bg = "FFFFFF", double pad = 16, double radius = 15, string edge = Line) =>
        new()
        {
            Background = Ink(bg),
            CornerRadius = new CornerRadius(radius),
            Padding = new Thickness(pad),
            Child = child,
            BorderBrush = Ink(edge),
            BorderThickness = new Thickness(edge == "00000000" ? 0 : 1)
        };
    public static Button Btn(object content, Action click, string bg = Tint, string fg = Accent, double h = 36)
    {
        var b = new Button { Content = content, Background = Ink(bg), Foreground = Ink(fg), Height = h, FontWeight = FontWeights.Medium };
        b.Click += (_, _) => click();
        return b;
    }
    public static Button Primary(string text, Action click, double h = 36) => Btn(text, click, Accent, "FFFFFF", h);
    public static Button IconButton(string icon, string tooltip, Action click, string color = Muted)
    {
        var b = Btn(Glyph(icon, 15, color), click, "00000000", color, 32);
        b.Width = 32;
        b.Padding = new Thickness(0);
        return b.Hint(tooltip);
    }
    public static CheckBox Toggle(string name, bool on, Action<bool> changed)
    {
        var check = new CheckBox { IsChecked = on }.Hint(name);
        check.Click += (_, _) => changed(check.IsChecked == true);
        return check;
    }
    public static TextBox Edit(string value, string hint, int n = 64)
    {
        var t = new TextBox { Text = value, MaxLength = n, FontSize = 13 }.Hint(hint);
        return t;
    }
    public static Grid Placeholder(TextBox edit, string text)
    {
        var g = new Grid();
        g.Children.Add(edit);
        var hint = Label(text, 13, "8791AE").Gap(0, 5, 0, 13);
        hint.IsHitTestVisible = false;
        g.Children.Add(hint);
        void Check() => hint.Visibility = edit.Text.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
        edit.TextChanged += (_, _) => Check();
        Check();
        return g;
    }
    public static Grid Section(string name, string sub = "") => Col((-1, Label(name, 15, Text, true)), (0, Label(sub, 12, Muted)));
    public static Image Photo(Pose pose, double w)
    {
        return new Image { Source = Export.Portrait(pose, 1), Width = w, Height = w * 1.125, Stretch = Stretch.Uniform };
    }
    public static Border Bar(double pct, string color, double h = 6)
    {
        var fill = new Border { CornerRadius = new CornerRadius(h / 2), Background = Ink(color), HorizontalAlignment = HorizontalAlignment.Left };
        var bar = new Border { Height = h, Background = Ink("E8EDF8"), CornerRadius = new CornerRadius(h / 2), Child = fill, Tag = pct };
        bar.SizeChanged += (_, _) => UpdateBar(bar, (double)bar.Tag);
        return bar;
    }
    public static void UpdateBar(Border bar, double pct)
    {
        bar.Tag = pct;
        ((Border)bar.Child).Width = bar.ActualWidth * Clamp(pct / 100, 0, 1);
    }
    public static Slider Range(string name, int value, int min, int max, int step, Action<int> changed)
    {
        var range = new Slider { Minimum = min, Maximum = max, Value = value, IsSnapToTickEnabled = true, TickFrequency = step, IsMoveToPointEnabled = true, VerticalAlignment = VerticalAlignment.Center, Cursor = Cursors.Hand, Foreground = Ink(Accent) }.Hint(name);
        range.ValueChanged += (_, _) => changed((int)Round(range.Value));
        return range;
    }
    public static Border Divider() => new Border { Height = 1, Background = Ink(Line), Margin = new Thickness(0, 11, 0, 11) };
    public static Button Choice(string label, bool chosen, Action click, double height = 33)
    {
        var b = Btn(label, click, chosen ? Accent : Pale, chosen ? "FFFFFF" : Text, height);
        b.Padding = new Thickness(8, 0, 8, 0);
        return b;
    }
}
