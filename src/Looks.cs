using static ZeroPet.UI;
using static ZeroPet.Art;
using Microsoft.Win32;
using System.Windows.Automation;
namespace ZeroPet;
public partial class Desk
{
    int gallery;
    int poseIndex = 1;
    string caption = "今天也辛苦啦";
    public static readonly string[] Suits = { "原始服装", "奶油粉围巾", "金梅瑞雪" };
    void Closet()
    {
        titleTag.Text = "零   /   鉴定师";
        void Tab(int i)
        {
            gallery = i;
            Go(5);
        }
        Add(Row(Choice("换装", gallery == 0, () => Tab(0)).Gap(0, 8), Choice("表情与壁纸", gallery == 1, () => Tab(1)).Gap(0, 8), Choice("成就徽章", gallery == 2, () => Tab(2))));
        if (gallery == 2)
        {
            Badges();
            return;
        }
        if (gallery == 1)
        {
            Album();
            return;
        }
        FrameworkElement Suit(int n)
        {
            bool chosen = n == p.Suit && pet.Custom == null;
            var ill = new Image { Source = Export.Paint(320, 360, dc => new Art(dc).Card(n, p.Accessory)), Width = 164, Height = 184.5, Stretch = Stretch.Uniform };
            var details = Stack(ill.Gap(3).Centered(), Label(Suits[n], 15, Text, true).Centered().Gap(5),
                Label(chosen ? "✓   穿戴中" : "点击换装", 12, chosen ? Accent : Muted).Centered().Gap(5));
            void Select()
            {
                pet.SetCustom(null);
                p.Suit = n;
                p.FashionMask |= 1 << n;
                pet.Rest(Act.Idle);
                buddy.React(Act.Spin, new[] { "轻装出发，今天去哪里？", "围巾暖暖的，你也要注意保暖。", "梅花开啦，愿你岁岁平安。" }[n], 2.09);
                Go(5);
            }
            var btn = Btn(details, Select, chosen ? "EAF0FF" : "FFFFFF", Accent, 258).Hint(Suits[n]);
            btn.Padding = new Thickness(0);
            return Box(btn, chosen ? Accent : "FFFFFF", 1, 13, chosen ? Accent : Line);
        }
        Add(Tiles(3, 10, Suit(0), Suit(1), Suit(2)), 15);
        var accessories = new[] { "不佩戴", "星星发夹", "小皇冠", "圆框眼镜" }.Select((name, i) => Choice(name, p.Accessory == i, () => { p.Accessory = i; buddy.React(Act.Wink, "这下怎么样？", 2); Go(5); })).ToArray();
        Add(Box(Stack(Section("小配饰", "搭配内置服装"), Tiles(4, 9, accessories).Gap(10, -4, 0, -4))), 13);
        var note = pet.Custom == null ? "透明 PNG 会作为独立的静态外观" : "已启用自定义立绘，点上方任意服装可恢复";
        Add(Box(Col((-1, Stack(Label("自定义立绘", 14, Text, true), Label(note, 12, Muted).Gap(4))), (0, Btn("导入 PNG", Import)))), 13);
    }
    void Import()
    {
        var dialog = new OpenFileDialog { Title = "选择透明背景的角色立绘", Filter = "PNG 图片|*.png" };
        if (dialog.ShowDialog(this) != true)
            return;
        try
        {
            var img = PetWindow.LoadCustom(dialog.FileName);
            string path = System.IO.Path.Combine(buddy.Data.Folder, "custom.png");
            if (!string.Equals(path, dialog.FileName, StringComparison.OrdinalIgnoreCase))
                File.Copy(dialog.FileName, path, true);
            pet.SetCustom(img);
            buddy.Saved();
            Toast("已切换为自定义立绘，点击内置服装可还原");
            Go(5);
        }
        catch (Exception) { Toast("无法读取立绘，请用 4096 像素以内的有效 PNG"); }
    }
    void Badges()
    {
        var list = p.Badges();
        var hours = p.Seconds / 3600;
        Add(Box(Stack(Section("一起度过的日子", list.Count(a => a.Got) + " / 12 枚徽章"),
            Label($"陪伴 {p.Days} 天    ·    在线 {hours} 小时 {p.Seconds / 60 % 60} 分钟    ·    专注 {p.FocusMinutes} 分钟    ·    完成 {p.Plays} 局游戏", 13, Muted).Gap(9))), 13);
        Add(Tiles(3, 10, list.Select(b =>
        {
            var icon = Glyph(b.Got ? "\uE735" : "\uE72E", 20, b.Got ? "DC8D30" : "9EA8BF");
            var row = Col((35, icon.Gap(0, 11)), (-1, Stack(Label(b.Name, 14, b.Got ? Text : Muted, true), Label(b.Rule, 12, Muted).Gap(5))));
            return Box(row, b.Got ? "FFF9E9" : "FFFFFF", 15, 12, b.Got ? "F2DCA3" : Line);
        }).ToArray()), 14);
        Add(Label("每日首次见面、陪零玩耍、完成专注和待办，都会积累亲密度。", 12, Muted), 16);
    }
    bool makingGif;
    void Album()
    {
        var poses = new[]{Act.Idle,Act.Hug,Act.Cheer,Act.Wink,Act.Eat,Act.Tea,Act.Shock,Act.Sad,Act.Sleep,Act.Star,
            Act.Wave,Act.Think,Act.Sprout,Act.Spin,Act.Jump,Act.Dance,Act.Read,Act.Sit,Act.Game,Act.Pat};
        var names = new[]{"日常","抱抱","开心","眨眼","开饭","喝茶","震惊","委屈","晚安","许愿",
            "招手","思考","呆毛","转圈","跳跃","跳舞","读书","坐坐","游戏","摸头"};
        var text = Edit(caption, "表情文字，清空即导出无字版", 22);
        Pose Model() => new(poses[poseIndex], 1, 0, 0, p.Suit, .62, 0, false, p.Accessory);
        var image = new Canvas { Width = 384, Height = 420 };
        var actor = new Actor { Width = 320, Height = 360, Shadow = false };
        Canvas.SetLeft(actor, 32);
        Canvas.SetTop(actor, 5);
        image.Children.Add(actor);
        var title = new Image { Width = 384, Height = 78 };
        Canvas.SetTop(title, 340);
        image.Children.Add(title);
        var picture = new Viewbox { Child = image, Width = 210, Height = 229, Stretch = Stretch.Uniform };
        void Caption()
        {
            title.Source = string.IsNullOrWhiteSpace(caption) ? null : Export.Paint(768, 156, dc => Export.Caption(dc, caption, 384, 79, 77, "343251", 710));
        }
        text.TextChanged += (_, _) => { caption = text.Text; Caption(); };
        Caption();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var show = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(60) };
        void Display() => actor.Render(MotionSticker.Frame(Model(), watch.Elapsed.TotalSeconds));
        show.Tick += (_, _) => { if (IsVisible && WindowState != WindowState.Minimized) Display(); };
        Display();
        show.Start();
        cleanup = () => show.Stop();
        void Save(bool sky)
        {
            var file = new SaveFileDialog { FileName = sky ? "零_海边的蓝调时刻.png" : "零_" + names[poseIndex] + ".png", DefaultExt = ".png", Filter = "PNG 图片|*.png", Title = "保存到本机" };
            if (file.ShowDialog(this) != true)
                return;
            try
            {
                if (sky)
                {
                    using var pic = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/BlueHour.png")).Stream;
                    using var output = File.Create(file.FileName);
                    pic.CopyTo(output);
                }
                else
                    Export.Png(Export.Sticker(Model(), caption), file.FileName);
                Toast("已保存到 " + file.SafeFileName);
            }
            catch (Exception) { Toast("保存失败，请换一个可写入的文件夹"); }
        }
        var progress = Primary("保存 GIF", () => { }, 34);
        progress.Click += async (_, _) =>
        {
            if (makingGif)
            {
                Toast("上一张动图还在生成中");
                return;
            }
            var file = new SaveFileDialog { FileName = "零_" + names[poseIndex] + ".gif", DefaultExt = ".gif", Filter = "GIF 动图|*.gif", Title = "保存透明动图" };
            if (file.ShowDialog(this) != true)
                return;
            makingGif = true;
            progress.IsEnabled = false;
            try
            {
                var bytes = await MotionSticker.Create(Model(), caption, n => progress.Content = $"生成中 {n}%");
                await File.WriteAllBytesAsync(file.FileName, bytes);
                if (IsVisible)
                    Toast("动图已保存到 " + file.SafeFileName);
            }
            catch (Exception ex) { buddy.Data.Log(ex); Toast("保存失败，请检查磁盘空间或更换文件夹"); }
            finally { makingGif = false; progress.IsEnabled = true; progress.Content = "保存 GIF"; }
        };
        var choices = names.Select((name, i) => Choice(name, poseIndex == i, () => { poseIndex = i; Go(5); }, 28)).ToArray();
        var buttons = Tiles(2, 8, Btn("保存 PNG", () => Save(false), Tint, Accent, 34), progress);
        var form = Stack(Section("自制表情", "透明背景 · 20 种动作"),
            Tiles(5, 5, choices).Gap(9, -2.5, 0, -2.5), Placeholder(text, "留空导出无字表情").Gap(11), buttons.Gap(7, -4, -4, -4));
        Add(Box(Col((235, Box(picture, "E8EEFF/F6F8FF", 7, 12, "00000000").Gap(0, 15)), (-1, form))), 14);
        var wall = new Border { Height = 129, CornerRadius = new CornerRadius(11), Background = new ImageBrush(Sky) { Stretch = Stretch.UniformToFill } };
        var right = Stack(Label("海边的蓝调时刻", 16, Text, true), Label("零的海特洛夜景壁纸  ·  " + WallSize, 12, Muted).Gap(8),
            Btn("保存壁纸", () => Save(true)).Gap(16));
        right.VerticalAlignment = VerticalAlignment.Center;
        Add(Box(Col((235, wall), (-1, right.Gap(0, 0, 0, 19)))), 13);
    }

    void Settings()
    {
        titleTag.Text = "设置自动保存在本机";
        Grid Check(string name, bool yes, Action<bool> set, string? sub = null)
        {
            var text = Stack(Label(name, 13, Text, true));
            if (sub != null)
                text.Children.Add(Label(sub, 11.5, Muted).Gap(3));
            text.VerticalAlignment = VerticalAlignment.Center;
            return Col((-1, text), (0, Toggle(name, yes, on => { set(on); buddy.Saved(); })));
        }
        Grid Percent(string name, int from, int to, int start, Action<int> set)
        {
            var n = Label(start + "%", 13, Accent, true);
            n.HorizontalAlignment = HorizontalAlignment.Right;
            var slider = Range(name, start, from, to, 5, val => { n.Text = val + "%"; set(val); buddy.Saved(); });
            return Col((85, Label(name, 13, Text, true)), (-1, slider), (58, n));
        }
        Grid Pair(Grid a, Grid b) => Col((-1, a.Gap(0, 19)), (-1, b.Gap(0, 0, 0, 19)));
        void Space(FrameworkElement e) => Add(e, 12);
        var name = Edit(p.Nick, "告诉零该怎么称呼你", 12);
        void SaveName()
        {
            if (name.Text.Trim() == "")
            {
                Toast("给自己起个名字吧");
                return;
            }
            p.Nick = name.Text.Trim();
            buddy.React(Act.Wave, "记住了，" + p.Nick + "！", 2);
            Toast("称呼已保存");
        }
        name.KeyDown += (_, e) => { if (e.Key == Key.Return) { SaveName(); e.Handled = true; } };
        Add(Box(Col((85, Label("你的称呼", 13, Text, true)), (-1, name.Gap(0, 9)), (0, Btn("保存称呼", SaveName)))));
        Space(Box(Stack(Section("桌面显示", "滚轮也可以缩放"),
            Percent("桌宠大小", 40, 200, p.Zoom, n => { p.Mini = false; p.Zoom = n; pet.SetSize(); }).Gap(14),
            Percent("不透明度", 30, 100, p.Opacity, n => { p.Opacity = n; pet.Opacity = n / 100d; }).Gap(14), Divider(),
            Pair(Check("始终置顶", p.OnTop, v => pet.Topmost = p.OnTop = v), Check("迷你模式", p.Mini, v => { p.Mini = v; pet.SetSize(); })),
            Pair(Check("边缘吸附", p.Snap, v => p.Snap = v), Check("全屏时自动隐藏", p.AutoHide, v => p.AutoHide = v)).Gap(14),
            Pair(Check("鼠标穿透", pet.Through, v => pet.ThroughMode(v), "双击托盘头像可恢复"), Check("登录时自动启动", Native.AutoRun(), v =>
            {
                try
                {
                    if (!buddy.Testing)
                        Native.AutoRun(v);
                }
                catch (Exception) { Toast("系统拒绝了自启设置"); Go(6); }
            })).Gap(14))));
        Space(Box(Stack(Section("动作与声音"),
            Pair(Check("自由散步", p.Roam, v => { p.Roam = v; if (v) { p.Follow = false; p.Static = false; pet.Rest(Act.Idle); Go(6); } }),
                 Check("静态展示", p.Static, v => { p.Static = v; if (v) { p.Follow = p.Roam = false; Go(6); } }, "O / P 切换造型")).Gap(14),
            Pair(Check("视线跟随鼠标", p.Gaze, v => p.Gaze = v), Check("低帧率省电", p.Eco, v => p.Eco = v)).Gap(14), Divider(),
            Pair(Check("提醒提示音", p.Chime, v => p.Chime = v), Check("整点报时", p.Hourly, v => p.Hourly = v)),
            Pair(Check("中文语音", p.Voice, v =>
            {
                p.Voice = v;
                if (!v)
                    buddy.Voice.Dispose();
                else if (!buddy.Testing && !buddy.Voice.Say("你好，我是零。"))
                {
                    p.Voice = false;
                    Toast("系统没有可用的中文朗读音色");
                    Go(6);
                }
            }, "使用 Windows 本地朗读"), Check("免打扰", p.Quiet, v => p.Quiet = v, "保留已设置的提醒和手动互动")).Gap(14))));
        var freq = new[] { "关闭", "偶尔", "经常" }.Select((s, i) => Choice(s, p.ChatFrequency == i, () => { p.ChatFrequency = i; buddy.Saved(); var y = scroller.VerticalOffset; Go(6); scroller.ScrollToVerticalOffset(y); })).ToArray();
        Space(Box(Col((146, Label("主动聊天频率", 13, Text, true)), (-1, Tiles(3, 6, freq)))));
        Space(Box(Col((-1, Stack(Label("零号桌宠   2.0   /   异环同人作品", 13, Text, true), Label("存档和待办仅保存在当前 Windows 用户目录", 11.5, Muted).Gap(5))),
            (0, Btn("存档目录", () => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(buddy.Data.Folder) { UseShellExecute = true })).Gap(0, 8)),
            (0, Btn("退出桌宠", () => buddy.End(), "FFF0F1", "C24156")))));
    }
}
