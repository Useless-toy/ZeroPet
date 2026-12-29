using System.Text.Json;
using System.Text.RegularExpressions;

namespace ZeroPet;
public sealed class Note
{
    public string Label { get; set; } = "";
    public bool Done
    {
        get; set;
    }
    public bool Counted
    {
        get; set;
    }
}
public sealed class Alarm
{
    public string Label { get; set; } = "时间到啦";
    public DateTime Next
    {
        get; set;
    }
    public int Repeat
    {
        get; set;
    }
    public void Advance(DateTime after)
    {
        Next = after.Date + Next.TimeOfDay;
        if (Next <= after)
            Next = Next.AddDays(1);
        if (Repeat == 2)
            while (Next.DayOfWeek is DayOfWeek.Sunday or DayOfWeek.Saturday)
                Next = Next.AddDays(1);
    }
    public string When(DateTime now) => Repeat switch { 1 => "每天 ", 2 => "周一至周五 ", _ => Next.Date == now.Date ? "今天 " : Next.Date == now.Date.AddDays(1) ? "明天 " : Next.ToString("M 月 d 日 ") } + Next.ToString("HH:mm");
}
public sealed class Profile
{
    public string Nick { get; set; } = "搭档";
    public bool CustomImage
    {
        get; set;
    }
    public int Suit
    {
        get; set;
    }
    public int Accessory
    {
        get; set;
    }
    public int Zoom { get; set; } = 100;
    public int Opacity { get; set; } = 100;
    public bool OnTop { get; set; } = true;
    public bool Roam { get; set; } = true;
    public bool Follow
    {
        get; set;
    }
    public bool Static
    {
        get; set;
    }
    public bool Mini
    {
        get; set;
    }
    public bool AutoHide { get; set; } = true;
    public bool Voice
    {
        get; set;
    }
    public bool Chime { get; set; } = true;
    public bool Quiet
    {
        get; set;
    }
    public bool Eco
    {
        get; set;
    }
    public bool Hourly
    {
        get; set;
    }
    public bool DesktopStats
    {
        get; set;
    }
    public bool Snap { get; set; } = true;
    public bool Gaze { get; set; } = true;
    public int ChatFrequency { get; set; } = 1;
    public int? X
    {
        get; set;
    }
    public int? Y
    {
        get; set;
    }
    public int Hearts { get; set; } = 0;
    public int Mood { get; set; } = 88;
    public int Food { get; set; } = 76;
    public int Energy { get; set; } = 90;
    public int Pats
    {
        get; set;
    }
    public int Meals
    {
        get; set;
    }
    public int Plays
    {
        get; set;
    }
    public int StarsBest
    {
        get; set;
    }
    public int MatchBest
    {
        get; set;
    }
    public int Wins
    {
        get; set;
    }
    public int FocusMinutes
    {
        get; set;
    }
    public int TodayFocus
    {
        get; set;
    }
    public int TodayRounds
    {
        get; set;
    }
    public int Days
    {
        get; set;
    }
    public int Done
    {
        get; set;
    }
    public long Seconds
    {
        get; set;
    }
    public int FashionMask { get; set; } = 1;
    public DateTime LastDay
    {
        get; set;
    }
    public DateTime LuckDay
    {
        get; set;
    }
    public DateTime LastDecay { get; set; } = DateTime.UtcNow;
    public List<Note> Notes { get; set; } = new();
    public List<Alarm> Alarms { get; set; } = new();
    public List<string> History { get; set; } = new();
    public int Water
    {
        get; set;
    }
    public int Stretch
    {
        get; set;
    }
    public DateTime DrinkDue
    {
        get; set;
    }
    public DateTime MoveDue
    {
        get; set;
    }
    public bool Break
    {
        get; set;
    }
    public int WorkLength { get; set; } = 25;
    public int BreakLength { get; set; } = 5;
    public bool AutoBreak { get; set; } = true;
    public int SessionMinutes
    {
        get; set;
    }
    public DateTime? EndUtc
    {
        get; set;
    }
    public int Paused
    {
        get; set;
    }
    [System.Text.Json.Serialization.JsonIgnore] public bool HasTimer => EndUtc.HasValue || Paused > 0;
    [System.Text.Json.Serialization.JsonIgnore] public int Level => 1 + Hearts / 60;
    [System.Text.Json.Serialization.JsonIgnore] public string Title => Level switch { 1 => "初见", 2 => "熟人", 3 => "好朋友", 4 or 5 => "默契拍档", 6 or 7 => "心有灵犀", _ => "星海知己" };
    public int Left(DateTime utc) => EndUtc.HasValue ? (int)Clamp(Ceiling((EndUtc.Value - utc).TotalSeconds), 0, 86400) : Paused;
    public void Start(int n, bool rest, DateTime utc)
    {
        SessionMinutes = Clamp(n, 1, 180);
        Break = rest;
        Paused = 0;
        EndUtc = utc.AddMinutes(SessionMinutes);
    }
    public void Cancel()
    {
        Paused = 0;
        EndUtc = null;
        Break = false;
    }
    public void TogglePause(DateTime utc)
    {
        if (Paused > 0)
        {
            EndUtc = utc.AddSeconds(Paused);
            Paused = 0;
        }
        else if (EndUtc.HasValue && Left(utc) > 0)
        {
            Paused = Left(utc);
            EndUtc = null;
        }
    }
    public void Remember(string message)
    {
        History.Insert(0, DateTime.Now.ToString("MM/dd HH:mm") + "   " + message);
        if (History.Count > 12)
            History.RemoveRange(12, History.Count - 12);
    }
    public void AddAlarm(string label, DateTime when, int repeat)
    {
        Alarm timer = new()
        {
            Label = string.IsNullOrWhiteSpace(label) ? "到时间了" : label.Trim(),
            Next = when,
            Repeat = repeat
        };
        if (repeat == 2 && when.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            timer.Advance(when.Date);
        Alarms.Add(timer);
    }
    public void Day(DateTime local)
    {
        if (LastDay.Date == local.Date)
            return;
        LastDay = local.Date;
        Days++;
        TodayRounds = 0;
        TodayFocus = 0;
        if (Days > 1)
            Change(5, 0, 15, 5);
    }
    public List<string> Check(DateTime local, DateTime utc)
    {
        List<string> pending = new();
        Day(local);
        if (EndUtc.HasValue && utc >= EndUtc.Value)
        {
            bool rest = Break;
            int n = SessionMinutes;
            var delay = utc - EndUtc.Value;
            Cancel();
            if (rest)
            {
                Change(2, 0, 7, 1);
                pending.Add("休息结束，准备好下一轮了吗？");
            }
            else
            {
                FocusMinutes += n;
                TodayFocus += n;
                TodayRounds++;
                Change(6, -1, -2, Max(2, n / 3));
                pending.Add(n + " 分钟专注完成！站起来伸个懒腰吧。");
                if (AutoBreak && delay.TotalMinutes < 2)
                    Start(BreakLength, true, utc);
            }
        }
        foreach (var r in Alarms.Where(r => r.Next <= local).ToArray())
        {
            pending.Add((local - r.Next > TimeSpan.FromMinutes(2) ? r.Next.ToString("M/d HH:mm") + " 错过的提醒 · " : "") + r.Label);
            if (r.Repeat == 0)
                Alarms.Remove(r);
            else
                r.Advance(local);
        }
        if (Water > 0 && DrinkDue <= local)
        {
            pending.Add("喝口水吧，我也泡了杯茶！");
            DrinkDue = local.AddMinutes(Water);
        }
        if (Stretch > 0 && MoveDue <= local)
        {
            pending.Add("活动一下肩膀，看看远处的风景吧。");
            MoveDue = local.AddMinutes(Stretch);
        }
        foreach (string msg in pending)
            Remember(msg);
        return pending;
    }
    public void Decay(DateTime utc, bool sleep)
    {
        var n = Clamp((int)((utc - LastDecay).TotalMinutes / 10), 0, 12);
        if (n == 0 && LastDecay <= utc)
            return;
        LastDecay = utc;
        Change(-n, -2 * n, sleep ? n * 8 : -n, 0);
    }
    public void Change(int mood = 0, int food = 0, int energy = 0, int affection = 1)
    {
        Mood = Clamp(Mood + mood, 10, 100);
        Food = Clamp(Food + food, 10, 100);
        Energy = Clamp(Energy + energy, 10, 100);
        Hearts += affection;
    }
    public string Fortune(DateTime today)
    {
        if (LuckDay.Date != today.Date)
        {
            Change(5, 0, 0, 3);
            LuckDay = today.Date;
        }
        var lines = new[] { "小吉 · 今天适合试试没走过的路。", "大吉 · 你等的好消息，或许就在下个转角。", "中吉 · 换一首歌，灵感也会跟着来。", "上吉 · 先完成最小的一步，后面会轻松很多。", "星运 · 今天的幸运色是海盐蓝。", "小吉 · 在窗边晒两分钟太阳吧。", "中吉 · 记得夸一夸今天的自己。", "大吉 · 旧计划会长出新点子。", "上吉 · 把喜欢的东西分享给一位朋友。", "星运 · 抬头看看，今晚值得等一颗星。" };
        return lines[new Random(today.Year * 400 + today.DayOfYear).Next(lines.Length)];
    }
    public (string Name, string Rule, bool Got)[] Badges() => new[]{
        ("初次见面","首次启动",Days>=1),("摸头专家","摸头 10 次",Pats>=10),("面包搭档","投喂 5 次",Meals>=5),
        ("衣橱满满","试穿 3 套",FashionMask==7),("街机新星","完成 3 局",Plays>=3),("接星达人","接星 100 分",StarsBest>=100),
        ("过目不忘","翻牌 ≤ 10 步",MatchBest is >0 and <=10),("专注时刻","累计 25 分钟",FocusMinutes>=25),
        ("说到做到","完成 5 条待办",Done>=5),("常驻搭档","陪伴 7 天",Days>=7),("心意相通","亲密等级 5",Level>=5),("幸运一签","抽一次签",LuckDay!=default)
    };
    public void Normalize()
    {
        Zoom = Clamp(Zoom, 40, 200);
        Opacity = Clamp(Opacity, 30, 100);
        Suit = Clamp(Suit, 0, 2);
        Accessory = Clamp(Accessory, 0, 3);
        ChatFrequency = Clamp(ChatFrequency, 0, 2);
        WorkLength = Clamp(WorkLength, 1, 180);
        BreakLength = Clamp(BreakLength, 1, 60);
        if (string.IsNullOrWhiteSpace(Nick))
            Nick = "搭档";
        if (Nick.Length > 12)
            Nick = Nick[..12];
        Alarms ??= new();
        Notes ??= new();
        History ??= new();
        Alarms.RemoveAll(a => a == null || a.Label == null || a.Next == default);
        Notes.RemoveAll(n => n == null || string.IsNullOrWhiteSpace(n.Label));
        Change(0, 0, 0, 0);
    }
}

public sealed class Store
{
    public static string DefaultFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZeroPet");
    public readonly string Folder;
    public string FileName => Path.Combine(Folder, "profile.json");
    public Store(string? folder = null)
    {
        Folder = folder ?? DefaultFolder;
        Directory.CreateDirectory(Folder);
    }
    public Profile Load()
    {
        foreach (var path in new[] { FileName, FileName + ".bak" })
            if (File.Exists(path))
            {
                try
                {
                    var p = JsonSerializer.Deserialize<Profile>(File.ReadAllText(path)) ?? throw new InvalidDataException("空存档");
                    p.Normalize();
                    return p;
                }
                catch (Exception ex)
                {
                    Log(ex);
                    if (path == FileName)
                        try
                        {
                            File.Move(path, path + ".invalid-" + DateTime.Now.Ticks);
                        }
                        catch (IOException) { }
                }
            }
        return new();
    }
    public bool Save(Profile profile)
    {
        try
        {
            var temp = FileName + ".new";
            File.WriteAllText(temp, JsonSerializer.Serialize(profile, new JsonSerializerOptions { WriteIndented = true }));
            if (File.Exists(FileName))
                File.Replace(temp, FileName, FileName + ".bak", true);
            else
                File.Move(temp, FileName);
            return true;
        }
        catch (Exception ex) { Log(ex); return false; }
    }
    public void Log(Exception e)
    {
        try
        {
            File.AppendAllText(Path.Combine(Folder, "errors.log"), DateTime.Now.ToString("s") + " " + e + Environment.NewLine);
        }
        catch { }
    }
}

public static class Buddy
{
    public static string Pick(params string[] lines) => lines[Random.Shared.Next(lines.Length)];
    public static string Greeting(int h) => h switch { < 5 => "夜深了", < 11 => "早上好", < 14 => "中午好", < 18 => "下午好", _ => "晚上好" };
    public static string Clock(int seconds) => seconds >= 3600 ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}" : $"{seconds / 60:00}:{seconds % 60:00}";
    public static (Act, string) Respond(Profile p, string input, DateTime now, string status)
    {
        var s = input.Trim();
        var match = Regex.Match(s, @"^(\d{1,3})\s*(分钟|分|秒|小时)后(?:提醒我|叫我|提醒)?[，, ]*(.*)$");
        if (match.Success)
        {
            int num = int.Parse(match.Groups[1].Value);
            if (num == 0)
                return (Act.Think, "至少给我一秒钟吧。");
            var at = now.AddSeconds(num * (match.Groups[2].Value switch
            {
                "秒" => 1,
                "小时" => 3600,
                _ => 60
            }));
            p.AddAlarm(match.Groups[3].Value, at, 0);
            return (Act.Wave, $"记好啦，{at:M/d HH:mm:ss} 叫你。");
        }
        match = Regex.Match(s, @"^(?:开始)?专注\s*(\d{0,3})\s*(?:分钟|分)?$");
        if (match.Success)
        {
            if (p.HasTimer)
                return (Act.Read, "已经有一轮计时了，可以在专注页暂停或结束。");
            int n = int.TryParse(match.Groups[1].Value, out var k) ? k : p.WorkLength;
            if (n < 1 || n > 180)
                return (Act.Think, "一次可以专注 1 到 180 分钟。");
            p.Start(n, false, now.ToUniversalTime());
            return (Act.Focus, $"一起专注 {n} 分钟。我来记时间！");
        }
        if (Regex.IsMatch(s, @"^待办[：: ]*.+"))
        {
            var task = Regex.Replace(s, @"^待办[：: ]*", "").Trim();
            if (task.Length > 0)
            {
                p.Notes.Add(new()
                {
                    Label = task
                });
                return (Act.Read, "写进清单了，做完记得来打勾！");
            }
        }
        if (s.Contains("还是"))
        {
            var options = s.TrimEnd('？', '?', '。').Split("还是", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (options.Length > 1)
                return (Act.Think, "我投「" + Pick(options) + "」一票！");
        }
        if (s.Contains("几点") || s.Contains("时间"))
            return (Act.Wave, $"现在是 {now:HH:mm}。");
        if (s.Contains("几号") || s.Contains("星期"))
            return (Act.Think, now.ToString("今天是 M 月 d 日，dddd。", CultureInfo.GetCultureInfo("zh-CN")));
        if (Regex.IsMatch(s, "状态|内存|电量|cpu", RegexOptions.IgnoreCase))
            return (Act.Think, status);
        if (Regex.IsMatch(s, "骰子|掷骰|摇骰"))
            return (Act.Star, "叮！摇到了 " + Random.Shared.Next(1, 7) + " 点。");
        if (Regex.IsMatch(s, "抽签|运势|幸运"))
            return (Act.Star, p.Fortune(now));
        if (Regex.IsMatch(s, "困了|睡觉|晚安"))
            return (Act.Sleep, "晚安，" + p.Nick + "。一起做个好梦吧。");
        if (Regex.IsMatch(s, "早安|早上好|你好|在吗|hi|hello", RegexOptions.IgnoreCase))
            return (Act.Wave, Greeting(now.Hour) + "呀，" + p.Nick + "！我一直都在。");
        if (Regex.IsMatch(s, "击掌|挥手|挥挥手|招手"))
            return (Act.Wave, "把光标伸过来，点我的掌心吧！");
        if (Regex.IsMatch(s, "呆毛|天线"))
            return (Act.Sprout, "收到信号啦！");
        if (Regex.IsMatch(s, "转圈|转个圈|转一圈"))
            return (Act.Spin, "转个圈给你看！");
        if (Regex.IsMatch(s, "起跳|跳一下|跳起来"))
            return (Act.Jump, "一、二，起跳！");
        if (Regex.IsMatch(s, "看书|读书|阅读"))
            return (Act.Read, "看，我发现了一本新书。");
        if (Regex.IsMatch(s, "玩游戏|打游戏|电玩"))
            return (Act.Game, "点我的掌机，一起去游戏室吧。");
        if (Regex.IsMatch(s, "摸摸|摸头"))
            return (Act.Pat, "唔，呆毛都被摸弯啦。");
        if (Regex.IsMatch(s, "跳舞|跳一支"))
            return (Act.Dance, "一、二、三，跟上我的节拍！");
        if (Regex.IsMatch(s, "难过|辛苦|好累|烦|伤心|不开心|压力|难受|抱抱"))
            return (Act.Hug, Pick("辛苦了，先在我这里歇一歇吧。", "给你一个大大的拥抱。", "今天已经做得很好啦。给自己留点时间吧。"));
        if (Regex.IsMatch(s, "喜欢|爱你|可爱|谢谢|想你"))
            return (Act.Wink, Pick("嘿嘿，这句话我可以听上一整天。", "收到！悄悄给你留了一颗星。"));
        if (Regex.IsMatch(s, "喝水|奶茶|咖啡"))
            return (Act.Tea, "碰个杯，再继续忙吧。");
        if (Regex.IsMatch(s, "饿|吃饭|面包"))
            return (Act.Eat, "新鲜出炉的面包！分你一半。");
        if (Regex.IsMatch(s, "你是谁|你的名字"))
            return (Act.Wave, "我是零，今天的桌面值班鉴定师。");
        if (Regex.IsMatch(s, "帮助|指令|会什么"))
            return (Act.Think, "试试「10分钟后提醒我喝水」「专注25」「待办 买牛奶」「掷骰子」。");
        return (Act.Think, Pick("我只会一些本地口令。发「帮助」看看吧。", "这句我还没学会。要不要试试「抽签」？", "让我想想……你也可以问我「米饭还是面条」。"));
    }
}
