using System.Windows.Media.Animation;
using System.Windows.Interop;
using System.Diagnostics;
namespace ZeroPet;

public sealed class PetWindow : Window
{
    readonly Profile p;
    readonly Companion app;
    readonly Actor actor = new() { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center };
    readonly Image portrait = new() { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Stretch = Stretch.Uniform };
    public BitmapSource? Custom => portrait.Source as BitmapSource;
    public static BitmapSource LoadCustom(string file)
    {
        using var stream = File.OpenRead(file);
        using var reader = new BinaryReader(stream);
        if (stream.Length < 30 || stream.Length > 33554432 || reader.ReadUInt64() != 0x0a1a0a0d474e5089UL)
            throw new InvalidDataException();
        stream.Position = 16;
        int Side() => System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(reader.ReadInt32());
        if (Side() is < 1 or > 4096 || Side() is < 1 or > 4096)
            throw new InvalidDataException();
        stream.Position = 0;
        var image = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        image.Freeze();
        return image;
    }
    public void SetCustom(BitmapSource? img)
    {
        portrait.Source = img;
        p.CustomImage = img != null;
        actor.Visibility = img == null ? Visibility.Visible : Visibility.Hidden;
        portrait.Visibility = img != null ? Visibility.Visible : Visibility.Collapsed;
    }
    readonly TextBlock words = new() { FontSize = 13, Foreground = Art.Ink("292B4B"), TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 222, MaxHeight = 62, LineHeight = 20, LineStackingStrategy = LineStackingStrategy.BlockLineHeight };
    readonly TextBlock indicator = new() { FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White };
    readonly Border speech = new()
    {
        VerticalAlignment = VerticalAlignment.Bottom,
        HorizontalAlignment = HorizontalAlignment.Center,
        Visibility = Visibility.Hidden,
        Background = Art.Ink("FCFAFBFF"),
        BorderBrush = Art.Ink("FFC5D1FC"),
        BorderThickness = new Thickness(1),
        Padding = new Thickness(12, 7, 12, 7),
        CornerRadius = new CornerRadius(15, 15, 15, 4)
    };
    readonly Border chip = new() { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center, Visibility = Visibility.Hidden, Padding = new Thickness(11, 4, 11, 4), Background = Art.Ink("EF333962"), CornerRadius = new CornerRadius(12) };
    readonly Stopwatch watch = Stopwatch.StartNew();
    readonly DispatcherTimer frames = new(DispatcherPriority.Render);
    readonly Random r = new();
    readonly DispatcherTimer singleClick = new() { Interval = TimeSpan.FromMilliseconds(275) };
    Act pendingTouch;
    Target pressedTarget, pendingTarget;
    public Act Posture = Act.Idle;
    public bool Through
    {
        get; private set;
    }
    public bool IsMoving => drag;
    public double DisplayWidth => actor.Width * VisualTreeHelper.GetDpi(this).DpiScaleX;
    public void Chase(int x, int y)
    {
        if (p.X is int old && Abs(x - old) > 1)
            direction = Sign(x - old);
        Locate(x, y);
        if (current != Act.Walk || until < Time)
            Do(Act.Walk, 14);
    }
    public double Time => watch.Elapsed.TotalSeconds;
    double until, speechEnd, talkEnd, actionStart, last, roamAt = 24, walkingTo, decision = 14, lastRub, lookX, lookY, speed, mouseTime;
    Act current, shown;
    bool pressed, drag, walk, shaken;
    Point touch;
    DP grab, origin, lastCursor;
    double rubbed;
    int left, right, direction = 1;
    public Pose Frame => actor.Current;
    public PetWindow(Companion buddy)
    {
        p = buddy.P;
        app = buddy;
        Title = "零号桌宠 · 零";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        FontFamily = new FontFamily("Microsoft YaHei UI");
        UseLayoutRounding = true;
        var root = new Grid();
        root.Children.Add(actor);
        root.Children.Add(portrait);
        if (p.CustomImage)
        {
            try
            {
                SetCustom(LoadCustom(System.IO.Path.Combine(app.Data.Folder, "custom.png")));
            }
            catch (Exception ex) { app.Data.Log(ex); SetCustom(null); }
        }
        else
            SetCustom(null);
        speech.Child = words;
        speech.Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Color.FromRgb(33, 39, 83), ShadowDepth = 2, BlurRadius = 9, Opacity = .23 };
        root.Children.Add(speech);
        chip.Child = indicator;
        root.Children.Add(chip);
        Content = root;
        SetSize(false);
        Left = SystemParameters.WorkArea.Right - Width - 32;
        Top = SystemParameters.WorkArea.Bottom - Height - 8;
        SourceInitialized += (_, _) => Native.ToolWindow(this, false);
        Loaded += (_, _) =>
        {
            if (p.X != null && p.Y != null)
                Locate(p.X.Value, p.Y.Value);
            else
                Home();
            frames.Start();
            UpdateFrame();
        };
        DpiChanged += (_, _) => Dispatcher.InvokeAsync(() => { if (!drag) Fit(); }, DispatcherPriority.Loaded);
        frames.Tick += (_, _) => UpdateFrame();
        frames.Interval = TimeSpan.FromMilliseconds(42);
        Cursor = Cursors.Hand;
        singleClick.Tick += (_, _) =>
        {
            singleClick.Stop();
            if (!IsVisible || app.Ending)
                return;
            if (pendingTarget != Target.None)
            {
                Contact.Tap(app, pendingTarget);
                pendingTarget = Target.None;
            }
            else if (Posture != Act.Idle)
            {
                Rest(Act.Idle);
                app.React(Act.Wave, "我在！", 1.7);
            }
            else
                app.Interact(pendingTouch);
        };
        MouseDown += (_, e) => { if (e.ChangedButton == MouseButton.Middle) { app.ThrowStar(); e.Handled = true; } };
        MouseLeftButtonDown += Down;
        MouseLeftButtonUp += Up;
        MouseMove += Move;
        MouseRightButtonUp += (_, e) => { CancelDrag(); app.Menu(); e.Handled = true; };
        MouseWheel += (_, e) => { p.Mini = false; p.Zoom = Clamp(p.Zoom + Sign(e.Delta) * 5, 40, 200); SetSize(); app.Saved(); e.Handled = true; };
        LostMouseCapture += (_, _) => { pressed = drag = false; Cursor = Cursors.Hand; };
        Deactivated += (_, _) => left = right = 0;
        KeyDown += Keys;
        KeyUp += (_, e) => { if (e.Key == Key.Left) left = 0; if (e.Key == Key.Right) right = 0; };
        speech.MouseLeftButtonUp += (_, e) => { speechEnd = 0; RefreshTag(); e.Handled = true; };
        chip.MouseLeftButtonDown += (_, e) => { app.Open(p.HasTimer ? 2 : 4); e.Handled = true; };
        Closing += (_, e) => { if (!app.Ending) { e.Cancel = true; app.HidePet(); } };
        IsVisibleChanged += (_, _) => { if (IsLoaded) frames.IsEnabled = IsVisible; };
    }
    public void SetSize(bool anchor = true)
    {
        var before = anchor ? Native.Bounds(this) : DR.Empty;
        double k = p.Mini ? .275 : p.Zoom * .00665;
        portrait.Width = actor.Width = Art.W * k;
        portrait.Height = actor.Height = Art.H * k;
        Width = Max(260, Ceiling(actor.Width + 18));
        Height = Ceiling(actor.Height + 106);
        speech.Margin = new Thickness(0, 0, 0, actor.Height - 1);
        chip.Margin = new Thickness(0, 0, 0, actor.Height);
        Topmost = !app.Testing && p.OnTop;
        Opacity = app.Testing ? 0 : p.Opacity / 100d;
        if (anchor)
        {
            UpdateLayout();
            Dispatcher.InvokeAsync(() =>
            {
                var b = Native.Bounds(this);
                Locate(before.X + (before.Width - b.Width) / 2, before.Bottom - b.Height);
            }, DispatcherPriority.Loaded);
        }
        RefreshTag();
    }
    public void ThroughMode(bool enabled)
    {
        Through = enabled;
        Native.ToolWindow(this, enabled);
        if (enabled)
        {
            CancelDrag();
            Say("已开启穿透。双击托盘里的零就能恢复哦。", 5);
        }
        else
            Say("又能碰到我啦！", 2.2);
    }
    public void Home()
    {
        var b = Native.Bounds(this);
        var a = WF.Screen.PrimaryScreen!.WorkingArea;
        Locate(a.Right - b.Width - 18, a.Bottom - b.Height + 1);
        walk = false;
        roamAt = Time + 40;
    }
    public void Fit()
    {
        var b = Native.Bounds(this);
        Locate(b.X, b.Y);
    }
    void Locate(int x, int y, bool snap = false)
    {
        if (!IsLoaded)
            return;
        var b = Native.Bounds(this);
        var area = WF.Screen.FromPoint(new DP(x + b.Width / 2, y + b.Height - 40)).WorkingArea;
        int xPad = (int)((Width - actor.Width) * VisualTreeHelper.GetDpi(this).DpiScaleX * .5);
        int limitL = area.Left - xPad, limitR = area.Right - b.Width + xPad;
        int top = area.Top, bot = area.Bottom - b.Height + (int)(actor.Height * .035 * VisualTreeHelper.GetDpi(this).DpiScaleY);
        if (snap && p.Snap)
        {
            if (Abs(limitL - x) < 36)
                x = limitL;
            if (Abs(limitR - x) < 36)
                x = limitR;
            if (Abs(bot - y) < 48)
                y = bot;
        }
        x = Clamp(x, limitL, Max(limitL, limitR));
        y = Clamp(y, Min(top, bot), bot);
        if (x != b.X || y != b.Y)
            Native.Place(this, x, y);
        p.X = x;
        p.Y = y;
        // Keep captions on-screen even when a tiny pet sits at either edge.
        int center = x + b.Width / 2;
        int target = Clamp(center, area.Left + b.Width / 2, Max(area.Left + b.Width / 2, area.Right - b.Width / 2));
        double offset = (target - center) / VisualTreeHelper.GetDpi(this).DpiScaleX;
        if (speech.RenderTransform is not TranslateTransform shift || Abs(shift.X - offset) > .1)
        {
            speech.RenderTransform = chip.RenderTransform = new TranslateTransform(offset, 0);
        }
    }
    public void Say(string msg, double sec = 4.4)
    {
        words.Text = msg;
        words.ToolTip = msg;
        speechEnd = Time + sec;
        talkEnd = Min(speechEnd, Time + .85 + msg.Length * .036);
        RefreshTag();
        if (!p.Static)
            speech.BeginAnimation(OpacityProperty, new DoubleAnimation(.35, 1, TimeSpan.FromMilliseconds(135)));
    }
    public void RefreshTag()
    {
        bool show = Time < speechEnd;
        speech.Visibility = show ? Visibility.Visible : Visibility.Hidden;
        string text = p.HasTimer ? (p.Paused > 0 ? "已暂停" : p.Break ? "休息" : "专注") + "  " + Buddy.Clock(p.Left(DateTime.UtcNow)) :
            p.DesktopStats ? $"CPU {app.Metrics.Cpu}%    内存 {app.Metrics.Memory}%" + (app.Metrics.Power >= 0 ? $"    电量 {app.Metrics.Power}%" : "") : "";
        indicator.Text = text;
        chip.Visibility = !show && text != "" ? Visibility.Visible : Visibility.Hidden;
    }
    public void Do(Act act, double duration)
    {
        current = act;
        until = Time + duration;
        actionStart = Time;
        walk = false;
        roamAt = until + r.Next(25, 58);
        if (!drag)
            UpdateFrame();
    }
    public void Rest(Act act)
    {
        singleClick.Stop();
        Posture = act;
        until = 0;
        walk = false;
        roamAt = Time + 40;
        decision = Time + r.Next(20, 35);
        if (act != Act.Idle)
            p.Follow = false;
        UpdateFrame();
    }
    public void NextPose(int delta)
    {
        Act[] list = { Act.Idle, Act.Wave, Act.Wink, Act.Sit, Act.Read, Act.Tea, Act.Star, Act.Hug, Act.Think, Act.Sleep };
        Rest(list[(Max(0, Array.IndexOf(list, Posture)) + delta + list.Length) % list.Length]);
    }
    void Keys(object sender, KeyEventArgs e)
    {
        if (!e.IsRepeat)
        {
            switch (e.Key)
            {
                case Key.Left:
                    left = 1;
                    Rest(Act.Idle);
                    break;
                case Key.Right:
                    right = 1;
                    Rest(Act.Idle);
                    break;
                case Key.Up:
                    Rest(Act.Idle);
                    break;
                case Key.Down:
                    Rest(Act.Sit);
                    break;
                case Key.O:
                    NextPose(-1);
                    break;
                case Key.P:
                    NextPose(1);
                    break;
                case Key.E:
                    NextPose(r.Next(1, 10));
                    break;
                case Key.Space:
                    app.Interact(Act.Jump);
                    break;
                case Key.Enter:
                    app.Open();
                    break;
                case Key.Escape:
                    app.StopToy();
                    speechEnd = 0;
                    RefreshTag();
                    Rest(Act.Idle);
                    break;
                default:
                    return;
            }
        }
        e.Handled = true;
    }
    void Down(object sender, MouseButtonEventArgs e)
    {
        if (speech.IsMouseOver || chip.IsMouseOver)
            return;
        singleClick.Stop();
        app.StopToy();
        Activate();
        Focus();
        if (e.ClickCount == 2)
        {
            CancelDrag();
            app.Open();
            e.Handled = true;
            return;
        }
        if (e.ClickCount > 2)
            return;
        pressed = true;
        walk = false;
        grab = lastCursor = WF.Cursor.Position;
        origin = Native.Bounds(this).Location;
        touch = e.GetPosition(actor);
        shaken = false;
        mouseTime = Time;
        pressedTarget = Custom == null ? Contact.Resolve(actor.Current.A, touch, actor.ActualWidth, actor.ActualHeight) : Target.None;
        CaptureMouse();
        e.Handled = true;
    }
    void CancelDrag()
    {
        pressed = drag = false;
        Cursor = Cursors.Hand;
        if (IsMouseCaptured)
            ReleaseMouseCapture();
    }
    void Move(object sender, MouseEventArgs e)
    {
        if (pressed)
        {
            if (e.LeftButton != MouseButtonState.Pressed)
            {
                CancelDrag();
                return;
            }
            DP loc = WF.Cursor.Position;
            if (!drag && Abs(loc.X - grab.X) + Abs(loc.Y - grab.Y) > 7)
            {
                drag = true;
                Cursor = Cursors.SizeAll;
                until = 0;
                actionStart = Time;
                if (p.Follow)
                {
                    p.Follow = false;
                    app.Saved();
                }
            }
            if (drag)
            {
                double vx = Clamp((loc.X - lastCursor.X) / Max(.009, Time - mouseTime), -2000, 2000);
                if (Abs(speed) > 630 && Abs(vx) > 780 && Sign(speed) != Sign(vx))
                    shaken = true;
                speed = speed * .67 + vx * .33;
                mouseTime = Time;
                lastCursor = loc;
                Locate(origin.X + loc.X - grab.X, origin.Y + loc.Y - grab.Y);
            }
        }
        else if (actor.IsMouseOver && e.GetPosition(actor).Y < actor.Height * .42 && Posture != Act.Sleep && !p.Static)
        {
            if (Time - lastRub > 1.1)
                rubbed = 0;
            DP pt = WF.Cursor.Position;
            rubbed += Min(30, Abs(pt.X - lastCursor.X));
            lastCursor = pt;
            lastRub = Time;
            if (rubbed > 280 && Time > until - .1)
            {
                rubbed = 0;
                app.Interact(Act.Pat);
            }
        }
    }
    void Up(object sender, MouseButtonEventArgs e)
    {
        if (!pressed)
            return;
        bool moved = drag;
        CancelDrag();
        e.Handled = true;
        if (moved)
        {
            var b = Native.Bounds(this);
            Locate(b.X, b.Y, true);
            if (shaken)
                app.React(Act.Shock, "哇，整个海特洛都在转……", 2.4);
            else
                app.React(Act.Jump, Buddy.Pick("这里的风景不错！", "坐标已更新。", "安全着陆！"), 1.12);
            app.Saved();
            return;
        }
        pendingTarget = pressedTarget;
        pendingTouch = TouchAt(touch.Y / actor.ActualHeight);
        singleClick.Start();
    }
    public static Act TouchAt(double y) => y < .365 ? Act.Pat : y < .54 ? Act.Wink : y < .793 ? Act.Hug : Act.Jump;
    void UpdateFrame()
    {
        var now = Time;
        double dt = Clamp(now - last, 0, .12);
        last = now;
        if (now >= speechEnd && speech.Visibility == Visibility.Visible)
            RefreshTag();
        if (now - mouseTime > .065)
            speed *= .78;
        var b = Native.Bounds(this);
        var cursor = WF.Cursor.Position;
        double gx = Clamp((cursor.X - b.X - b.Width / 2d) / 220, -1, 1);
        double gy = Clamp((cursor.Y - b.Bottom + actor.Height * VisualTreeHelper.GetDpi(this).DpiScaleY * .55) / 190, -1, 1);
        if (p.Static || !p.Gaze)
            gx = gy = 0;
        lookX += (gx - lookX) * Min(1, dt * 8);
        lookY += (gy - lookY) * Min(1, dt * 8);
        bool free = app.Toy == null && now >= until && !pressed && !drag && !p.Static && Posture == Act.Idle && !p.HasTimer && !app.PanelVisible && !app.MenuVisible && !Through;
        bool stepping = false;
        if (free && now >= decision && !walk && !p.Follow && !IsMouseOver)
        {
            var acts = new[] { Act.Think, Act.Wave, Act.Star, Act.Tea, Act.Yawn, Act.Read, Act.Sit, Act.Wink, Act.Game, Act.Spin, Act.Jump };
            var auto = p.Energy < 26 ? Act.Sleep : p.Food < 30 ? Act.Eat : acts[r.Next(acts.Length)];
            if (auto == Act.Sleep)
                p.Change(0, 0, 5, 0);
            if (auto == Act.Eat)
                p.Change(0, 9, 0, 0);
            Do(auto, auto switch
            {
                Act.Jump => 1.1,
                Act.Spin => 2.09,
                Act.Read or Act.Game or Act.Sleep or Act.Sit => r.Next(7, 16),
                _ => r.Next(2, 5)
            });
            decision = now + r.Next(34, 72);
            return;
        }
        if (!free || !p.Roam || IsMouseOver)
            walk = false;
        if (free && p.Roam && now >= roamAt && !walk && !p.Follow && !IsMouseOver)
        {
            var area = WF.Screen.FromHandle(Native.Handle(this)).WorkingArea;
            int to = Clamp(b.X + (r.Next(2) == 0 ? -1 : 1) * r.Next(85, 300), area.Left, Max(area.Left, area.Right - b.Width));
            walk = Abs(to - b.X) > 20;
            walkingTo = to;
            roamAt = now + r.Next(48, 110);
        }
        int dir = right - left;
        if (!pressed && (dir != 0 || (free && (walk || p.Follow))))
        {
            double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
            double dx = dir * 290 * scale * dt, dy = 0;
            if (dir == 0)
            {
                double dest = walk ? walkingTo : cursor.X - b.Width / 2d;
                dx = dest - b.X;
                if (!walk)
                {
                    dy = cursor.Y - b.Bottom + actor.Height * scale * .50;
                    double len = Sqrt(dx * dx + dy * dy), target = Max(105, actor.Width * .51) * scale;
                    var strength = Clamp((len - target) / Max(1, len), 0, 300 * dt * scale / Max(1, len));
                    dx *= strength;
                    dy *= strength;
                }
                else
                {
                    dx = Clamp(dx, -84 * scale * dt, 84 * scale * dt);
                    if (Abs(dest - b.X) < 2)
                        walk = false;
                }
            }
            if (Abs(dx) + Abs(dy) > .8)
            {
                if (Abs(dx) > .8)
                    direction = Sign(dx);
                Locate(b.X + (int)Round(dx), b.Y + (int)Round(dy));
                stepping = (b.X != p.X || b.Y != p.Y);
                if (!stepping)
                    walk = false;
            }
        }
        Act act = drag ? Act.Lift : stepping ? Act.Walk : now < until ? current : Posture != Act.Idle ? Posture : p.EndUtc.HasValue ? p.Break ? Act.Tea : Act.Focus : Act.Idle;
        if (shown != act)
        {
            shown = act;
            actionStart = now;
        }
        var next = new Pose(act, now, lookX, lookY, p.Suit, now - actionStart, now < talkEnd ? 1 : 0, p.Static, p.Accessory, speed, direction);
        if (Custom == null && !(p.Static && actor.Current.Still && actor.Current.A == next.A && actor.Current.Suit == p.Suit && actor.Current.Accessory == p.Accessory))
            actor.Render(next);
        int ms = drag || stepping || dir != 0 ? 28 : p.Static || Custom != null ? 180 : p.Eco ? 100 : act == Act.Idle || act == Act.Sleep ? 64 : 36;
        if (frames.Interval.TotalMilliseconds != ms)
            frames.Interval = TimeSpan.FromMilliseconds(ms);
    }
}
