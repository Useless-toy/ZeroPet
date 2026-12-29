using static ZeroPet.UI;
using static ZeroPet.Art;
using System.Diagnostics;
using System.Windows.Automation;
using System.Windows.Controls.Primitives;

namespace ZeroPet;
public partial class Desk
{
    int game;
    void Games()
    {
        titleTag.Text = $"已完成 {p.Plays} 局";
        void Switch(int i)
        {
            game = i;
            Go(1);
        }
        Add(Row(Choice("星雨接力", game == 0, () => Switch(0)).Gap(0, 8), Choice("默契翻牌", game == 1, () => Switch(1)).Gap(0, 8), Choice("石头剪刀布", game == 2, () => Switch(2))));
        if (game == 0)
            Stars();
        else if (game == 1)
            Pairs();
        else
            Hands();
    }
    void Reward(string line, bool won = true)
    {
        p.Plays++;
        p.Change(won ? 7 : 3, -2, -2, won ? 5 : 2);
        titleTag.Text = $"已完成 {p.Plays} 局";
        buddy.React(won ? Act.Cheer : Act.Wink, line, 2.7);
    }
    void Stars()
    {
        var field = new StarField(p.Suit, p.Accessory) { Height = 319, FocusVisualStyle = null, Focusable = true };
        var stats = Label("移动鼠标，让零接住星星", 15, Text, true);
        var best = Label("最高 " + p.StarsBest + " 分", 13, Accent, true);
        var tips = Label("金星 +10    蓝星 +20    紫色刺球 −15", 13, Muted);
        var button = Primary("开始 30 秒挑战", () => { }, 40);
        button.Width = 146;
        bool active = false;
        bool paused = false;
        var loop = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(20) };
        var watch = new Stopwatch();
        double last = 0;
        void Pause()
        {
            if (!active || paused)
                return;
            paused = true;
            loop.Stop();
            watch.Stop();
            button.Content = "继续游戏";
            field.Message = "已暂停";
            field.InvalidateVisual();
        }
        void Start()
        {
            if (active && !paused)
            {
                Pause();
                return;
            }
            if (!paused)
            {
                field.Reset();
                watch.Reset();
                last = 0;
                buddy.React(Act.Game, "星星要落下来啦！接住它们。", 30, false);
            }
            active = true;
            paused = false;
            field.Message = "";
            button.Content = "暂停";
            watch.Start();
            loop.Start();
            // Hidden QA windows must not take keyboard focus from the desktop.
            if (!buddy.Testing)
                field.Focus();
        }
        void DeactivateGame(object? s, EventArgs e) => Pause();
        Deactivated += DeactivateGame;
        button.Click += (_, _) => Start();
        loop.Tick += (_, _) =>
        {
            double now = watch.Elapsed.TotalSeconds;
            double dt = Min(.1, now - last);
            last = now;
            field.Step(dt, now);
            stats.Text = $"得分  {field.Score}      ·      还剩 {Max(0, 30 - (int)now)} 秒";
            if (now < 30)
                return;
            loop.Stop();
            watch.Stop();
            active = false;
            string line = field.Score > p.StarsBest ? "新纪录！" : "挑战完成！";
            p.StarsBest = Max(p.StarsBest, field.Score);
            best.Text = "最高 " + p.StarsBest + " 分";
            button.Content = "再玩一次";
            field.Message = $"{line}  {field.Score} 分";
            field.InvalidateVisual();
            Reward($"接到 {field.Score} 分的星光，{line}");
        };
        cleanup = () => { loop.Stop(); watch.Stop(); Deactivated -= DeactivateGame; if (active && pet.Frame.A == Act.Game) pet.Rest(Act.Idle); };
        Add(Box(Stack(Col((-1, stats), (0, best)).Gap(0, 0, 13), field, Col((-1, tips), (0, button)).Gap(13))), 14);
    }
    void Pairs()
    {
        var values = Enumerable.Range(0, 6).Concat(Enumerable.Range(0, 6)).ToArray();
        Random.Shared.Shuffle(values);
        var matched = new bool[12];
        var buttons = new Button[12];
        Act[] actions = { Act.Star, Act.Eat, Act.Sleep, Act.Hug, Act.Tea, Act.Read };
        int first = -1, steps = 0, hits = 0, second = -1;
        var progress = Label("找到六对相同的零", 15, Text, true);
        var record = Label(p.MatchBest == 0 ? "还没有纪录" : "最佳 " + p.MatchBest + " 步", 13, Accent, true);
        var delay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(720) };
        void Cover(int i)
        {
            buttons[i].Content = Glyph("\uE734", 26, "7E8FDD");
            buttons[i].Background = Ink("E7EEFF/DDE6FF");
        }
        delay.Tick += (_, _) => { delay.Stop(); Cover(first); Cover(second); first = second = -1; };
        cleanup = () => delay.Stop();
        void PickCard(int i)
        {
            if (delay.IsEnabled || first == i || matched[i])
                return;
            buttons[i].Background = Ink("F6F7FF");
            buttons[i].Content = Photo(new(actions[values[i]], 1.42, 0, 0, values[i] % 3, .45), 76);
            if (first == -1)
            {
                first = i;
                return;
            }
            steps++;
            if (values[first] == values[i])
            {
                hits++;
                matched[i] = matched[first] = true;
                buttons[first].Background = buttons[i].Background = Ink("D7F6F1");
                first = -1;
                pet.Do(Act.Wink, 1);
                if (hits == 6)
                {
                    p.MatchBest = p.MatchBest == 0 ? steps : Min(p.MatchBest, steps);
                    record.Text = "最佳 " + p.MatchBest + " 步";
                    Reward($"只用了 {steps} 步！默契度满分。");
                }
            }
            else
            {
                second = i;
                delay.Start();
            }
            progress.Text = (hits == 6 ? "全部配对成功！" : $"配对 {hits} / 6") + "    ·    " + steps + " 步";
        }
        for (int i = 0; i < 12; i++)
        {
            int n = i;
            buttons[n] = Btn("", () => PickCard(n), Tint, Accent, 104).Hint("翻开第 " + (n + 1) + " 张");
            Cover(n);
        }
        Add(Box(Stack(Col((-1, progress), (0, record)), Tiles(4, 10, buttons).Gap(13, -5, 0, -5),
            Col((-1, Label("每翻开两张计一步，步数越少越好。", 13, Muted)), (0, Btn("重新洗牌", () => Go(1)))).Gap(13))), 14);
    }
    void Hands()
    {
        string[] options = { "石头", "剪刀", "布" };
        var line = Label("石头、剪刀、布！", 20, Text, true).Centered();
        var sub = Label("选一个手势，和零同时出招。", 14, Muted).Centered();
        var image = Photo(new(Act.Think, 1, 0, 0, p.Suit, .7, 0, false, p.Accessory), 208).Centered();
        var score = Label("累计赢了 " + p.Wins + " 次", 13, Accent, true).Centered();
        void Play(int mine)
        {
            var other = Random.Shared.Next(3);
            bool draw = mine == other, win = (mine + 1) % 3 == other;
            if (win)
                p.Wins++;
            line.Text = draw ? "平局，再来！" : win ? "你赢啦！" : "零赢啦！";
            sub.Text = "你出了「" + options[mine] + "」    ·    零出了「" + options[other] + "」";
            score.Text = "累计赢了 " + p.Wins + " 次";
            image.Source = Export.Portrait(new(draw ? Act.Shock : win ? Act.Sad : Act.Cheer, 1.6, 0, 0, p.Suit, .45, 0, false, p.Accessory));
            Reward(draw ? "咦，我们想到一起去了。" : win ? "你果然看穿了我的招式！" : "猜中啦，我赢了！", win);
        }
        Add(Box(Stack(score.Gap(7), image.Gap(5), line.Gap(5), sub.Gap(9), Tiles(3, 12, options.Select((s, i) => Primary(s, () => Play(i), 45)).ToArray()).Gap(23, -6, 15, -6))), 14);
    }
}

