using static ZeroPet.UI;
using static ZeroPet.Art;
using System.Windows.Media.Effects;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using Microsoft.Win32;

namespace ZeroPet;
public partial class Desk : Window
{
    readonly Companion buddy;
    Profile p => buddy.P;
    PetWindow pet => buddy.Pet;
    public int Page { get; private set; } = -1;
    readonly string[] titles = { "日常陪伴", "游戏室", "专注时光", "提醒中心", "电脑状态", "衣橱与相册", "偏好设置" };
    readonly string[] glyphs = { "\uE80F", "\uE7FC", "\uE916", "\uE823", "\uE9D9", "\uEB9F", "\uE713" };
    readonly List<Button> tabs = new();
    readonly StackPanel body = new();
    readonly ScrollViewer scroller = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    readonly TextBlock heading = Label("", 21, Text, true);
    readonly TextBlock titleTag = Label("", 12, Muted);
    readonly TextBlock rank = Label("", 13, Text, true);
    readonly TextBlock score = Label("", 12, Muted);
    readonly Border bond = Bar(0, "8796FF/566CF5");
    readonly TextBlock toast = Label("", 13, "FFFFFF");
    readonly Border flash;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(3) };
    readonly List<Action> bindings = new();
    readonly Image avatar = new() { Width = 45, Height = 45, Stretch = Stretch.Uniform };
    int loadedSuit = -1, loadedAcc = -1;
    Action? cleanup;
    public Desk(Companion c)
    {
        buddy = c;
        Title = "零号桌宠  ·  异环同人";
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        FontFamily = new FontFamily("Microsoft YaHei UI");
        FontSize = 13;
        Foreground = Ink(Text);
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        double fit = Min(1, Min(SystemParameters.WorkArea.Width / 880, SystemParameters.WorkArea.Height / 656));
        Width = 880 * fit;
        Height = 656 * fit;
        Left = SystemParameters.WorkArea.Left + (SystemParameters.WorkArea.Width - Width) / 2;
        Top = SystemParameters.WorkArea.Top + Max(0, (SystemParameters.WorkArea.Height - Height) / 2);
        Icon = BitmapFrame.Create(new Uri("pack://application:,,,/Assets/Zero.ico"));
        var logo = Row(avatar.Gap(0, 9), Stack(Label("零号桌宠", 16, Text, true), Label("ZERO   /   异环", 10.5, Accent, true).Gap(2)).Gap(3)).Gap(21, 0, 24, 15);
        logo.MouseLeftButtonDown += Drag;
        var menu = Stack(logo);
        for (int i = 0; i < titles.Length; i++)
        {
            int n = i;
            var tab = Btn("", () => Go(n), "00000000", Muted, 44).Gap(0, 12, 6, 12);
            tab.HorizontalContentAlignment = HorizontalAlignment.Left;
            tab.Padding = new Thickness(15, 0, 0, 0);
            AutomationProperties.SetName(tab, titles[i]);
            tabs.Add(tab);
            menu.Children.Add(tab);
        }
        var side = new Grid();
        side.Children.Add(menu);
        var meter = Stack(Col((-1, rank), (0, Glyph("\uEB52", 14, "F2769C"))), bond.Gap(11), score.Gap(8));
        var foot = Stack(Box(meter, "F2F5FF", 13, 13, "00000000"), Btn(Row(Glyph("\uE777", 14, Muted).Gap(0, 8), Label("找回桌宠", 12, Muted)), () => { buddy.ShowPet(true); Toast("零回到主屏幕右下角了"); }, "00000000", Muted, 35).Gap(6)).Gap(0, 13, 12, 13);
        foot.VerticalAlignment = VerticalAlignment.Bottom;
        side.Children.Add(foot);
        var rail = Box(side, "FFFFFF", 0, 0, "00000000");
        rail.CornerRadius = new CornerRadius(20, 0, 0, 20);
        var header = Col((-1, Row(heading, titleTag.Gap(4, 0, 0, 14))),
            (0, IconButton("\uE897", "查看快捷操作", Help)),
            (0, IconButton("\uE921", "最小化面板", () => WindowState = WindowState.Minimized)),
            (0, IconButton("\uE8BB", "收起面板，保留桌宠", Close)));
        header.Height = 70;
        header.VerticalAlignment = VerticalAlignment.Top;
        header.Background = Brushes.Transparent;
        header.MouseLeftButtonDown += Drag;
        var main = new Grid { Margin = new Thickness(24, 0, 21, 0) };
        main.Children.Add(header);
        scroller.Margin = new Thickness(0, 70, 0, 20);
        scroller.Content = body;
        body.Margin = new Thickness(0, 0, 3, 1);
        main.Children.Add(scroller);
        var all = Col((170, rail), (1, new Border { Background = Ink(Line) }), (-1, main));
        flash = Box(toast, "F02B325B", 13, 13, "00000000").Gap(0, 0, 23);
        flash.HorizontalAlignment = HorizontalAlignment.Center;
        flash.VerticalAlignment = VerticalAlignment.Bottom;
        flash.Visibility = Visibility.Hidden;
        flash.IsHitTestVisible = false;
        all.Children.Add(flash);
        Grid.SetColumn(flash, 2);
        var outer = Box(all, "F5F7FD", 0, 20, "D8DFF5");
        outer.Effect = new DropShadowEffect { Direction = 270, ShadowDepth = 3, Opacity = .22, BlurRadius = 16, Color = Color.FromRgb(34, 41, 82) };
        var canvas = new Grid { Width = 880, Height = 656 };
        canvas.Children.Add(outer.Gap(15, 15, 17, 15));
        Content = new Viewbox { Child = canvas, Stretch = Stretch.Uniform };
        timer.Tick += (_, _) => { timer.Stop(); flash.Visibility = Visibility.Hidden; };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { Close(); e.Handled = true; } };
        Closed += (_, _) => { cleanup?.Invoke(); timer.Stop(); bindings.Clear(); Sprites.KeepCurrent(p.Suit); };
        StateChanged += (_, _) => { if (WindowState == WindowState.Minimized && Page == 1) { cleanup?.Invoke(); cleanup = null; Go(1); } };
    }
    void Drag(object sender, MouseButtonEventArgs args)
    {
        if (args.ButtonState == MouseButtonState.Pressed && args.ChangedButton == MouseButton.Left)
            DragMove();
    }
    public void Dock()
    {
        var b = Native.Bounds(pet);
        var me = Native.Bounds(this);
        DR area = WF.Screen.FromHandle(Native.Handle(pet)).WorkingArea;
        int x = b.Left - me.Width + 6;
        if (x < area.Left)
            x = b.Right - 4;
        if (x + me.Width > area.Right)
            x = area.Left + (area.Width - me.Width) / 2;
        Native.Place(this, Max(area.Left, x), Clamp(b.Bottom - me.Height, area.Top, Max(area.Top, area.Bottom - me.Height)));
    }
    public void Go(int page)
    {
        cleanup?.Invoke();
        cleanup = null;
        bindings.Clear();
        body.Children.Clear();
        scroller.ScrollToTop();
        if (Page != page)
        {
            timer.Stop();
            flash.Visibility = Visibility.Hidden;
        }
        Page = page;
        heading.Text = titles[page];
        titleTag.Text = "";
        for (int i = 0; i < tabs.Count; i++)
        {
            bool active = i == page;
            string color = active ? Accent : "616D89";
            tabs[i].Background = active ? Ink(Tint) : Brushes.Transparent;
            tabs[i].Content = Row(Glyph(glyphs[i], 17, color).Gap(0, 13), Label(titles[i], 14, color, active));
        }
        switch (page)
        {
            case 0:
                Home();
                break;
            case 1:
                Games();
                break;
            case 2:
                FocusPage();
                break;
            case 3:
                Alerts();
                break;
            case 4:
                Computer();
                break;
            case 5:
                Closet();
                break;
            case 6:
                Settings();
                break;
        }
        Refresh();
    }
    public void Refresh()
    {
        if (p.Suit != loadedSuit || p.Accessory != loadedAcc)
        {
            loadedAcc = p.Accessory;
            loadedSuit = p.Suit;
            avatar.Source = Export.Paint(100, 100, dc =>
            {
                dc.DrawRoundedRectangle(Ink("E7EFFF/C5CEFF"), null, new Rect(0, 0, 100, 100), 28, 28);
                dc.PushClip(new RectangleGeometry(new Rect(0, 0, 100, 100), 28, 28));
                dc.PushTransform(new TranslateTransform(-27, -8));
                dc.PushTransform(new ScaleTransform(.48, .48));
                new Art(dc, .48).Card(p.Suit, p.Accessory, false);
                dc.Pop();
                dc.Pop();
                dc.Pop();
            });
        }
        rank.Text = $"Lv.{p.Level}   {p.Title}";
        score.Text = $"亲密度    {p.Hearts % 60} / 60";
        UpdateBar(bond, p.Hearts % 60 / 60d * 100);
        foreach (var f in bindings.ToArray())
            f();
    }
    void Bind(Action update)
    {
        bindings.Add(update);
        update();
    }
    void Add(FrameworkElement el, double gap = 0)
    {
        if (gap != 0)
            el.Margin = new Thickness(el.Margin.Left, el.Margin.Top + gap, el.Margin.Right, el.Margin.Bottom);
        body.Children.Add(el);
    }
    public void Toast(string message)
    {
        toast.Text = message;
        flash.Visibility = Visibility.Visible;
        timer.Stop();
        timer.Start();
    }
    void Help()
    {
        MessageBox.Show(this, "点头发、脸、衣服或鞋子，零会做不同的动作。\n轻点呆毛会弹起来。挥手时点掌心，跟零击掌！\n爱心、茶杯、面包、星星、书和掌机也可以点。\n按住拖动，左右轻晃有彩蛋。滚轮调大小，中键抛一颗星星。\n双击打开面板，右键打开菜单。轻扫头发也可以摸头。\n\n点过零后，← → 走动，↓ 坐下，↑ 起立，空格跳跃。\nO / P 切换姿势，E 随机，Enter 打开面板，Esc 复位。\n\n在首页输入「抽签」「10分钟后提醒我喝水」「待办 买面包」\n「专注25」「米饭还是面条」或「帮助」。口令在本机解析。\n\n双击任务栏托盘里的头像，可找回零并关闭鼠标穿透。\n收起面板后，桌宠继续运行。完全退出请用右键菜单。", "和零相处的小窍门", MessageBoxButton.OK, MessageBoxImage.Information);
    }
    void Home()
    {
        var banner = new Grid { Height = 181 };
        var bg = new Border { CornerRadius = new CornerRadius(16), Background = new ImageBrush(Sky) { Stretch = Stretch.UniformToFill, AlignmentY = AlignmentY.Top, Viewbox = new Rect(0, 0, 1, 1) } };
        banner.Children.Add(bg);
        var overlay = new LinearGradientBrush();
        overlay.StartPoint = new Point(0, 0);
        overlay.EndPoint = new Point(1, 0);
        overlay.GradientStops.Add(new(Color.FromArgb(227, 34, 45, 109), 0));
        overlay.GradientStops.Add(new(Color.FromArgb(156, 48, 65, 157), .42));
        overlay.GradientStops.Add(new(Colors.Transparent, .75));
        banner.Children.Add(new Border { CornerRadius = new CornerRadius(16), Background = overlay });
        var hello = Label("", 24, "FFFFFF", true);
        var line = Label("", 13, "FFFFFF");
        line.TextWrapping = TextWrapping.Wrap;
        line.LineHeight = 20;
        line.MaxHeight = 44;
        var copy = Stack(Label("海特洛    /    陪伴第 " + p.Days + " 天", 12, "D9E5FF", true), hello.Gap(9), line.Gap(5),
            Row(Btn("今日一签", () => buddy.Interact(Act.Star), "F9FFFFFF", "374BC5", 31).Gap(0, 9),
                Btn("更多动作  ›", ExtraActions, "35FFFFFF", "FFFFFF", 31))).Gap(18, 0, 13, 22);
        copy.HorizontalAlignment = HorizontalAlignment.Left;
        copy.Width = 337;
        var heroRow = (StackPanel)copy.Children[3];
        heroRow.Margin = new Thickness(0, 10, 0, 0);
        banner.Children.Add(copy);
        Bind(() => { hello.Text = Buddy.Greeting(DateTime.Now.Hour) + "，" + p.Nick; line.Text = buddy.Latest; line.ToolTip = buddy.Latest; titleTag.Text = DateTime.Now.ToString("M 月 d 日   dddd"); });
        Add(banner);
        FrameworkElement Stat(string name, string glyph, string c, Func<int> val)
        {
            var num = Label("", 13, Text, true);
            var bar = Bar(0, c, 6);
            Bind(() => { num.Text = val().ToString(); UpdateBar(bar, val()); });
            return Stack(Col((0, Glyph(glyph, 15, c).Gap(0, 7)), (-1, Label(name, 13, Muted)), (0, num)), bar.Gap(9));
        }
        Add(Box(Tiles(3, 25, Stat("心情", "\uE76E", "F26994", () => p.Mood), Stat("饱食", "\uED56", "EE9842", () => p.Food), Stat("精力", "\uE945", "4C82ED", () => p.Energy)), "FFFFFF", 16), 13);
        var more = Btn(p.Follow ? "停止跟随" : "跟随鼠标", () => { buddy.Follow(); Go(0); }, "00000000", Accent, 28);
        more.Padding = new Thickness(5, 0, 5, 0);
        Add(Col((-1, Label("和零互动", 16, Text, true)), (0, more)), 12);
        FrameworkElement ActionTile(string name, Act a)
        {
            var face = Photo(new Pose(a, 1.4, 0, 0, p.Suit, .63, 0, false, p.Accessory), 63);
            var btn = Btn(Stack(face.Centered(), Label(name, 13, Text, true).Centered().Gap(4)), () => buddy.Interact(a), "FFFFFF", Text, 119);
            btn.Padding = new Thickness(0);
            return btn.Hint(name);
        }
        Add(Tiles(6, 9, ActionTile("摸摸头", Act.Pat), ActionTile("抱一下", Act.Hug), ActionTile("喂面包", Act.Eat), ActionTile("喝杯茶", Act.Tea), ActionTile("跳支舞", Act.Dance), ActionTile("打个盹", Act.Sleep)), 7);
        var input = Edit("", "本地口令，不会发送到网络", 72);
        void Send()
        {
            if (string.IsNullOrWhiteSpace(input.Text))
            {
                ExtraActions();
                return;
            }
            buddy.Chat(input.Text);
            input.Clear();
        }
        input.KeyDown += (_, e) => { if (e.Key == Key.Return) { Send(); e.Handled = true; } };
        var send = Primary("发送", Send, 38);
        send.Width = 71;
        Add(Box(Col((0, Label("本地口令", 12, Muted).Gap(0, 12, 0, 4)), (-1, Placeholder(input, "试试「10分钟后提醒我喝水」或「专注25」").Gap(0, 9)), (0, send)), "FFFFFF", 11), 15);
    }
    void ExtraActions()
    {
        var cm = new ContextMenu { PlacementTarget = this, Placement = PlacementMode.MousePoint, MinWidth = 172 };
        var star = new MenuItem { Header = "抛颗星星" };
        star.Click += (_, _) => buddy.ThrowStar();
        cm.Items.Add(star);
        foreach (var (label, act) in new (string, Act)[] { ("挥手 · 击掌", Act.Wave), ("弹呆毛", Act.Sprout), ("转个圈", Act.Spin), ("跳起来", Act.Jump), ("看会儿书", Act.Read), ("坐下", Act.Sit), ("起立 / 叫醒", Act.Idle) })
        {
            var it = new MenuItem { Header = label };
            it.Click += (_, _) => buddy.Interact(act);
            cm.Items.Add(it);
        }
        cm.IsOpen = true;
    }
}
