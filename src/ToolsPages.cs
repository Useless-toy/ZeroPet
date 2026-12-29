using static ZeroPet.UI;
using static ZeroPet.Art;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
namespace ZeroPet;

public partial class Desk
{
    StackPanel? notesList;
    StackPanel? notices;
    string alarmText = "";
    int repeat;
    string? alarmTime;
    TextBlock? waterTime, motionTime;
    void FocusPage()
    {
        var clock = Label("", 51, "FFFFFF", true);
        clock.FontFamily = Latin;
        var info = Label("", 13, "CED9FF");
        var tag = Label("", 15, "FFFFFF", true);
        var track = Bar(0, "64D4DD");
        track.Background = Ink("46FFFFFF");
        var buttons = Row();
        var lengths = Row();
        var timerText = Stack(tag, clock.Gap(1), track.Gap(12), info.Gap(11));
        var right = Stack(Photo(new(Act.Focus, 1, 0, 0, p.Suit, .5, 0, false, p.Accessory), 135).Centered());
        var inner = Stack(Col((-1, timerText.Gap(10, 26, 8, 2)), (147, right)), buttons.Gap(13));
        var card = Box(inner, "!323E99/546CEC/6578EF", 20, 16, "00000000");
        Add(card);
        bool? running = null;
        bool? paused = null;
        var work = Edit(p.WorkLength.ToString(), "专注分钟数，1 至 180", 3);
        work.Width = 53;
        var rest = Edit(p.BreakLength.ToString(), "休息分钟数，1 至 60", 2);
        rest.Width = 49;
        bool Lengths()
        {
            if (!int.TryParse(work.Text, out int w) || w < 1 || w > 180 || !int.TryParse(rest.Text, out int b) || b < 1 || b > 60)
            {
                Toast("专注可填 1–180 分钟，休息可填 1–60 分钟");
                return false;
            }
            p.WorkLength = w;
            p.BreakLength = b;
            buddy.Saved();
            return true;
        }
        void Start(bool isRest)
        {
            if (!Lengths())
                return;
            p.Start(isRest ? p.BreakLength : p.WorkLength, isRest, DateTime.UtcNow);
            pet.Rest(Act.Idle);
            pet.RefreshTag();
            buddy.React(isRest ? Act.Tea : Act.Focus, isRest ? "放松一下吧，我来计时。" : "我会安静地陪你专注。", 3);
        }
        void Reset()
        {
            p.Cancel();
            pet.Rest(Act.Idle);
            pet.RefreshTag();
            buddy.Saved(true);
        }
        void Pause()
        {
            p.TogglePause(DateTime.UtcNow);
            pet.RefreshTag();
            buddy.Saved(true);
        }
        Bind(() =>
        {
            titleTag.Text = $"今天完成 {p.TodayRounds} 轮   ·   {p.TodayFocus} 分钟";
            tag.Text = p.HasTimer ? (p.Break ? "放松一下" : "专注进行中") + (p.Paused > 0 ? "   ·   已暂停" : "") : "准备好了吗？";
            int sec = p.HasTimer ? p.Left(DateTime.UtcNow) : p.WorkLength * 60;
            clock.Text = Buddy.Clock(sec);
            UpdateBar(track, p.HasTimer ? 100d - 100d * sec / Max(1, 60 * p.SessionMinutes) : 0);
            info.Text = p.HasTimer ? (p.EndUtc?.ToLocalTime().ToString("预计 HH:mm 结束") ?? "计时已暂停") : "开启后，零会坐下来陪你读书";
            if (running == p.HasTimer && paused == (p.Paused > 0))
                return;
            running = p.HasTimer;
            paused = p.Paused > 0;
            buttons.Children.Clear();
            void Button(string label, Action action, bool white = false) => buttons.Children.Add(Btn(label, action, white ? "FFFFFF" : "32FFFFFF", white ? Accent : "FFFFFF", 35).Gap(0, 10));
            if (!p.HasTimer)
            {
                Button("开始专注", () => Start(false), true);
                Button("休息一下", () => Start(true));
            }
            else
            {
                Button(p.Paused > 0 ? "继续" : "暂停", Pause, true);
                Button("结束本轮", Reset);
            }
            Button("回到桌面", Close);
        });
        var setting = Col((0, Label("专注").Gap(0, 8)), (0, work), (0, Label("分钟", 12, Muted).Gap(0, 17, 0, 6)), (0, Label("休息").Gap(0, 7)), (0, rest), (0, Label("分钟", 12, Muted).Gap(0, 10, 0, 6)),
            (0, Btn("保存", () => { if (Lengths()) { buddy.Saved(true); Toast("时长已保存，下轮生效"); } })), (-1, new Border()), (0, Label("自动休息", 13, Muted).Gap(0, 10)), (0, Toggle("完成一轮后自动休息", p.AutoBreak, on => { p.AutoBreak = on; buddy.Saved(); })));
        Add(Box(setting, "FFFFFF", 13), 12);
        var todo = Edit("", "添加本地待办", 64);
        notesList = Stack();
        void Create()
        {
            var val = todo.Text.Trim();
            if (val == "")
            {
                Toast("先写一件要做的事吧");
                return;
            }
            p.Notes.Add(new()
            {
                Label = val
            });
            todo.Clear();
            ReloadNotes();
            buddy.Saved();
        }
        todo.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Create(); e.Handled = true; } };
        var add = Primary("添加", Create, 38);
        add.Width = 71;
        var notehead = Col((-1, Label("今日待办", 16, Text, true)), (0, Btn("清理已完成", () => { p.Notes.RemoveAll(n => n.Done); ReloadNotes(); buddy.Saved(); }, "00000000", Accent, 30)));
        Add(Box(Stack(notehead, Col((-1, Placeholder(todo, "把大任务拆成一步，按回车添加").Gap(0, 9)), (0, add)).Gap(9), notesList.Gap(9))), 12);
        ReloadNotes();
    }
    void ReloadNotes()
    {
        if (notesList == null)
            return;
        notesList.Children.Clear();
        foreach (var n in p.Notes.OrderBy(n => n.Done))
        {
            var text = Label(n.Label, 13, n.Done ? Muted : Text);
            if (n.Done)
                text.TextDecorations = TextDecorations.Strikethrough;
            text.ToolTip = n.Label;
            void Done()
            {
                n.Done = !n.Done;
                if (n.Done && !n.Counted)
                {
                    n.Counted = true;
                    p.Done++;
                    p.Change(2, 0, 1, 2);
                    buddy.React(Act.Cheer, "又完成一件事！给你一颗星。", 2);
                }
                ReloadNotes();
                buddy.Saved();
            }
            notesList.Children.Add(Col((0, IconButton(n.Done ? "\uE73E" : "\uE739", n.Done ? "恢复待办" : "标记完成", Done, Accent)), (-1, text), (0, IconButton("\uE74D", "移除待办", () => { p.Notes.Remove(n); ReloadNotes(); buddy.Saved(); }))));
        }
        if (p.Notes.Count == 0)
            notesList.Children.Add(Label("清单是空的。也可以在首页说「待办 买牛奶」。", 12, Muted).Gap(5));
    }
    void Alerts()
    {
        titleTag.Text = "在桌宠运行时提醒";
        var time = Edit(alarmTime ?? DateTime.Now.AddMinutes(10).ToString("HH:mm"), "24 小时制，例如 08:30", 5);
        time.Width = 78;
        time.TextChanged += (_, _) => alarmTime = time.Text;
        var note = Edit(alarmText, "闹钟内容", 48);
        note.TextChanged += (_, _) => alarmText = note.Text;
        void Create()
        {
            string v = time.Text.Replace('：', ':').Trim();
            if (!TimeSpan.TryParseExact(v, new[] { @"h\:mm", @"hh\:mm" }, CultureInfo.InvariantCulture, out var span) || span.TotalHours >= 24)
            {
                Toast("时间请填 00:00 至 23:59");
                return;
            }
            DateTime at = DateTime.Today + span;
            if (at <= DateTime.Now)
                at = at.AddDays(1);
            p.AddAlarm(note.Text, at, repeat);
            note.Clear();
            Toast("已设好 · " + p.Alarms.Last().When(DateTime.Now));
            buddy.Saved();
            ReloadNotices();
        }
        note.KeyDown += (_, e) => { if (e.Key == Key.Return) { Create(); e.Handled = true; } };
        var picker = Row();
        void Choose()
        {
            picker.Children.Clear();
            foreach (var (s, n) in new[] { ("一次", 0), ("每天", 1), ("工作日", 2) })
            {
                var b = Choice(s, repeat == n, () => { repeat = n; Choose(); }, 31).Gap(0, 7);
                b.Width = 66;
                picker.Children.Add(b);
            }
        }
        Choose();
        var buttons = Col((-1, picker), (0, Label("工作日按周一至周五计算", 12, Muted)));
        Add(Box(Stack(Section("新建闹钟", "24 小时制"), Col((0, time.Gap(0, 9)), (-1, Placeholder(note, "到点要提醒你什么？").Gap(0, 9)), (0, Primary("添加闹钟", Create, 38))).Gap(14), buttons.Gap(11))));
        var intervals = new[] { 0, 15, 30, 45, 60, 90, 120 };
        Grid Interval(string name, string hint, int current, Action<int> cb)
        {
            var set = Row();
            foreach (var n in intervals)
            {
                var b = Choice(n == 0 ? "关" : n.ToString(), current == n, () => { cb(n); buddy.Saved(); Go(3); }, 30).Gap(0, 0, 0, 5);
                b.Width = 42;
                set.Children.Add(b);
            }
            var next = Label(hint, 11, Muted).Gap(3);
            if (name == "喝水")
                waterTime = next;
            else
                motionTime = next;
            return Col((-1, Stack(Label(name, 14, Text, true), next)), (0, set));
        }
        Add(Box(Stack(Section("间隔提醒", "单位 · 分钟"),
            Interval("喝水", "下一次 " + (p.Water == 0 ? "未设置" : p.DrinkDue.ToString("HH:mm")), p.Water, n => { p.Water = n; p.DrinkDue = DateTime.Now.AddMinutes(n); }).Gap(14), Divider(),
            Interval("起身活动", "下一次 " + (p.Stretch == 0 ? "未设置" : p.MoveDue.ToString("HH:mm")), p.Stretch, n => { p.Stretch = n; p.MoveDue = DateTime.Now.AddMinutes(n); }))), 12);
        notices = Stack();
        Add(notices, 12);
        ReloadNotices();
    }
    public void ReloadNotices()
    {
        if (Page != 3 || notices == null)
            return;
        notices.Children.Clear();
        if (waterTime != null)
            waterTime.Text = p.Water == 0 ? "未设置" : "下一次 " + p.DrinkDue.ToString("HH:mm");
        if (motionTime != null)
            motionTime.Text = p.Stretch == 0 ? "未设置" : "下一次 " + p.MoveDue.ToString("HH:mm");
        var list = Stack(Section("已设闹钟", p.Alarms.Count + " 个"));
        foreach (var n in p.Alarms.OrderBy(a => a.Next))
        {
            var l = Label(n.Label, 13, Text);
            l.ToolTip = n.Label;
            list.Children.Add(Col((170, Label(n.When(DateTime.Now), 13, Accent, true)), (-1, l), (0, IconButton("\uE74D", "删除闹钟", () => { p.Alarms.Remove(n); ReloadNotices(); buddy.Saved(); }))).Gap(6));
        }
        if (p.Alarms.Count == 0)
            list.Children.Add(Label("暂无闹钟。首页也可以输入「5分钟后提醒我开会」。", 12, Muted).Gap(12));
        notices.Children.Add(Box(list));
        if (p.History.Count > 0)
        {
            var history = Stack(Section("最近提醒", "保留最近 12 条"));
            foreach (var entry in p.History)
                history.Children.Add(Label(entry, 13, Muted).Gap(10).Hint(entry));
            notices.Children.Add(Box(history).Gap(12));
        }
    }
    void Computer()
    {
        buddy.Metrics.Read();
        var m = buddy.Metrics;
        titleTag.Text = "每两秒更新";
        var big = Label("", 34, "FFFFFF", true);
        big.FontFamily = Latin;
        Bind(() => big.Text = DateTime.Now.ToString("HH:mm:ss"));
        var toggle = Toggle("桌面状态条", p.DesktopStats, v => { p.DesktopStats = v; pet.RefreshTag(); buddy.Saved(); });
        Add(Box(Col((-1, Stack(Label(Environment.OSVersion.Version.Build >= 22000 ? "Windows 11" : "Windows", 13, "CCD9FF"), big)),
            (0, Row(Label("在零的头顶显示状态", 13, "FFFFFF").Gap(0, 12), toggle))), "!303B80/586FE5", 20, 16, "00000000"));
        FrameworkElement Info(string name, string code, string color, Func<string> main, Func<string> sub, Func<int>? fraction = null)
        {
            var value = Label("", 22, Text, true);
            value.FontFamily = Latin;
            var note = Label("", 12, Muted);
            var bar = Bar(0, color);
            Bind(() => { value.Text = main(); note.Text = sub(); if (fraction != null) UpdateBar(bar, fraction()); });
            var inner = Stack(Row(Glyph(code, 17, color).Gap(0, 9), Label(name, 14, Text, true)), value.Gap(10), note.Gap(6));
            if (fraction != null)
                inner.Children.Add(bar.Gap(12));
            return Box(inner, "FFFFFF", 17);
        }
        Add(Tiles(2, 12,
            Info("处理器", "\uE950", Accent, () => m.Cpu + "%", () => Environment.ProcessorCount + " 个逻辑处理器", () => m.Cpu),
            Info("物理内存", "\uEEA0", "7F68DC", () => m.Memory + "%", () => m.RamText, () => m.Memory),
            Info("系统盘", "\uEDA2", "428ACC", () => m.Disk + "%", () => m.DiskText, () => m.Disk),
            Info("电源", "\uE945", "2DA69B", () => m.Power < 0 ? "无电池" : m.Power + "%", () => m.PowerText, () => Max(0, m.Power))), 14);
        var net = Label("", 14, Accent, true);
        Bind(() => net.Text = m.NetText);
        Add(Box(Col((0, Glyph("\uE968", 17).Gap(0, 10)), (-1, Label("实时网速", 14, Text, true)), (0, net))), 14);
        Add(Label("状态读取在本机完成。专注计时开启时，桌面优先显示倒计时。", 12, Muted), 12);
    }
}
