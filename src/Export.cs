namespace ZeroPet;

public static class Export
{
    public static BitmapSource Paint(int w, int h, Action<DrawingContext> draw)
    {
        DrawingVisual v = new();
        RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality);
        using (var dc = v.RenderOpen())
        {
            draw(dc);
        }
        var b = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        b.Render(v);
        b.Freeze();
        return b;
    }
    public static void Png(BitmapSource b, Stream f)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(b));
        enc.Save(f);
    }
    public static void Png(BitmapSource b, string file)
    {
        using var f = File.Create(file);
        Png(b, f);
    }
    public static BitmapSource Portrait(Pose p, double scale = 1, bool shadow = true) => Paint((int)(320 * scale), (int)(360 * scale), dc =>
    {
        dc.PushTransform(new ScaleTransform(scale, scale));
        new Art(dc, scale).Draw(p, shadow);
        dc.Pop();
    });
    public static void Caption(DrawingContext dc, string str, double x, double y, double size, string color, double limit)
    {
        var text = new FormattedText(str, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), size, Art.Ink(color), 1);
        double k = Min(1, limit / Max(1, text.Width));
        dc.PushTransform(new TranslateTransform(x, y));
        dc.PushTransform(new ScaleTransform(k, k));
        var g = text.BuildGeometry(new Point(-text.Width / 2, -text.Height / 2));
        dc.DrawGeometry(Art.Ink(color), new Pen(Brushes.White, size * .17) { LineJoin = PenLineJoin.Round }, g);
        dc.DrawGeometry(Art.Ink(color), null, g);
        dc.Pop();
        dc.Pop();
    }
    public static BitmapSource Sticker(Pose p, string txt) => Paint(768, 840, dc =>
    {
        dc.PushTransform(new TranslateTransform(64, 10));
        dc.PushTransform(new ScaleTransform(2, 2));
        new Art(dc, 2).Draw(p, false);
        dc.Pop();
        dc.Pop();
        Caption(dc, txt, 384, 759, 77, "343251", 710);
    });
    public static void Sheet(string folder)
    {
        Directory.CreateDirectory(folder);
        var list = new[] { Act.Idle, Act.Wave, Act.Pat, Act.Dance, Act.Read, Act.Star, Act.Wink, Act.Sleep, Act.Walk, Act.Jump, Act.Eat, Act.Tea, Act.Game, Act.Think, Act.Hug, Act.Lift };
        Png(Paint(1280, 1440, dc =>
        {
            for (int i = 0; i < list.Length; i++)
            {
                dc.PushTransform(new TranslateTransform(i % 4 * 320, i / 4 * 360));
                dc.DrawRectangle(Art.Ink(i / 4 % 2 == 0 ? "E8EFFF/F4F7FF" : "282745/363960"), null, new Rect(0, 0, 320, 360));
                new Art(dc).Draw(new(list[i], 1.25, .1, .05, i % 4 == 3 ? 1 : i % 4 == 2 ? 2 : 0, .72));
                dc.Pop();
            }
        }), System.IO.Path.Combine(folder, "poses.png"));
        void Contact(string file, int cols, double scale, Func<int, int, Pose> find)
        {
            int width = (int)(320 * scale), height = (int)(360 * scale);
            Png(Paint(cols * width, 3 * height, dc =>
            {
                for (int s = 0; s < 3; s++)
                    for (int i = 0; i < cols; i++)
                    {
                        dc.PushTransform(new TranslateTransform(i * width, s * height));
                        dc.PushTransform(new ScaleTransform(scale, scale));
                        dc.DrawRectangle(Art.Ink((i + s) % 2 == 0 ? "262841" : "D9E7FE"), null, new Rect(0, 0, 320, 360));
                        new Art(dc, scale).Draw(find(s, i));
                        dc.Pop();
                        dc.Pop();
                    }
            }), System.IO.Path.Combine(folder, file + ".png"));
        }
        Contact("turn", 4, .75, (s, i) => new(Act.Spin, 1.55, 0, 0, s, i * PI / 12));
        Contact("walk", 8, .625, (s, i) => new(Act.Walk, 1.1, 0, 0, s, i * PI / 36, Direction: -1));
        Contact("details", 5, 1, (s, i) => new(i == 4 ? Act.Jump : Act.Idle, i == 3 ? 3.98 : 1.55, i == 0 ? 0 : i == 1 ? 1 : -1, i == 0 ? 0 : i == 1 ? 1 : -1, s, .275, i == 3 ? 1 : 0));
        Contact("access", 6, .75, (s, i) => new(new[] { Act.Idle, Act.Hug, Act.Read, Act.Sleep, Act.Cheer, Act.Sit }[i], .76, 0, 0, s, .58, Accessory: 3));
        foreach (var a in Enum.GetValues<Act>())
            for (int i = 0; i < 3; i++)
                _ = Portrait(new(a, 1.9, 0, 0, i, .4, 0, false, i + 1), 0.5);
    }
    public static void Proof(string folder)
    {
        void Detail(string file, int w, int h, int cols, int rows, double scale, double x, double y, Func<int, int, Pose> find)
        {
            Png(Paint(w * cols, h * rows, dc =>
            {
                for (int j = 0; j < rows; j++)
                    for (int i = 0; i < cols; i++)
                    {
                        dc.PushTransform(new TranslateTransform(i * w, j * h));
                        dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, h)));
                        dc.DrawRectangle(Art.Ink((i + j) % 2 == 0 ? "252547" : "CBE0FE"), null, new Rect(0, 0, w, h));
                        dc.PushTransform(new ScaleTransform(scale, scale));
                        dc.PushTransform(new TranslateTransform(-x, -y));
                        new Art(dc, scale).Draw(find(j, i), false);
                        dc.Pop();
                        dc.Pop();
                        dc.Pop();
                        dc.Pop();
                    }
            }), System.IO.Path.Combine(folder, file + ".png"));
        }
        Detail("foot", 420, 244, 4, 3, 2.15, 43, 230, (s, i) => new(Act.Walk, .4, 0, 0, s, (new[] { 0, 2, 4, 6 })[i] * PI / 36, Direction: -1));
        Detail("eyes", 480, 296, 3, 2, 3, 80, 98, (s, i) => new(s == 1 && i == 2 ? Act.Wink : Act.Idle, i == 0 ? 3.975 : .45, s == 0 ? -1 : 1, s == 0 ? -1 : 1, s, .58, s));
        Detail("joins", 478, 264, 3, 4, 2, 40, 133, (s, i) => new(new[] { Act.Jump, Act.Wave, Act.Hug, Act.Eat }[s], 1.3, 1, -1, i, .275));
        Detail("hair", 300, 160, 4, 3, 2, 85, 0, (s, i) => new(i == 0 ? Act.Idle : Act.Jump, i * .55, i % 2 == 0 ? -1 : 1, 0, s, .275));
        Png(Paint(1470, 495, dc =>
        {
            for (int s = 0; s < 3; s++)
            {
                var tex = Sprites.Get(s, Sprites.Wave);
                dc.PushTransform(new TranslateTransform(490 * s, 0));
                dc.PushClip(new RectangleGeometry(new Rect(0, 0, 490, 495)));
                dc.DrawRectangle(Art.Ink("2A2547"), null, new Rect(0, 0, 490, 495));
                dc.PushTransform(new ScaleTransform(5, 5));
                dc.PushTransform(new TranslateTransform(-10, -130));
                dc.DrawImage(tex, new Rect(0, 0, tex.PixelWidth, tex.PixelHeight));
                for (int n = 1; n <= 25; n++)
                {
                    dc.DrawLine(new Pen(Art.Ink("5579ADBA"), .26), new Point(n * 10, 130), new Point(n * 10, 229));
                    dc.DrawLine(new Pen(Art.Ink("5579ADBA"), .26), new Point(10, n * 10), new Point(108, n * 10));
                }
                dc.Pop();
                dc.Pop();
                dc.Pop();
                dc.Pop();
            }
        }), System.IO.Path.Combine(folder, "palm.png"));
        for (int page = 0; page < 3; page++)
            Png(Paint(1500, 849, dc =>
            {
                for (int s = 0; s < 3; s++)
                    for (int i = 0; i < 5; i++)
                    {
                        var tex = Sprites.Get(s, i + page * 5);
                        dc.PushTransform(new TranslateTransform(300 * i, 283 * s));
                        dc.PushClip(new RectangleGeometry(new Rect(0, 0, 300, 283)));
                        dc.DrawRectangle(Art.Ink("2A2547"), null, new Rect(0, 0, 300, 283));
                        dc.DrawImage(tex, new Rect(0, 0, tex.PixelWidth, tex.PixelHeight));
                        for (int n = 1; n < 6; n++)
                        {
                            dc.DrawLine(new Pen(Art.Ink("6076ADB3"), 1), new Point(n * 50, 0), new Point(n * 50, 283));
                            dc.DrawLine(new Pen(Art.Ink("6076ADB3"), 1), new Point(0, n * 50), new Point(300, n * 50));
                        }
                        dc.Pop();
                        dc.Pop();
                    }
            }), System.IO.Path.Combine(folder, "poses" + page + ".png"));
    }
    public static void IconFile(string target)
    {
        var sizes = new[] { 16, 24, 32, 48, 64, 128, 256 };
        var raw = sizes.Select(n =>
        {
            using var m = new MemoryStream();
            Png(Paint(n, n, dc =>
            {
                dc.PushTransform(new ScaleTransform(n / 256d, n / 256d));
                dc.DrawRoundedRectangle(Art.Ink("A7CCFF/586FF3/4542BC"), null, new Rect(2, 2, 252, 252), 64, 64);
                dc.PushClip(new RectangleGeometry(new Rect(2, 2, 252, 252), 64, 64));
                dc.PushTransform(new TranslateTransform(-70, -20));
                dc.PushTransform(new ScaleTransform(1.24, 1.24));
                new Art(dc, 1.24 * n / 256).Draw(new(Act.Idle, .1, 0, 0, 0, .6), false);
                dc.Pop();
                dc.Pop();
                dc.Pop();
                dc.Pop();
            }), m);
            return m.ToArray();
        }).ToArray();
        using var b = new BinaryWriter(File.Create(target));
        b.Write((short)0);
        b.Write((short)1);
        b.Write((short)sizes.Length);
        int off = 6 + 16 * sizes.Length;
        for (int i = 0; i < sizes.Length; i++)
        {
            b.Write((byte)sizes[i]);
            b.Write((byte)sizes[i]);
            b.Write((short)0);
            b.Write((short)1);
            b.Write((short)32);
            b.Write(raw[i].Length);
            b.Write(off);
            off += raw[i].Length;
        }
        foreach (var p in raw)
            b.Write(p);
    }
}
