using static ZeroPet.Art;
namespace ZeroPet;
public static class Showcase
{
    static readonly (Act Action, string Label)[][] acts ={
        new[]{(Act.Idle,"日常"),(Act.Idle,"日常"),(Act.Idle,"日常")},
        new[]{(Act.Wave,"挥手击掌"),(Act.Sprout,"轻点呆毛"),(Act.Wink,"戳戳脸颊")},
        new[]{(Act.Walk,"散步"),(Act.Sleep,"小睡"),(Act.Dance,"跳舞")},
        new[]{(Act.Hug,"抱抱"),(Act.Eat,"吃面包"),(Act.Tea,"喝茶")},
        new[]{(Act.Game,"玩掌机"),(Act.Read,"读书"),(Act.Star,"许愿")},
        new[]{(Act.Spin,"转圈"),(Act.Spin,"转圈"),(Act.Spin,"转圈")}
    };
    static void Type(DrawingContext d, string text, double x, double y, int n, string color, bool bold = false, bool centered = false)
    {
        var t = new FormattedText(text, CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal),
            n, Ink(color), 1);
        d.DrawText(t, new Point(centered ? x - t.Width / 2 : x, y));
    }
    static void Frame(DrawingContext d, double time)
    {
        d.DrawRectangle(Ink("E0EAFF/F3F5FF/E8E5FF"), null, new Rect(0, 0, 1280, 720));
        d.DrawEllipse(Ink("~CDFFFFFF/00FFFFFF"), null, new(483, 201), 720, 590);
        void Spark(double x, double y, double r, string c)
        {
            d.PushTransform(new TranslateTransform(x, y));
            d.PushTransform(new ScaleTransform(r / 10, r / 10));
            d.DrawGeometry(Ink(c), null, Art.Path("M0,-12 Q1,-2 11,0 Q2,1 0,12 Q-1,2 -11,0 Q-1,-1 0,-12Z"));
            d.Pop();
            d.Pop();
        }
        Spark(57, 67, 17, "526DEF");
        Spark(77, 48, 8, "F19E51");
        Type(d, "零号桌宠", 96, 36, 40, "212957", true);
        Type(d, "异环  /  鉴定师 · 零", 295, 53, 20, "56679D", true);
        Type(d, "摸摸头  ·  双击打开面板  ·  中键抛星星", 855, 57, 20, "505E91");
        int beat = (int)(time / 2.5) % acts.Length;
        double elapsed = time % 2.5;
        for (int i = 0; i < 3; i++)
        {
            double x = 42 + i * 404;
            var colors = new[] { "CEE4FF", "FDE3E0", "FFEBCF" };
            var inks = new[] { "3B5DCF", "C35C72", "BA4336" };
            d.DrawRoundedRectangle(Ink("118493C2"), null, new Rect(x, 136, 388, 529), 30, 30);
            d.DrawRoundedRectangle(Ink("F8FFFFFF"), new Pen(Brushes.White, 2), new Rect(x, 129, 388, 529), 30, 30);
            d.DrawEllipse(Ink(colors[i] + "/FBFBFF"), null, new Point(x + 194, 356), 152, 152);
            var (a, name) = acts[beat][i];
            double off = a == Act.Walk ? -50 * Cos(2 * PI * elapsed / 2.5) : 0;
            d.PushTransform(new TranslateTransform(x + 18 + off, 149));
            d.PushTransform(new ScaleTransform(1.10, 1.10));
            if (a == Act.Spin && elapsed >= 2.09)
                a = Act.Idle;
            double gaze = Sin(2 * PI * elapsed / 2.5);
            var p = new Pose(a, time * 1.14, gaze * .85, Sin(time * 3) * .32, i, elapsed, Direction: elapsed < 1.25 ? 1 : -1);
            new Art(d, 1.1).Draw(p);
            d.Pop();
            d.Pop();
            for (int n = 0; n < 3; n++)
            {
                double u = Cos(3 * time + n * 1.75 + i);
                Spark(x + new[] { 50, 320, 334 }[n], new[] { 244, 216, 247 }[n] + u * 4, 10 + 3 * u, inks[i]);
            }
            Type(d, Desk.Suits[i], x + 194, 544, 28, "272C50", true, true);
            d.DrawRoundedRectangle(Ink(colors[i]), null, new Rect(x + 137, 596, 114, 36), 18, 18);
            Type(d, name, x + 194, 600, 19, inks[i], true, true);
        }
        if (time > 0)
            for (int i = 0; i < acts.Length; i++)
            {
                double x = 515 + 43 * i;
                d.DrawRoundedRectangle(Ink("CBD1F0"), null, new Rect(x, 685, 35, 6), 3, 3);
                if (beat >= i)
                    d.DrawRoundedRectangle(Ink("6173E1"), null, new Rect(x, 685, 35 * (i == beat ? elapsed / 2.5 : 1), 6), 3, 3);
            }
    }
    // Developer-only preview tool. An explicitly supplied FFmpeg path streams
    // WPF frames without writing a second copy of hundreds of PNG files.
    public static void Render(string? encoder)
    {
        Directory.CreateDirectory("checks");
        var first = Export.Paint(1280, 720, dc => Frame(dc, 0));
        Export.Png(first, "checks/cover.png");
        if (encoder == "cover")
            return;
        const int frames = 450;
        if (string.IsNullOrEmpty(encoder))
        {
            Directory.CreateDirectory("checks/frames");
            for (int i = 0; i < frames; i++)
            {
                var img = Export.Paint(1280, 720, dc => Frame(dc, i / 30d));
                Export.Png(img, System.IO.Path.Combine("checks/frames", i.ToString("0000") + ".png"));
            }
            return;
        }
        var info = new System.Diagnostics.ProcessStartInfo(encoder)
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            CreateNoWindow = true
        };
        string[] args ={"-loglevel","error","-y","-f","rawvideo","-pix_fmt","bgra","-s","1280x720","-r","30","-i","pipe:0",
            "-c:v","libx264","-threads","4","-crf","16","-pix_fmt","yuv420p","-movflags","+faststart","-an","零号桌宠_动作预览.mp4"};
        foreach (string arg in args)
            info.ArgumentList.Add(arg);
        using var ff = System.Diagnostics.Process.Start(info) ?? throw new IOException("预览编码器未启动");
        var px = new byte[1280 * 720 * 4];
        using (var stream = ff.StandardInput.BaseStream)
        {
            for (int i = 0; i < frames; i++)
            {
                var img = Export.Paint(1280, 720, dc => Frame(dc, i / 30d));
                img.CopyPixels(px, 1280 * 4, 0);
                stream.Write(px, 0, px.Length);
            }
        }
        ff.WaitForExit();
        if (ff.ExitCode != 0)
            throw new IOException("预览编码器未完成");
    }
}
