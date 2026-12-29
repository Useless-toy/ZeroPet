using System.Text;
using System.Threading.Tasks;
namespace ZeroPet;

// Rendering remains on the UI dispatcher. Quantization and compression run
// independently on plain pixel buffers, so the pet does not stop responding.
internal static class MotionSticker
{
    internal const int Width = 384, Height = 420, Count = 35, Delay = 6;
    internal const double Duration = Count * Delay * .01;
    internal static Pose Frame(Pose p, double elapsed)
    {
        double e = elapsed % Duration;
        double f = 2 * PI * e / Duration;
        Act act = p.A switch
        {
            Act.Wink when e < .19 || e > 1.77 => Act.Idle,
            Act.Sprout when e > 1.86 => Act.Idle,
            _ => p.A
        };
        return p with
        {
            A = act,
            Elapsed = e,
            Time = 3.48 + e,
            X = act == Act.Idle ? .56 * Sin(f) : 0,
            Y = .1 * Sin(2 * f),
            Still = false
        };
    }
    public static BitmapSource Image(Pose p, string text, double elapsed) => Export.Paint(Width, Height, dc =>
    {
        dc.PushTransform(new TranslateTransform(32, 5));
        new Art(dc).Draw(Frame(p, elapsed), false);
        dc.Pop();
        if (!string.IsNullOrWhiteSpace(text))
            Export.Caption(dc, text, 192, 379.5, 38.5, "343251", 355);
    });
    internal static byte[] Capture(Pose p, string caption, int i)
    {
        var rgba = new byte[Width * Height * 4];
        Image(p, caption, i * Delay * .01).CopyPixels(rgba, Width * 4, 0);
        return rgba;
    }
    internal static async Task<byte[]> Create(Pose p, string caption, Action<int> progress)
    {
        var frames = new byte[Count][];
        for (int i = 0; i < Count; i++)
        {
            frames[i] = Capture(p, caption, i);
            progress((i + 1) * 92 / Count);
            await Dispatcher.Yield(DispatcherPriority.Background);
        }
        return await Task.Run(() => Encode(frames));
    }

    internal static void Samples()
    {
        Directory.CreateDirectory("表情包");
        var examples = new (Act Act, int Suit, string Name, string Text)[]{
            (Act.Wave,0,"01_击掌","击个掌吧"),(Act.Sprout,0,"02_呆毛","收到信号！"),(Act.Game,0,"03_掌机","开一局？"),
            (Act.Hug,1,"04_抱抱","今天也辛苦啦"),(Act.Tea,1,"05_热茶","休息一会儿"),(Act.Sleep,1,"06_小睡","晚安"),
            (Act.Star,2,"07_许愿","心想事成"),(Act.Spin,2,"08_转圈",""),(Act.Pat,2,"09_摸头","再摸一下")
        };
        foreach (var x in examples)
        {
            var model = new Pose(x.Act, Suit: x.Suit);
            var frames = Enumerable.Range(0, Count).Select(i => Capture(model, x.Text, i)).ToArray();
            File.WriteAllBytes(Path.Combine("表情包", x.Name + ".gif"), Encode(frames));
        }
    }

