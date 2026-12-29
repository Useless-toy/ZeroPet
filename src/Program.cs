using System.Threading;
namespace ZeroPet;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        bool qa = args.Contains("--qa");
        bool tools = qa || args.Contains("--memory") || args.Contains("--samples") || args.Contains("--showcase") || args.Contains("--art");
        Store store = new(tools ? Path.GetFullPath("checks/test-profile") : null);
        try
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("zh-CN");
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("Theme.xaml", UriKind.Relative) });
            if (args.Contains("--samples"))
            {
                MotionSticker.Samples();
                return 0;
            }
            if (args.Contains("--showcase"))
            {
                Showcase.Render(args.SkipWhile(s => s != "--ffmpeg").Skip(1).FirstOrDefault());
                return 0;
            }
            if (args.Contains("--art"))
            {
                Export.Sheet("checks");
                Export.Proof("checks");
                Export.IconFile("src/Assets/Zero.ico");
                return 0;
            }
            if (args.Contains("--memory"))
                return Verify.MemoryCheck(store);
            if (qa)
                return Verify.Run(app, store);
            using var mutex = new Mutex(true, @"Local\ZeroPet.Daily.Single.1", out bool fresh);
            using var activate = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\ZeroPet.Daily.Open.1");
            if (!fresh)
            {
                activate.Set();
                return 0;
            }
            var buddy = new Companion(store);
            var reg = ThreadPool.RegisterWaitForSingleObject(activate, (_, _) => app.Dispatcher.BeginInvoke(new Action(() => { buddy.ShowPet(true); buddy.Open(); })), null, -1, false);
            app.SessionEnding += (_, _) => buddy.End(false);
            app.Exit += (_, _) => { reg.Unregister(null); buddy.Dispose(); };
            app.DispatcherUnhandledException += (_, e) => { store.Log(e.Exception); buddy.Dispose(); };
            buddy.Begin();
            return app.Run();
        }
        catch (Exception e)
        {
            store.Log(e);
            if (tools)
                File.WriteAllText("checks/error.txt", e.ToString());
            else
                MessageBox.Show("运行遇到问题。详细记录位于 " + store.Folder + Environment.NewLine + e.Message, "零号桌宠", MessageBoxButton.OK, MessageBoxImage.Error);
            return 1;
        }
    }
}

