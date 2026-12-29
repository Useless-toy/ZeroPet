using System.Diagnostics;
namespace ZeroPet;

// Motion is in physical screen pixels. The toy never hooks input outside its own window.
public sealed class Flight
{
    public double X, Y, Vx, Vy, Radius;
    public DR Area;
    public Flight(DR area, double radius, double x, double y, double vx, double vy)
    {
        Area = area;
        Radius = radius;
        X = x;
        Y = y;
        Vx = vx;
        Vy = vy;
    }
    public void Step(double delta, double scale)
    {
        while (delta > 0)
        {
            double dt = Min(delta, 1d / 100);
            delta -= dt;
            Vy += 1650 * scale * dt;
            X += Vx * dt;
            Y += Vy * dt;
            if (X < Area.Left + Radius || X > Area.Right - Radius)
            {
                X = Clamp(X, Area.Left + Radius, Area.Right - Radius);
                Vx *= -.67;
            }
            if (Y < Area.Top + Radius)
            {
                Y = Area.Top + Radius;
                Vy = Abs(Vy) * .72;
            }
            if (Y >= Area.Bottom - Radius)
            {
                Y = Area.Bottom - Radius;
                Vy *= -.57;
                if (Abs(Vy) < 55 * scale)
                {
                    Vy = 0;
                    Vx *= Pow(.021, dt);
                }
                else
                    Vx *= .74;
            }
        }
    }
}

public sealed class StarToy : Window
{
    readonly Companion buddy;
    readonly PetWindow pet;
    readonly DispatcherTimer loop = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(20) };
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly Flight f;
    readonly double scale;
    double last, release, mouseT;
    bool grabbed;
    DP previous;
    readonly Gem gem = new();
    public StarToy(Companion c)
    {
        buddy = c;
        pet = c.Pet;
        Title = "零 · 星光";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Background = Brushes.Transparent;
        AllowsTransparency = true;
        ShowActivated = false;
        ShowInTaskbar = false;
        Topmost = true;
        Width = Height = 62;
        if (c.Testing)
        {
            Opacity = 0;
            Topmost = false;
        }
        Content = gem;
        Cursor = Cursors.Hand;
        var bounds = Native.Bounds(pet);
        var area = WF.Screen.FromHandle(Native.Handle(pet)).WorkingArea;
        scale = VisualTreeHelper.GetDpi(pet).DpiScaleX;
        double x = bounds.Left + bounds.Width * .5, y = bounds.Bottom - 90 * scale;
        int direction = x > area.Left + area.Width * .5 ? -1 : 1;
        f = new(area, 26 * scale, x, y, scale * direction * Random.Shared.Next(450, 720), -scale * Random.Shared.Next(655, 867));
        Left = pet.Left;
        Top = pet.Top;
        SourceInitialized += (_, _) => Native.ToolWindow(this, false);
        Loaded += (_, _) => { clock.Restart(); Update(); loop.Start(); };
        Closed += (_, _) => { loop.Stop(); if (IsMouseCaptured) ReleaseMouseCapture(); };
        MouseRightButtonUp += (_, _) => buddy.StopToy();
        MouseLeftButtonDown += (_, e) =>
        {
            if (grabbed)
                return;
            grabbed = true;
            previous = WF.Cursor.Position;
            mouseT = clock.Elapsed.TotalSeconds;
            f.Vx = f.Vy = 0;
            CaptureMouse();
            e.Handled = true;
        };
        MouseLeftButtonUp += (_, e) => { Release(); e.Handled = true; };
        LostMouseCapture += (_, _) => { if (grabbed) Release(); };
        loop.Tick += (_, _) => Update();
    }
    void Release()
    {
        grabbed = false;
        if (IsMouseCaptured)
            ReleaseMouseCapture();
        release = clock.Elapsed.TotalSeconds;
        if (Abs(f.Vx) + Abs(f.Vy) < 40)
        {
            f.Vx = scale * (f.X > f.Area.Left + f.Area.Width * .5 ? -360 : 360);
            f.Vy = -460 * scale;
        }
    }
    void Update()
    {
        double now = clock.Elapsed.TotalSeconds, dt = Clamp(now - last, 0, .075);
        last = now;
        if (!pet.IsVisible || pet.IsMoving || pet.Through || buddy.Ending || now > 65)
        {
            buddy.StopToy();
            return;
        }
        if (grabbed)
        {
            var pos = WF.Cursor.Position;
            double duration = Max(.01, now - mouseT);
            f.Vx = Clamp(f.Vx * .52 + (pos.X - previous.X) / duration * .48, -1300 * scale, 1300 * scale);
            f.Vy = Clamp(f.Vy * .52 + (pos.Y - previous.Y) / duration * .48, -1250 * scale, 1000 * scale);
            previous = pos;
            mouseT = now;
            f.X = Clamp(pos.X, f.Area.Left + f.Radius, f.Area.Right - f.Radius);
            f.Y = Clamp(pos.Y, f.Area.Top + f.Radius, f.Area.Bottom - f.Radius);
        }
        else
            f.Step(dt, scale);
        var window = Native.Bounds(this);
        Native.Place(this, (int)Round(f.X - window.Width / 2d), (int)Round(f.Y - window.Height / 2d));
        gem.Time = now;
        gem.InvalidateVisual();
        if (now - release < .9 || grabbed)
            return;
        var b = Native.Bounds(pet);
        double dx = f.X - (b.Left + b.Width * .5), dy = f.Y + f.Radius - b.Bottom;
        double length = Sqrt(dx * dx + dy * dy);
        if ((length < Max(70 * scale, pet.DisplayWidth * .46) && now - release > 1.25) || now - release > 13)
        {
            buddy.StopToy();
            if (length > Max(100 * scale, pet.DisplayWidth * .58))
            {
                buddy.React(Act.Think, "星星飞远了，下次我一定接住！", 2.4);
                return;
            }
            buddy.P.Change(7, 0, -1, 4);
            buddy.React(Act.Star, Buddy.Pick("接到了！许个愿吧。", "找到了，星光分你一半。", "这颗最亮，送给你！"), 4.3);
            return;
        }
        double ratio = Min(1, (240 + now * 16) * scale * dt / Max(.5, length));
        pet.Chase(b.X + (int)Round(dx * ratio), b.Y + (int)Round(dy * ratio));
    }
    sealed class Gem : FrameworkElement
    {
        public double Time;
        protected override void OnRender(DrawingContext dc)
        {
            dc.PushTransform(new TranslateTransform(31, 31));
            dc.DrawEllipse(Art.Ink("~EEFFFBAC/77FFDF4D/00FFD633"), null, new(0, 0), 30.5, 30.5);
            dc.PushTransform(new RotateTransform(24 * Sin(Time * 5)));
            dc.DrawGeometry(Art.Ink("FFFBBB/FFDC46/FF9346"), new Pen(Brushes.White, 2.4) { LineJoin = PenLineJoin.Round },
                Art.Path("M0,-22 L6,-8 L22,-6 L11,5 L13,21 L0,12 L-13,21 L-11,5 L-22,-6 L-6,-8Z"));
            dc.DrawEllipse(Art.Ink("58345C"), null, new(-5, 0), 1.8, 3);
            dc.DrawEllipse(Art.Ink("58345C"), null, new(5, 0), 1.8, 3);
            dc.Pop();
            dc.Pop();
        }
    }
}