    // One adaptive palette for the whole cycle keeps the eye and hair colors
    // stable across frames. Index zero is reserved for transparent pixels.
    sealed class Bucket
    {
        internal readonly int[] Colors;
        internal readonly int Channel, Weight, Range;
        internal Bucket(int[] colors, int[] count)
        {
            Colors = colors;
            foreach (int key in colors)
                Weight += count[key];
            foreach (int shift in new[] { 5, 10, 0 })
            {
                int lo = 31, hi = 0;
                foreach (int key in colors)
                {
                    int c = key >> shift & 31;
                    lo = Min(lo, c);
                    hi = Max(hi, c);
                }
                if (hi - lo > Range)
                {
                    Range = hi - lo;
                    Channel = shift;
                }
            }
        }
        internal (Bucket, Bucket) Split(int[] count)
        {
            Array.Sort(Colors, (x, y) => ((x >> Channel) & 31) - ((y >> Channel) & 31));
            int n = 0, mass = 0;
            do
            {
                mass += count[Colors[n++]];
            } while (mass * 2 < Weight && n < Colors.Length - 1);
            return (new(Colors[..n], count), new(Colors[n..], count));
        }
    }
    static int Key(byte[] px, int i)
    {
        int a = px[i + 3];
        if (a < 112)
            return -1;
        if (a == 255)
            return (px[i + 2] >> 3 << 10) | (px[i + 1] >> 3 << 5) | (px[i] >> 3);
        return (Min(255, px[i + 2] * 255 / a) >> 3 << 10) | (Min(255, px[i + 1] * 255 / a) >> 3 << 5) | (Min(255, px[i] * 255 / a) >> 3);
    }
    static (byte[] table, byte[] map) Palette(byte[][] frames)
    {
        var hist = new int[32768];
        foreach (var px in frames)
            for (int i = 0; i < px.Length; i += 4)
            {
                int k = Key(px, i);
                if (k >= 0)
                    hist[k]++;
            }
        var keys = Enumerable.Range(0, hist.Length).Where(c => hist[c] > 0).ToArray();
        var parts = new List<Bucket> { new(keys, hist) };
        while (parts.Count < 255)
        {
            var best = parts.MaxBy(b => b.Range * Sqrt(b.Weight))!;
            if (best.Colors.Length <= 1)
                break;
            parts.Remove(best);
            var pair = best.Split(hist);
            parts.Add(pair.Item1);
            parts.Add(pair.Item2);
        }
        var table = new byte[768];
        var map = new byte[32768];
        for (int j = 0; j < parts.Count; j++)
        {
            var b = parts[j];
            for (int z = 0; z < 3; z++)
            {
                long sum = 0;
                foreach (int c in b.Colors)
                    sum += ((c >> (10 - z * 5)) & 31) * (long)hist[c];
                table[(j + 1) * 3 + z] = (byte)Clamp(Round(255d * sum / (31 * b.Weight)), 0, 255);
            }
        }
        foreach (int key in keys)
        {
            int r = (key >> 10) * 255 / 31, g = (key >> 5 & 31) * 255 / 31, b = (key & 31) * 255 / 31;
            int best = int.MaxValue;
            for (int j = 1; j <= parts.Count; j++)
            {
                int dr = r - table[j * 3], dg = g - table[j * 3 + 1], db = b - table[j * 3 + 2];
                int distance = 3 * dr * dr + 4 * dg * dg + 2 * db * db;
                if (distance < best)
                {
                    best = distance;
                    map[key] = (byte)j;
                }
            }
        }
        return (table, map);
    }
    internal static byte[] Encode(byte[][] frames)
    {
        var (colors, map) = Palette(frames);
        using var file = new MemoryStream();
        using var writer = new BinaryWriter(file);
        void Pair(int n) => writer.Write((ushort)n);
        void Bytes(params byte[] n) => writer.Write(n);
        writer.Write(Encoding.ASCII.GetBytes("GIF89a"));
        Pair(Width);
        Pair(Height);
        Bytes(0xF7, 0, 0);
        writer.Write(colors);
        Bytes(0x21, 255, 11);
        writer.Write(Encoding.ASCII.GetBytes("NETSCAPE2.0"));
        Bytes(3, 1, 0, 0, 0);
        var idx = new byte[Width * Height];
        foreach (var frame in frames)
        {
            for (int i = 0; i < idx.Length; i++)
            {
                int key = Key(frame, 4 * i);
                idx[i] = key < 0 ? (byte)0 : map[key];
            }
            // Clear to transparent between frames, including the outer sparkles.
            Bytes(0x21, 0xF9, 4, 9);
            Pair(Delay);
            Bytes(0, 0, 0x2C);
            Pair(0);
            Pair(0);
            Pair(Width);
            Pair(Height);
            Bytes(0, 8);
            Compress(idx, writer);
            writer.Write((byte)0);
        }
        writer.Write((byte)0x3B);
        return file.ToArray();
    }
    static void Compress(byte[] pixels, BinaryWriter dest)
    {
        int nbits = 9, next = 258, used = 0, buffer = 0, len = 0;
        var block = new byte[255];
        var dict = new Dictionary<int, int>(4096);
        void Flush()
        {
            dest.Write((byte)len);
            dest.Write(block, 0, len);
            len = 0;
        }
        void Output(int code)
        {
            buffer |= code << used;
            used += nbits;
            while (used >= 8)
            {
                block[len++] = (byte)buffer;
                if (len == 255)
                    Flush();
                used -= 8;
                buffer >>= 8;
            }
            if (next == (1 << nbits) && nbits < 12)
                nbits++;
        }
        Output(256);
        int prefix = pixels[0];
        for (int i = 1; i < pixels.Length; i++)
        {
            int value = pixels[i], pair = prefix << 8 | value;
            if (dict.TryGetValue(pair, out int code))
            {
                prefix = code;
                continue;
            }
            Output(prefix);
            if (next < 4096)
                dict.Add(pair, next++);
            else
            {
                Output(256);
                next = 258;
                nbits = 9;
                dict.Clear();
            }
            prefix = value;
        }
        Output(prefix);
        Output(257);
        if (used > 0)
            block[len++] = (byte)buffer;
        if (len > 0)
            Flush();
    }
}