public sealed class Companion : IDisposable
{
    public readonly Profile P;
    public readonly Store Data;
    public readonly Meter Metrics = new();
    public readonly Speaker Voice = new();
    public readonly PetWindow Pet;
    public Desk? Panel;
    public bool PanelVisible => Panel?.IsVisible == true && Panel.WindowState != WindowState.Minimized;
    public bool MenuVisible => menu?.IsOpen == true;
    public bool Ending
    {
        get; private set;
    }
    public string Latest { get; private set; } = "";
    public bool Testing
    {
        get;
    }
    readonly DispatcherTimer tick = new() { Interval = TimeSpan.FromSeconds(1) };
    readonly DispatcherTimer saveSoon = new() { Interval = TimeSpan.FromMilliseconds(700) };
    WF.NotifyIcon? tray;
    internal ContextMenu? menu;
    bool hidden, full, disposed, warned;
    readonly Queue<string> messages = new();
    int elapsed, nextTalk = 100, nextToast, lastHour, lastPower = -1;
    int lastBadges, level;
    string? lastNotice;
    DateTime fullscreenOverride;
    public Companion(Store store, bool testing = false)
    {
        Testing = testing;
        Data = store;
        P = testing ? new() : store.Load();
        P.Day(DateTime.Now);
        Pet = new(this);
        Application.Current.MainWindow = Pet;
        lastBadges = P.Badges().Count(x => x.Got);
        level = P.Level;
        lastHour = DateTime.Now.Hour;
        tick.Tick += (_, _) => Tick();
        saveSoon.Tick += (_, _) => { saveSoon.Stop(); Save(); };
        Latest = "海风正好，今天想接什么委托？";
    }
    public void Begin()
    {
        Metrics.Read();
        if (!Testing)
        {
            var icon = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/Zero.ico"));
            using var s = icon.Stream;
            tray = new WF.NotifyIcon { Icon = new System.Drawing.Icon(s, 32, 32), Text = "零号桌宠 · 双击找回零，右键打开菜单", Visible = true };
            tray.MouseClick += (_, e) => { if (e.Button == WF.MouseButtons.Right) Menu(); };
            tray.MouseDoubleClick += (_, e) => { if (e.Button == WF.MouseButtons.Left) ShowPet(true); };
            tray.BalloonTipClicked += (_, _) => { ShowPet(); Open(3); };
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += DisplayChanged;
            Microsoft.Win32.SystemEvents.PowerModeChanged += PowerChanged;
        }
        Pet.Show();
        Pet.Do(Act.Wave, 3.5);
        Pet.Say(P.Days == 1 ? "我是零！点掌心击掌，双击打开面板。" : Buddy.Greeting(lastHour) + "，" + P.Nick + "。我回来啦！", 6.5);
        if (!Testing)
        {
            tick.Start();
            Saved();
        }
    }
    void DisplayChanged(object? sender, EventArgs e) => Pet.Dispatcher.BeginInvoke(new Action(Pet.Fit));
    void PowerChanged(object? sender, Microsoft.Win32.PowerModeChangedEventArgs e)
    {
        if (e.Mode == Microsoft.Win32.PowerModes.Resume)
            Pet.Dispatcher.BeginInvoke(new Action(() => { Pet.Fit(); Tick(); }));
    }
    public void Saved(bool refresh = false)
    {
        if (refresh)
            Panel?.Refresh();
        if (Testing)
            return;
        saveSoon.Stop();
        saveSoon.Start();
    }
    void Save()
    {
        if (Testing)
            return;
        if (!Data.Save(P) && !warned)
        {
            warned = true;
            Pet.Say("存档写入失败，请检查本地磁盘空间。", 7);
        }
    }
    public void Open(int page = 0)
    {
        if (Toy != null)
            StopToy();
        if (Ending)
            return;
        if (Panel == null)
        {
            Panel = new(this);
            Panel.Closed += (_, _) => Panel = null;
        }
        Panel.Go(page);
        if (!Panel.IsVisible)
        {
            Panel.Show();
            Panel.Dock();
        }
        if (Panel.WindowState == WindowState.Minimized)
            Panel.WindowState = WindowState.Normal;
        Panel.Activate();
    }
    public StarToy? Toy
    {
        get; private set;
    }
    public void StopToy()
    {
        if (Toy == null)
            return;
        var old = Toy;
        Toy = null;
        old.Close();
        Pet.Rest(Act.Idle);
    }
    public void ThrowStar()
    {
        StopToy();
        ShowPet();
        Panel?.Close();
        P.Follow = false;
        Pet.Rest(Act.Idle);
        React(Act.Cheer, "追星星！抓住它，还能再抛一次。", 1.0);
        Toy = new StarToy(this);
        Toy.Show();
    }
    public void HidePet()
    {
        StopToy();
        hidden = true;
        Pet.Hide();
    }
    public void ShowPet(bool restore = false)
    {
        hidden = full = false;
        fullscreenOverride = DateTime.Now.AddSeconds(8);
        Pet.Show();
        if (Pet.Through)
            Pet.ThroughMode(false);
        if (restore)
        {
            StopToy();
            Pet.Home();
            Pet.Rest(Act.Idle);
            React(Act.Wave, "到啦！双击我打开面板。", 2.5);
        }
        else
            Pet.Fit();
    }
    public void React(Act action, string text, double duration = 3.1, bool speak = true)
    {
        Latest = text;
        Pet.Do(action, duration);
        Pet.Say(text, Clamp(text.Length * .2, 3.6, 9));
        if (P.Voice && speak && !Testing && !full && !hidden)
            Voice.Say(text);
        Panel?.Refresh();
        Saved();
    }
    public void Interact(Act a)
    {
        if (!Pet.IsVisible)
            ShowPet();
        StopToy();
        if (Pet.Posture != Act.Idle)
            Pet.Rest(Act.Idle);
        string line;
        double seconds = 3;
        switch (a)
        {
            case Act.Wave:
                line = "来，点一下我的掌心！";
                seconds = 5;
                break;
            case Act.Sprout:
                line = "呆毛弹了一下！";
                seconds = 1.85;
                break;
            case Act.Pat:
                P.Pats++;
                P.Change(6, 0, 1, 2);
                line = Buddy.Pick("唔……再摸一会儿吧。", "呆毛要翘起来啦。", "手心暖暖的，好舒服。", "这里是零的充电开关！");
                break;
            case Act.Wink:
                P.Change(4);
                line = Buddy.Pick("欸，被你发现我在看你了。", "别戳啦，要笑场了！", "噗，轮到我戳你啦。");
                seconds = 1.8;
                break;
            case Act.Hug:
                P.Change(7, 0, 3, 3);
                line = Buddy.Pick("给你一个满格拥抱。", "今天也辛苦啦，" + P.Nick + "。", "靠过来，分你一点好心情。");
                break;
            case Act.Jump:
                P.Change(4, 0, -1);
                line = Buddy.Pick("起跳！", "再高一点点就够到星星啦！", "鞋带系好了，出发！");
                seconds = 1.1;
                break;
            case Act.Eat:
                line = P.Food >= 98 ? "吃饱了，这一口就留给你吧。" : Buddy.Pick("刚烤好的面包，外脆里软！", "好香！下次一起来做吧。");
                P.Meals++;
                P.Change(4, 18, 3, 2);
                seconds = 4;
                break;
            case Act.Tea:
                P.Change(4, 3, 10, 2);
                line = Buddy.Pick("一起喝一口？", "碰杯！给忙碌的你续杯。");
                seconds = 4;
                break;
            case Act.Dance:
                P.Change(10, -3, -4, 3);
                line = "跟上我的节拍，一、二、三！";
                seconds = 6.6;
                break;
            case Act.Star:
                P.Change(2);
                line = P.Fortune(DateTime.Today);
                seconds = 5;
                break;
            case Act.Read:
                line = "我找到了一页有趣的委托。一起看？";
                P.Change(2, 0, 2);
                seconds = 10;
                break;
            case Act.Sleep:
                Pet.Rest(Act.Sleep);
                P.Change(1, 0, 8);
                line = "我先眯一会儿。点我就会醒哦。";
                seconds = .5;
                break;
            case Act.Sit:
                Pet.Rest(Act.Sit);
                line = "好，那我坐在这里陪你。";
                seconds = .5;
                break;
            case Act.Idle:
                Pet.Rest(Act.Idle);
                line = "我准备好啦。";
                seconds = .4;
                break;
            case Act.Spin:
                P.Change(4, 0, -1);
                line = "一圈、两圈……站稳！";
                seconds = 2.09;
                break;
            default:
                P.Change(3);
                line = Buddy.Pick("在呢！", "今天也请多关照。", "海特洛的风，吹到你的桌面啦。");
                break;
        }
        React(a, line, seconds);
    }
    public void Chat(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return;
        var (a, line) = Buddy.Respond(P, input, DateTime.Now, Metrics.Summary);
        if (a == Act.Sleep)
            Pet.Rest(a);
        else if (Pet.Posture == Act.Sleep)
            Pet.Rest(Act.Idle);
        if (a == Act.Pat)
            P.Pats++;
        if (a == Act.Eat)
            P.Meals++;
        P.Change(1, a == Act.Eat ? 12 : 0, a == Act.Tea ? 8 : 0);
        React(a, line, a switch
        {
            Act.Dance => 6.6,
            Act.Spin => 2.09,
            Act.Wave or Act.Game => 5,
            Act.Jump => 1.1,
            Act.Sprout => 1.85,
            _ => 3.8
        });
        Pet.RefreshTag();
    }
    public void Follow()
    {
        StopToy();
        bool on = !P.Follow;
        Pet.Rest(Act.Idle);
        P.Follow = on;
        if (on)
        {
            P.Static = false;
            P.Roam = false;
        }
        React(Act.Wave, on ? "收起面板，带我去逛逛吧。拖住我就能停下。" : "我就待在这里。", 2.1);
    }
    public void ToggleSize()
    {
        P.Mini = !P.Mini;
        Pet.SetSize();
        Saved(true);
    }
    public void Snooze()
    {
        if (lastNotice == null)
            return;
        P.AddAlarm(lastNotice, DateTime.Now.AddMinutes(5), 0);
        lastNotice = null;
        React(Act.Wave, "好，五分钟后再提醒你。", 2);
        Panel?.Go(3);
    }
    public void Tick()
    {
        DateTime now = DateTime.Now, utc = DateTime.UtcNow;
        elapsed++;
        P.Seconds++;
        if (elapsed % 2 == 0)
        {
            bool should = P.AutoHide && !hidden && !Pet.IsMoving && now > fullscreenOverride && Native.Fullscreen(Pet, Panel);
            if (should != full)
            {
                full = should;
                if (!hidden)
                {
                    if (full)
                        Pet.Hide();
                    else
                        Pet.Show();
                }
            }
        }
        int interval = PanelVisible && Panel!.Page == 4 ? 2 : 10;
        if (elapsed % interval == 0 || elapsed == 2)
        {
            Metrics.Read(PanelVisible && Panel!.Page == 4);
            if (Metrics.Power is >= 0 and <= 20 && !Metrics.Charging && (lastPower > 20 || lastPower < 0) && !P.Quiet)
                messages.Enqueue($"电量只剩 {Metrics.Power}% 了，给电脑充个电吧。");
            if (Metrics.Power >= 100 && Metrics.Charging && lastPower is >= 0 and < 100 && !P.Quiet)
                messages.Enqueue("电池已经充满啦。");
            lastPower = Metrics.Power;
        }
        var due = P.Check(now, utc);
        if (due.Count > 0)
        {
            foreach (var text in due)
                messages.Enqueue(text);
            Saved();
            if (PanelVisible && Panel!.Page == 3)
                Panel.ReloadNotices();
        }
        if (elapsed % 30 == 0)
        {
            P.Decay(utc, Pet.Posture == Act.Sleep);
            if (!PanelVisible)
                Sprites.KeepCurrent(P.Suit);
            Save();
        }
        if (now.Hour != lastHour)
        {
            lastHour = now.Hour;
            if (!P.Quiet && (P.Hourly || lastHour is 8 or 12 or 18) && !P.HasTimer && !full && !hidden && Pet.Posture != Act.Sleep)
            {
                if (lastHour is 8 or 12 or 18)
                {
                    React(Act.Eat, $"{lastHour} 点啦！别忘了按时吃饭。", 4.5);
                    P.Change(0, 5, 0, 0);
                }
                else
                    React(Act.Wave, $"现在是 {lastHour} 点。", 2.7);
            }
        }
        int badges = P.Badges().Count(x => x.Got);
        if (messages.Count > 0 && elapsed >= nextToast)
        {
            var text = messages.Dequeue();
            nextToast = elapsed + 8;
            lastNotice = text;
            Latest = text;
            Pet.Say(text, 8);
            Pet.Do(Act.Cheer, 3);
            if ((!Pet.IsVisible || !P.OnTop || Pet.Through) && tray != null)
            {
                tray.BalloonTipTitle = "零号桌宠 · 提醒";
                tray.BalloonTipText = text;
                tray.ShowBalloonTip(8000);
            }
            if (!Testing && P.Chime)
                System.Media.SystemSounds.Exclamation.Play();
            if (!Testing && P.Voice)
                Voice.Say(text);
        }
        else if ((level != P.Level || badges > lastBadges) && !P.Quiet && elapsed > nextToast && !P.HasTimer)
        {
            if (level != P.Level)
                Pet.Say("亲密度升到了 Lv." + P.Level + " · " + P.Title + "！", 4);
            else if (elapsed > 3)
                Pet.Say("解锁新徽章啦！到「相册」里看看吧。", 3.8);
        }
        else if (elapsed >= nextTalk && elapsed > nextToast)
        {
            nextTalk = elapsed + (P.ChatFrequency == 2 ? Random.Shared.Next(120, 220) : Random.Shared.Next(450, 780));
            if (!P.Quiet && !P.HasTimer && !P.Static && !P.Follow && P.ChatFrequency != 0 && Pet.Posture == Act.Idle && Pet.IsVisible && !PanelVisible && !Pet.IsMoving)
            {
                string line = P.Food < 30 ? "我好像闻到面包的香味了。" : P.Energy < 30 ? "我想休息一下，你也歇会儿吧。" : Metrics.Cpu > 85 ? "电脑有点忙，我会安静等你。" :
                        Buddy.Pick("刚才有一颗星星从屏幕边上溜过去了。", "要不要来一局接星星？", "偶尔把目光移到窗外，让眼睛也放个假。", "今日委托，收集一个好心情。", "有个小秘密，摸摸头会给我充电。", "想听个建议？去倒杯温水吧。", "今天的海特洛适合散步。");
                React(Act.Think, line, 3.3, false);
            }
        }
        level = P.Level;
        lastBadges = badges;
        Pet.RefreshTag();
        if (PanelVisible)
            Panel!.Refresh();
    }
    public void Menu()
    {
        if (Ending || MenuVisible)
            return;
        var cm = menu = new ContextMenu { FontFamily = new FontFamily("Microsoft YaHei UI"), FontSize = 13, MinWidth = 192, Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint };
        void Add(string name, Action action, string icon)
        {
            var item = new MenuItem { Header = name, Icon = UI.Glyph(icon, 15, "576ADD") };
            item.Click += (_, _) => action();
            cm.Items.Add(item);
        }
        void Line() => cm.Items.Add(new Separator { Margin = new Thickness(6, 3, 6, 3) });
        Add("打开陪伴面板", () => Open(), "\uE80F");
        if (hidden || full || Pet.Through)
            Add("找回零 · 关闭穿透", () => ShowPet(true), "\uE777");
        if (lastNotice != null)
            Add("5 分钟后再提醒", Snooze, "\uE823");
        Line();
        Add("挥手 · 击掌", () => Interact(Act.Wave), "\uE7C9");
        Add("摸摸头", () => Interact(Act.Pat), "\uEB51");
        Add("喂个面包", () => Interact(Act.Eat), "\uED56");
        Add(Pet.Posture == Act.Sleep ? "叫醒零" : "小睡一会", () => Interact(Pet.Posture == Act.Sleep ? Act.Idle : Act.Sleep), "\uE708");
        Add(P.Follow ? "停止跟随" : "跟随鼠标", Follow, "\uE7C9");
        Add(Toy == null ? "抛颗星星" : "结束追星", () => { if (Toy == null) ThrowStar(); else StopToy(); }, "\uE735");
        Add("一起玩游戏", () => Open(1), "\uE7FC");
        Add("专注与待办", () => Open(2), "\uE916");
        Add("提醒与闹钟", () => Open(3), "\uE823");
        Add("换装与相册", () => Open(5), "\uEB9F");
        Line();
        Add(P.Mini ? "恢复大小" : "迷你模式", ToggleSize, "\uE8A7");
        Add(P.OnTop ? "取消置顶" : "保持置顶", () => { Pet.Topmost = P.OnTop = !P.OnTop; Saved(true); }, "\uE718");
        Add(Pet.Through ? "关闭鼠标穿透" : "鼠标穿透", () => Pet.ThroughMode(!Pet.Through), "\uE962");
        Add("偏好设置", () => Open(6), "\uE713");
        Add(hidden ? "显示桌宠" : "隐藏到托盘", () => { if (hidden) ShowPet(); else HidePet(); }, "\uE921");
        Add("退出零号桌宠", () => End(), "\uE7E8");
        if (Testing)
            cm.Opacity = 0;
        if (Pet.IsVisible && !Pet.Through && !Testing)
            Pet.Activate();
        cm.IsOpen = true;
    }
    public void End(bool goodbye = true)
    {
        if (Ending)
            return;
        Ending = true;
        StopToy();
        tick.Stop();
        Save();
        if (goodbye && Pet.IsVisible && !Testing)
        {
            Panel?.Hide();
            Pet.Do(Act.Wave, 1.15);
            Pet.Say("下次见，" + P.Nick + "！", 1.3);
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1150) };
            timer.Tick += (_, _) => { timer.Stop(); Application.Current.Shutdown(); };
            timer.Start();
        }
        else if (goodbye)
            Application.Current.Shutdown();
    }
    public void Dispose()
    {
        if (disposed)
            return;
        disposed = Ending = true;
        StopToy();
        tick.Stop();
        saveSoon.Stop();
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= DisplayChanged;
        Microsoft.Win32.SystemEvents.PowerModeChanged -= PowerChanged;
        Save();
        Voice.Dispose();
        if (tray != null)
        {
            tray.Visible = false;
            tray.Icon?.Dispose();
            tray.Dispose();
        }
    }
}
