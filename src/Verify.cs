using System.Windows.Threading;
using System.Windows.Automation;
using System.Diagnostics;

namespace ZeroPet;
public static class Verify
{
    // Exercise WPF's Deactivated handler without activating another real window.
    sealed class TestDesk(Companion owner) : Desk(owner)
    {
        internal void SimulateFocusLoss() => base.OnDeactivated(EventArgs.Empty);
    }
    static readonly List<string> lines = new();
    static void Assert(bool ok, string label)
    {
        if (!ok)
            throw new InvalidOperationException("Failed: " + label);
        lines.Add("PASS   " + label);
    }
    static void Pump() => Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
    static void RunFor(int ms, Func<bool>? done = null)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) };
        var watch = Stopwatch.StartNew();
        timer.Tick += (_, _) => { if (watch.ElapsedMilliseconds >= ms || done?.Invoke() == true) frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
        timer.Stop();
    }
    static IEnumerable<T> Kids<T>(DependencyObject o) where T : DependencyObject
    {
        if (o is T el)
            yield return el;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++)
            foreach (var child in Kids<T>(VisualTreeHelper.GetChild(o, i)))
                yield return child;
    }
    static void Snapshot(Desk panel, string name)
    {
        panel.UpdateLayout();
        Pump();
        panel.UpdateLayout();
        var target = new RenderTargetBitmap(1320, 984, 144, 144, PixelFormats.Pbgra32);
        target.Render((Visual)panel.Content);
        Export.Png(target, "checks/" + name + ".png");
    }
    static void Logic(Store store)
    {
        var p = new Profile();
        var friday = new DateTime(2026, 12, 25, 23, 59, 50, DateTimeKind.Local);
        var utc = friday.ToUniversalTime();
        p.Day(friday);
        p.Day(friday);
        Assert(p.Days == 1, "daily check-in idempotence");
        var phrase = Buddy.Respond(p, "10秒后提醒我喝水", friday, "");
        Assert(p.Alarms.Count == 1 && p.Alarms[0].Next == friday.AddSeconds(10) && p.Alarms[0].Label == "喝水", "relative reminder by chat");
        p.Check(friday.AddSeconds(9), utc.AddSeconds(9));
        Assert(p.History.Count == 0, "no early reminders");
        Assert(p.Check(friday.AddSeconds(10), utc.AddSeconds(10)).Count == 1 && p.Days == 2 && p.Alarms.Count == 0, "one-time alarm and midnight rollover");
        Assert(p.Check(friday.AddSeconds(11), utc.AddSeconds(11)).Count == 0, "no duplicate notification");
        p.AddAlarm("周一", friday.AddHours(1), 2);
        p.AddAlarm("每天", friday.AddSeconds(50), 1);
        Assert(p.Alarms[0].Next.DayOfWeek == DayOfWeek.Monday, "new weekday alarm skips weekend");
        p.Check(friday.AddDays(4), utc.AddDays(4));
        Assert(p.Alarms.Count == 2 && p.Alarms.All(x => x.Next > friday.AddDays(4)) && p.History.Count == 3, "missed alarms only repeat once upon returning");
        p.Alarms.Clear();
        Buddy.Respond(p, "专注25", friday, "");
        p.TogglePause(utc.AddSeconds(77));
        Assert(p.Left(utc.AddDays(2)) == 1423, "pause snapshot");
        p.TogglePause(utc.AddSeconds(81));
        Assert(p.Left(utc.AddSeconds(82)) == 1422, "resume timer");
        var due = p.EndUtc!.Value;
        var msg = p.Check(due.ToLocalTime(), due);
        Assert(p.Break && p.Left(due) == 300 && p.FocusMinutes == 25 && p.TodayRounds == 1 && msg.Count == 1, "focus completes and auto break starts");
        due = due.AddMinutes(5);
        p.Check(due.ToLocalTime(), due);
        Assert(!p.HasTimer && p.FocusMinutes == 25, "break completes without awarding work");
        p.Start(15, false, utc);
        p.Check(friday.AddDays(1), utc.AddDays(1));
        Assert(!p.HasTimer && p.FocusMinutes == 40, "restart after a long gap");
        p.Water = 15;
        p.Stretch = 60;
        Assert(p.Check(friday, utc).Count == 2 && p.Check(friday.AddMinutes(14), utc.AddMinutes(14)).Count == 0, "water and movement intervals");
        var f = p.Fortune(friday);
        int points = p.Hearts;
        Assert(f == p.Fortune(friday) && points == p.Hearts, "daily fortune reward is unique");
        Buddy.Respond(p, "待办 买牛奶", friday, "");
        Assert(p.Notes.Single().Label == "买牛奶", "to-do via command");
        p.Change(500, 500, -500, 0);
        Assert(p.Energy == 10 && p.Mood == 100 && p.Food == 100, "clamped stats");
        p.Suit = 2;
        p.Nick = "存档测试";
        p.Start(10, false, utc);
        Assert(store.Save(p), "write isolated profile");
        p.Nick = "第二份";
        Assert(store.Save(p) && store.Load().Nick == p.Nick, "atomic replace");
        var old = System.Text.Json.JsonSerializer.Deserialize<Profile>(File.ReadAllText(store.FileName + ".bak"))!;
        Assert(old.Nick == "存档测试" && old.Suit == 2 && old.Notes.Count == 1 && old.EndUtc == p.EndUtc, "backup and timestamp round trip");
        var scratch = new Store(Path.Combine(store.Folder, "corrupt-case"));
        File.WriteAllText(scratch.FileName, "{");
        File.Copy(store.FileName, scratch.FileName + ".bak", true);
        Assert(scratch.Load().Nick == p.Nick, "recover from incomplete JSON");
        Assert(PetWindow.TouchAt(.2) == Act.Pat && PetWindow.TouchAt(.47) == Act.Wink && PetWindow.TouchAt(.67) == Act.Hug && PetWindow.TouchAt(.92) == Act.Jump, "four touch zones");
        var flight = new Flight(new DR(-1920, 0, 1920, 1080), 26, -125, 870, -1040, -730);
        bool contained = true;
        for (int i = 0; i < 700; i++)
        {
            flight.Step(.016, 1);
            contained &= flight.X >= -1920 + 26 && flight.X <= -26 && flight.Y >= 26 && flight.Y <= 1054;
        }
        Assert(contained && Abs(flight.Vy) < 1 && Abs(flight.Vx) < 1, "star physics bounce and settle on negative coordinates");
        Assert(StarField.Points(2) < 0 && StarField.Points(1) == 20 && StarField.Points(0) == 10, "catch game scoring");
    }
    static void Interactions()
    {
        (Act act, Target key, int x, int y)[] spots ={
            (Act.Idle,Target.Tuft,152,32),(Act.Wave,Target.Palm,92,164),
            (Act.Hug,Target.Heart,162,206),(Act.Eat,Target.Bread,161,184),
            (Act.Tea,Target.Cup,161,202),(Act.Star,Target.Star,162,193),
            (Act.Read,Target.Book,161,263),(Act.Game,Target.Pad,161,254)
        };
        var rgba = new byte[4];
        foreach (var (act, key, x, y) in spots)
        {
            foreach (var k in new[] { .275, .40, .665, 1, 1.33, 2, 2.66 })
            {
                if (Contact.Resolve(act, new Point(k * x, k * y), 320 * k, 360 * k) != key)
                    throw new InvalidDataException("scale " + k + " / " + act);
            }
            bool all = true;
            for (int s = 0; s < 3; s++)
            {
                foreach (double e in new[] { .15, .59, 1.15 })
                {
                    var bitmap = Export.Portrait(new(act, e, 0, 0, s, e), 1, false);
                    bitmap.CopyPixels(new Int32Rect(x, y, 1, 1), rgba, 4, 0);
                    all &= rgba[3] > 100;
                }
            }
            Assert(all, "visible target in three outfits with zoom-independent input / " + key);
        }
        Assert(Contact.At(Act.Hug, 20, 20) == Target.None && Contact.At(Act.Idle, 90, 168) == Target.None, "gesture regions inactive outside the current pose");
        Assert(Buddy.Respond(new(), "击掌", DateTime.Now, "").Item1 == Act.Wave, "high-five command");
        Assert(Buddy.Respond(new(), "弹呆毛", DateTime.Now, "").Item1 == Act.Sprout, "hair spring command");
    }
    public static int MemoryCheck(Store store)
    {
        var marks = new List<string>();
        var sw = Stopwatch.StartNew();
        const double mb = 1048576d;
        void Mark(string note)
        {
            using var proc = Process.GetCurrentProcess();
            marks.Add($"{sw.Elapsed.TotalSeconds,5:F1}s  {note,-19} managed {GC.GetTotalMemory(false) / mb,5:F1}  heap {GC.GetGCMemoryInfo().TotalCommittedBytes / mb,5:F1}  private {proc.PrivateMemorySize64 / mb,6:F1}  working {proc.WorkingSet64 / mb,6:F1}  CPU {proc.TotalProcessorTime.TotalSeconds,5:F2}");
        }
        void Reclaim()
        {
            GC.Collect(2, GCCollectionMode.Aggressive, true, true);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Aggressive, true, true);
            RunFor(190);
        }
        void ScreenTour(Companion b)
        {
            var screen = new Desk(b) { ShowInTaskbar = false, ShowActivated = false, Opacity = 0 };
            b.Panel = screen;
            screen.Go(0);
            screen.Show();
            Pump();
            RunFor(350);
            Mark("panel");
            screen.Go(5);
            RunFor(350);
            Mark("closet");
            screen.Close();
            b.Panel = null;
        }
        using var buddy = new Companion(store, true);
        Mark("start");
        buddy.Begin();
        RunFor(380);
        Mark("wave");
        buddy.Pet.Rest(Act.Idle);
        RunFor(400);
        Mark("stand");
        _ = Export.Portrait(new(Act.Idle, 3.95), 1);
        RunFor(100);
        Mark("blink");
        ScreenTour(buddy);
        RunFor(850);
        Mark("closed");
        Reclaim();
        Mark("after collection");
        for (int i = 0; i < 3; i++)
        {
            foreach (var act in Enum.GetValues<Act>())
                _ = Export.Portrait(new(act, 2.1, .9, .3, i, .2), 1);
            RunFor(100);
            Mark("suit " + i);
        }
        Reclaim();
        Mark("collected all");
        Sprites.KeepCurrent(buddy.P.Suit);
        Reclaim();
        Mark("current only");
        buddy.Dispose();
        buddy.Pet.Close();
        File.WriteAllLines("checks/memory.txt", marks);
        return 0;
    }
    public static int Run(Application app, Store store)
    {
        Logic(store);
        Export.Sheet("checks");
        Interactions();
        Assert(File.Exists("checks/poses.png"), "render every pose in all three costumes");
        var sticker = new Pose(Act.Wave, Suit: 0);
        string gifPath = "checks/hello.gif";
        File.WriteAllBytes(gifPath, MotionSticker.Encode(Enumerable.Range(0, MotionSticker.Count)
            .Select(i => MotionSticker.Capture(sticker, "击个掌吧", i)).ToArray()));
        using (var data = File.OpenRead(gifPath))
        {
            var gif = new GifBitmapDecoder(data, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            Assert(gif.Frames.Count == 35 && gif.Frames.All(x => x.PixelWidth == 384 && x.PixelHeight == 420), "transparent animated sticker, 35 frames");
            var colors = new byte[4];
            var sample = new byte[4];
            bool transparent = true, opaque = true;
            long delta = 0;
            foreach (var fr in gif.Frames)
            {
                var img = new FormatConvertedBitmap(fr, PixelFormats.Bgra32, null, 0);
                img.CopyPixels(new Int32Rect(0, 0, 1, 1), colors, 4, 0);
                img.CopyPixels(new Int32Rect(183, 129, 1, 1), sample, 4, 0);
                transparent &= colors[3] == 0;
                opaque &= sample[3] > 200;
                delta += sample[0];
            }
            Assert(transparent && opaque && delta > 0, "GIF decodes with a clear background and visible character");
        }
        Export.Png(Export.Sticker(new(Act.Hug, 1.4, 0, 0, 0, .43), "今天也辛苦啦"), "checks/sticker.png");
        var png = PetWindow.LoadCustom("checks/sticker.png");
        Assert(png.PixelWidth == 768 && png.PixelHeight == 840, "sticker export and reusable PNG import");
        byte[] pixel = new byte[4];
        png.CopyPixels(new Int32Rect(0, 0, 1, 1), pixel, 4, 0);
        Assert(pixel[3] == 0, "sticker transparency");
        using var b = new Companion(store, true);
        b.Begin();
        Pump();
        var pet = b.Pet;
        var p = b.P;
        var home = Native.Bounds(pet);
        lines.Add($"INFO   native size {home}, DPI {VisualTreeHelper.GetDpi(pet).PixelsPerInchX}");
        Assert(home.Width > 0 && WF.Screen.PrimaryScreen!.WorkingArea.Contains(new DP(home.X + home.Width / 2, home.Bottom - 85)), "native window in working area");
        pet.Chase(-30000, 30000);
        var clamped = Native.Bounds(pet);
        Assert(WF.Screen.AllScreens.Any(s => s.WorkingArea.Contains(new DP(clamped.X + clamped.Width / 2, clamped.Bottom - 60))), "out-of-bounds recovery");
        pet.Home();
        b.ToggleSize();
        Pump();
        Assert(Native.Bounds(pet).Height < home.Height, "mini mode");
        b.ToggleSize();
        Pump();
        Assert(Native.Bounds(pet).Height == home.Height, "return to normal size");
        pet.ThroughMode(true);
        b.HidePet();
        b.ShowPet(true);
        Pump();
        Assert(!pet.Through && pet.IsVisible, "restore from tray and clear click-through");
        b.Menu();
        Pump();
        Assert(b.menu!.IsOpen && b.menu.Items.OfType<MenuItem>().Count() >= 14, "tray and desktop menu");
        b.menu.IsOpen = false;
        Pump();
        pet.SetCustom(png);
        Assert(p.CustomImage && pet.Custom != null, "apply user artwork");
        pet.SetCustom(null);
        pet.Rest(Act.Sit);
        Assert(pet.Frame.A == Act.Sit, "resume layered rig");
        pet.Rest(Act.Idle);
        pet.NextPose(1);
        Assert(pet.Frame.A == Act.Wave, "cycle static poses");
        pet.Rest(Act.Idle);
        Contact.Tap(b, Target.Tuft);
        Assert(pet.Frame.A == Act.Sprout, "tap the ahoge");
        b.Interact(Act.Wave);
        Contact.Tap(b, Target.Palm);
        Assert(pet.Frame.A == Act.Cheer, "wave to high five");
        b.Interact(Act.Hug);
        Contact.Tap(b, Target.Heart);
        Assert(pet.Frame.A == Act.Pat, "heart acknowledged");
        b.Interact(Act.Eat);
        Contact.Tap(b, Target.Bread);
        Assert(pet.Frame.A == Act.Wink, "share bread");
        b.Interact(Act.Tea);
        Contact.Tap(b, Target.Cup);
        Assert(pet.Frame.A == Act.Cheer, "cheers");
        b.Interact(Act.Star);
        Contact.Tap(b, Target.Star);
        Assert(pet.Frame.A == Act.Spin, "make a wish");
        pet.Rest(Act.Idle);
        b.Interact(Act.Pat);
        Assert(p.Pats == 1 && pet.Frame.A == Act.Pat, "pat increments affinity");
        b.Interact(Act.Sleep);
        Assert(pet.Posture == Act.Sleep, "sleep");
        b.Interact(Act.Idle);
        Assert(pet.Posture == Act.Idle, "wake up");
        b.Follow();
        Assert(p.Follow && !p.Static && !p.Roam, "follow mode");
        b.Follow();
        p.Roam = true;
        b.Chat("2秒后提醒我测试");
        Assert(p.Alarms.Count == 1, "chat to alarm from native window");
        p.Alarms[0].Next = DateTime.Now.AddSeconds(-2);
        b.Tick();
        Assert(p.Alarms.Count == 0 && p.History.Any(x => x.Contains("测试")), "native reminder and history");
        b.Snooze();
        Assert(p.Alarms.Single().Next > DateTime.Now.AddMinutes(4), "five-minute snooze");
        p.Alarms.Clear();
        p.History.Clear();
        b.Dispose();
        pet.Close();

        using var host = new Companion(store, true);
        host.Begin();
        Pump();
        var panel = new TestDesk(host) { ShowActivated = false, ShowInTaskbar = false, Opacity = 0 };
        host.Panel = panel;
        panel.Closed += (_, _) => host.Panel = null;
        panel.Show();
        Pump();
        panel.Dock();
        p = host.P;
        void Click(string name)
        {
            Pump();
            var btn = Kids<Button>(panel).FirstOrDefault(x => AutomationProperties.GetName(x) == name || x.Content as string == name) ?? throw new InvalidDataException("missing button " + name);
            btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent, btn));
            Pump();
        }
        for (int i = 0; i < 7; i++)
        {
            panel.Go(i);
            Snapshot(panel, "screen" + i);
            Assert(panel.Page == i && Kids<Button>(panel).Count() > 7, "navigate page " + i);
        }
        panel.Go(0);
        Click("喂面包");
        Assert(p.Meals == 1 && p.Food > 76, "dashboard feed");
        Kids<TextBox>(panel).Single().Text = "待办 画画";
        Click("发送");
        Assert(p.Notes.Single().Label == "画画", "dashboard command entry");
        panel.Go(2);
        Click("开始专注");
        Assert(p.EndUtc.HasValue, "start via button");
        Click("暂停");
        Assert(p.Paused > 0, "pause via button");
        Click("继续");
        Click("结束本轮");
        Assert(!p.HasTimer, "resume and stop via buttons");
        Click("标记完成");
        Assert(p.Done == 1 && p.Notes[0].Done, "check off item");
        Click("恢复待办");
        Click("标记完成");
        Assert(p.Done == 1, "do not award an item twice");
        Click("清理已完成");
        Assert(p.Notes.Count == 0, "clear completed");
        panel.Go(3);
        Click("工作日");
        Click("添加闹钟");
        Assert(p.Alarms.Count == 1 && p.Alarms.First().Repeat == 2, "weekday alarm button");
        Click("删除闹钟");
        Assert(p.Alarms.Count == 0, "remove alarm");
        panel.Go(5);
        Click("奶油粉围巾");
        Click("金梅瑞雪");
        Click("星星发夹");
        Assert(p.FashionMask == 7 && p.Suit == 2 && p.Accessory == 1, "switch wardrobe and accessory");
        Click("表情与壁纸");
        Click("开饭");
        Snapshot(panel, "album");
        Click("成就徽章");
        Snapshot(panel, "badges");
        Click("换装");
        Click("原始服装");
        Click("不佩戴");
        panel.Go(1);
        Click("石头剪刀布");
        Click("剪刀");
        Assert(p.Plays == 1, "rock paper scissors");
        Snapshot(panel, "hands");
        Click("默契翻牌");
        Click("翻开第 1 张");
        Click("翻开第 2 张");
        Snapshot(panel, "match");
        Click("星雨接力");
        Click("开始 30 秒挑战");
        RunFor(1250);
        Click("暂停");
        Assert(Kids<StarField>(panel).Single().Message == "已暂停", "real-time game timer and pause");
        Click("继续游戏");
        RunFor(150);
        panel.SimulateFocusLoss();
        Pump();
        Assert(Kids<StarField>(panel).Single().Message == "已暂停", "star game pauses on focus loss");
        Click("继续游戏");
        RunFor(150);
        Assert(Kids<StarField>(panel).Single().Message == "", "star game resumes after focus loss");
        if (Environment.GetCommandLineArgs().Contains("--full-game"))
        {
            RunFor(35000, () => p.Plays >= 2);
            Assert(p.Plays == 2 && Kids<StarField>(panel).Single().Message.Length > 0, "complete a 30-second game and record score");
            Snapshot(panel, "result");
        }
        panel.Go(6);
        Pump();
        var u = Kids<Slider>(panel).First();
        u.Value = 130;
        Pump();
        Assert(p.Zoom == 130 && Native.Bounds(host.Pet).Height > home.Height, "zoom slider changes native bounds");
        u.Value = 100;
        Pump();
        host.ThrowStar();
        Pump();
        Assert(host.Toy?.IsVisible == true, "throw interactive star");
        RunFor(14700, () => host.Toy == null);
        Assert(host.Toy == null && host.Pet.Frame.A == Act.Star, "desktop star chased and caught");
        host.Dispose();
        host.Pet.Close();
        lines.Add("Completed at " + DateTime.Now.ToString("s"));
        File.WriteAllLines("checks/report.txt", lines);
        return 0;
    }
}