public sealed class StarField : FrameworkElement
{
    public int Score
    {
        get; private set;
    }
    public string Message = "";
    public record FallingStar(double X, double Y, double Speed, int Kind, double Size);
    readonly List<FallingStar> items = new();
    readonly Random rand = new();
    readonly int costume, accessory;
    double pos = .5, dest = .5, time = 1.43, spawn, blink;
    bool hurt;
    public StarField(int suit, int acc)
    {
        costume = suit;
        accessory = acc;
        MouseMove += (_, e) => dest = Clamp(e.GetPosition(this).X / Max(1, ActualWidth), .055, .945);
        KeyDown += (_, e) => { if (e.Key == Key.Left || e.Key == Key.Right) { dest = Clamp(dest + (e.Key == Key.Left ? -.085 : .085), .055, .945); e.Handled = true; } };
        items.Add(new(.13, .21, 0, 0, 17));
        items.Add(new(.31, .47, 0, 1, 13));
        items.Add(new(.65, .24, 0, 2, 14));
        items.Add(new(.79, .62, 0, 0, 16));
        items.Add(new(.92, .22, 0, 1, 17));
        items.Add(new(.48, .29, 0, 0, 12));
    }
    public void Reset()
    {
        items.Clear();
        time = 0;
        spawn = .12;
        Score = 0;
        pos = dest = .5;
        blink = 0;
        Message = "";
        InvalidateVisual();
    }
    public static int Points(int id) => id == 2 ? -15 : id == 1 ? 20 : 10;
    public void Step(double dt, double now)
    {
        time = now;
        spawn -= dt;
        pos += Clamp(dest - pos, -2.8 * dt, 2.8 * dt);
        if (spawn <= 0)
        {
            int n = rand.Next(10);
            items.Add(new(.05 + .9 * rand.NextDouble(), -.07, .38 + rand.NextDouble() * .17 + time * .005, n < 2 ? 2 : n < 4 ? 1 : 0, 12 + rand.Next(4)));
            spawn = .58 - time * .008;
        }
        for (int i = items.Count - 1; i >= 0; i--)
        {
            var v = items[i];
            v = v with
            {
                Y = v.Y + v.Speed * dt
            };
            items[i] = v;
            if (v.Y >= .715 && v.Y <= .92 && Abs(v.X - pos) * ActualWidth < 39 + v.Size * .7)
            {
                Score = Max(0, Score + Points(v.Kind));
                hurt = v.Kind == 2;
                blink = time + .35;
                items.RemoveAt(i);
            }
            else if (v.Y > 1.1)
                items.RemoveAt(i);
        }
        InvalidateVisual();
    }
    protected override void OnRender(DrawingContext d)
    {
        double w = ActualWidth, h = ActualHeight;
        var bounds = new Rect(0, 0, w, h);
        d.PushClip(new RectangleGeometry(bounds, 13, 13));
        d.DrawRectangle(Ink("1B1B53/454EAB/987ED6"), null, bounds);
        for (int i = 0; i < 66; i++)
        {
            double x = i * 91.6 % w, y = (i * i * 19.7 + 17) % (h * .9), r = 1 + .6 * Sin(time * 2 + i);
            d.DrawEllipse(Ink("BBE0F1FF"), null, new(x, y), r, r);
        }
        d.DrawEllipse(Ink("~F4FFF9E5/48F9EEFC/00DBB8F9"), null, new(w * .82, 61), 67, 67);
        d.DrawEllipse(Ink("FFFAE3"), null, new(w * .82, 61), 29, 29);
        d.DrawEllipse(Ink("373E91"), null, new(w * .82 - 10, 54), 27, 27);
        for (int i = 0; i < 34; i++)
        {
            double hh = 15 + (i * 93 % 68);
            d.DrawRectangle(Ink(i % 2 == 0 ? "7A252771" : "96303B82"), null, new Rect(i * 19, h - hh, 20, hh));
            for (int j = 0; j < 3; j++)
                if (hh > 12 + j * 7)
                    d.DrawRectangle(Ink("80FFCF99"), null, new Rect(i * 19 + 6, h - hh + 5 + j * 8, 4, 3));
        }
        foreach (var drop in items)
        {
            double x = drop.X * w, y = drop.Y * h;
            bool dark = drop.Kind == 2;
            d.PushTransform(new TranslateTransform(x, y));
            d.PushTransform(new ScaleTransform(drop.Size / 15, drop.Size / 15));
            d.DrawEllipse(Ink(dark ? "~969439AE/00000000" : "~99FFFFF0/00FFEA97"), null, new(0, 0), 33, 33);
            d.PushTransform(new RotateTransform(Sin(time * 3 + x) * 16));
            var path = Art.Path(dark ? "M0,-18 L5,-10 L14,-14 L12,-4 L19,1 L11,6 L13,15 L4,12 L-1,18 L-6,11 L-15,13 L-12,4 L-19,-2 L-11,-7 L-13,-15 L-4,-11Z" :
                "M0,-17 L5,-6 L17,-5 L8,3 L10,15 L0,9 L-10,15 L-8,3 L-17,-5 L-5,-6Z");
            d.DrawGeometry(Ink(dark ? "BF6CEF/572396/221740" : drop.Kind == 1 ? "CCFFFF/4CC9FF/3983FA" : "FFFFA3/FFCE54/F79428"), new Pen(Ink(dark ? "F6A5FF" : "FFFAD8"), 1.8) { LineJoin = PenLineJoin.Round }, path);
            d.DrawEllipse(Ink(dark ? "FFFFFF" : "53315E"), null, new(-4, 0), 1.45, 2.4);
            d.DrawEllipse(Ink(dark ? "FFFFFF" : "53315E"), null, new(4, 0), 1.45, 2.4);
            d.Pop();
            d.Pop();
            d.Pop();
        }
        d.PushTransform(new TranslateTransform(pos * w - 42, h - 94));
        d.PushTransform(new ScaleTransform(.2625, .2625));
        new Art(d).Draw(new(time < blink ? (hurt ? Act.Shock : Act.Cheer) : Act.Star, time, 0, -.6, costume, time, 0, false, accessory));
        d.Pop();
        d.Pop();
        if (Message != "")
        {
            d.DrawRectangle(Ink("88231D56"), null, bounds);
            Export.Caption(d, Message, w / 2, h / 2, 28, "283998", w - 40);
        }
        d.Pop();
    }
}
