namespace ZeroPet;

// Sprite rectangles follow the visible outlines, rather than assuming perfectly
// aligned atlas cells. The anchor is on the floor, not the center of the cell.
internal readonly record struct Cell(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left + 1;
    public int Height => Bottom - Top + 1;
}
internal static class Sprites
{
    static readonly string[] DefaultTex = { "Day", "Snow", "Plum" };
    static readonly string[] ActionTex = { "DayAct", "KnitAct", "PlumAct" };
    static readonly Cell[][] Boxes ={
        new Cell[]{
            new(93,9,347,396),new(498,9,756,397),new(913,9,1167,397),
            new(83,430,358,805),new(479,430,756,797),new(901,430,1180,804),
            new(87,826,347,1229),new(494,826,758,1228),new(904,826,1168,1229)},
        new Cell[]{
            new(92,5,347,402),new(483,5,745,403),new(892,4,1154,403),
            new(78,422,360,808),new(468,429,748,806),new(878,421,1172,807),
            new(83,821,355,1235),new(480,821,751,1236),new(884,820,1159,1235)},
        new Cell[]{
            new(91,6,344,398),new(496,6,750,399),new(911,7,1168,398),
            new(82,427,355,806),new(478,427,757,804),new(904,427,1184,805),
            new(85,821,345,1230),new(493,822,753,1231),new(905,821,1166,1231)},
        new Cell[]{
            new(114,6,354,408),new(505,5,752,407),new(911,6,1186,407),
            new(110,424,354,828),new(506,423,754,824),new(911,425,1186,828),
            new(108,842,355,1245),new(504,841,756,1245),new(910,843,1187,1245)},
        new Cell[]{
            new(107,5,363,401),new(484,4,752,410),new(886,6,1148,407),
            new(106,420,371,814),new(484,420,758,823),new(887,421,1153,822),
            new(102,838,369,1232),new(487,838,762,1248),new(885,840,1150,1247)}
    };
    static readonly Dictionary<string, BitmapSource> textures = new();
    static readonly Dictionary<(int, int), BitmapSource> atlas = new();

    internal static BitmapSource Full(int n) => Texture(DefaultTex[n]);
    static BitmapSource Texture(string name)
    {
        if (textures.TryGetValue(name, out var found))
            return found;
        var uri = new Uri("pack://application:,,,/Assets/Doll/" + name + ".png");
        using var stream = Application.GetResourceStream(uri).Stream;
        var frame = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var src = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        int w = src.PixelWidth, h = src.PixelHeight;
        if (w != 1254 || h != 1254)
            throw new InvalidDataException(name + " 尺寸与动作坐标不符");
        var data = new byte[4 * w * h];
        src.CopyPixels(data, w * 4, 0);
        // Alpha test in the renderer. Stray near-transparent texels must not receive
        // desktop clicks. Retain antialiasing on the silhouette and the hair tips.
        int threshold = name == "Turn" ? 54 : 29;
        for (int i = 0; i < data.Length; i += 4)
        {
            int a = data[i + 3];
            if (a == 255)
                continue;
            a = a <= threshold ? 0 : (a - threshold) * 255 / (255 - threshold);
            data[i] = (byte)(data[i] * a / 255);
            data[i + 1] = (byte)(data[i + 1] * a / 255);
            data[i + 2] = (byte)(data[i + 2] * a / 255);
            data[i + 3] = (byte)a;
        }
        var tex = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, data, w * 4);
        tex.Freeze();
        // Standing masters are materialized into joints once. Only sheets used
        // by additional poses need to survive the initial decode.
        if (name.EndsWith("Act", StringComparison.Ordinal) || name == "Turn")
            textures[name] = tex;
        return tex;
    }

    internal const int Wave = 0, Pat = 1, Hug = 2, Read = 3, Sleep = 4, Pad = 5, Eat = 6, Drink = 7, Star = 8,
                       Side = 9, Back = 10, Sit = 11, Lift = 12, Cheer = 13, Sad = 14;
    internal static BitmapSource Get(int suit, int act)
    {
        if (atlas.TryGetValue((suit, act), out var ready))
            return ready;
        int sheet = act < 9 ? suit : act < 12 ? 3 : 4;
        int slot = act < 9 ? act : suit * 3 + (act % 3);
        var tex = Texture(sheet == 3 ? "Turn" : sheet == 4 ? "EmotionAct" : ActionTex[suit]);
        var area = Boxes[sheet][slot];
        int x = Max(0, area.Left - 3), y = Max(0, area.Top - 3);
        var crop = new CroppedBitmap(tex, new Int32Rect(x, y, Min(area.Width + 6, tex.PixelWidth - x), Min(area.Height + 6, tex.PixelHeight - y)));
        crop.Freeze();
        atlas[(suit, act)] = crop;
        return crop;
    }
    // Each rig joint references a fixed local piece of its source texture.
    // Clip once at source resolution, then reuse the texture when applying transforms.
    internal sealed class Joint
    {
        readonly BitmapSource bitmap;
        readonly Rect bounds;
        public Joint(BitmapSource texture, string outline)
        {
            var path = Art.Path(outline);
            var b = path.Bounds;
            int x = Max(0, (int)Floor(b.X) - 1), y = Max(0, (int)Floor(b.Y) - 1);
            int width = Min(texture.PixelWidth, (int)Ceiling(b.Right) + 1) - x;
            int height = Min(texture.PixelHeight, (int)Ceiling(b.Bottom) + 1) - y;
            bounds = new Rect(x, y, width, height);
            var layer = Export.Paint(width, height, dc =>
            {
                dc.PushTransform(new TranslateTransform(-x, -y));
                dc.PushClip(path);
                dc.DrawImage(texture, new Rect(0, 0, texture.PixelWidth, texture.PixelHeight));
                dc.Pop();
                dc.Pop();
            });
            // WPF treats a live render target as a texture and skips the high quality
            // down-sampling pass. Store the premultiplied pixels as a still source.
            var data = new byte[width * height * 4];
            layer.CopyPixels(data, width * 4, 0);
            bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, data, width * 4);
            bitmap.Freeze();
        }
        readonly BitmapSource?[] levels = new BitmapSource?[4];
        public void Draw(DrawingContext dc, double screen = 4)
        {
            int i = Quality(screen);
            var source = i == 4 ? bitmap : levels[i] ??= Level(bitmap, i);
            dc.DrawImage(source, bounds);
        }
    }

    // Arbitrary rotations otherwise disable pre-filtering on some WPF drivers.
    // Runtime layers use fixed, cached mip levels at the actual monitor DPI.
    static int Quality(double screen) => screen < .59 ? 0 : screen < .97 ? 1 : screen < 1.51 ? 2 : screen < 2.32 ? 3 : 4;
    static BitmapSource Level(BitmapSource bitmap, int quality)
    {
        double level = quality switch
        {
            0 => .16,
            1 => .25,
            2 => .40,
            _ => .625
        };
        var small = new TransformedBitmap(bitmap, new ScaleTransform(level, level));
        small.Freeze();
        return small;
    }
    // The blink frame is registered to the approved face in all three outfits.
    // Keep each eyelid independent so a touch can trigger a one-eye smile.
    internal static class Expression
    {
        public static readonly Joint Left, Right, Smile;
        static Expression()
        {
            var tex = Texture("Blink");
            Left = new(tex, "M369 459 L429 438 L498 418 L559 433 L611 511 L587 561 Q537 581 465 579 L386 542Z");
            Right = new(tex, "M676 480 L721 406 L761 391 L820 403 L887 453 L845 521 Q766 560 694 549Z");
            Smile = new(tex, "M585 569 Q651 557 712 564 L712 630 Q658 662 583 639Z");
        }
    }

    internal sealed class Model
    {
        public readonly Joint Head, Body, ArmL, ArmR, LegL, LegR, Tuft, Eyes;
        public readonly Point Left, Right;
        public Model(int n)
        {
            var img = Full(n);
            Eyes = new(img, "M471 516 C471 483 482 471 508 471 Q553 471 572 514 Q579 551 558 564 Q544 570 511 570 Q472 560 471 516Z M701 503 Q700 449 752 444 Q801 441 798 492 Q797 546 738 545 Q701 542 701 503Z");
            string hairBase = n switch
            {
                1 => "L789 724 L775 696 Q752 651 724 650 Q636 685 540 657 L500 700 L490 727",
                2 => "L763 728 L732 705 L697 689 L694 665 Q631 676 594 667 L588 687 L550 701 L512 732",
                _ => "L780 730 L743 701 L683 684 L682 665 Q634 676 601 667 L599 684 L560 692 L518 728"
            };
            string top = n switch
            {
                1 => "M500 707 Q506 685 537 653 Q636 677 724 646 Q767 669 776 700",
                2 => "M538 706 L587 683 L590 659 L696 658 L702 684 L742 703",
                _ => "M544 696 L597 679 L600 659 L682 658 L688 680 L741 699"
            };
            Head = new(img, "M100 0 H470 V92 L536 95 Q542 100 563 86 Q598 94 616 78 L690 76 V69 H1100 V741 H840 " + hairBase + " H100 Z");
            Tuft = new(img, "M480 0 H810 V69 H649 L615 79 Q600 93 562 95 L531 99 H480 Z");
            if (n == 0)
            {
                Left = new(550, 729);
                Right = new(741, 754);
                ArmL = new(img, "M540 706 L558 703 Q551 761 558 815 L539 849 L517 881 L486 923 L461 949 L438 992 H320 V744 L486 747Z");
                ArmR = new(img, "M730 740 L766 727 L849 789 L906 937 L887 989 H814 L799 957 L775 911 L748 873 L728 839 Q727 806 730 740Z");
                LegL = new(img, "M499 959 L628 975 L634 1010 L633 1254 H386 V1004 L498 1003Z");
                LegR = new(img, "M644 974 L770 957 V1003 H880 V1254 H634 V1010Z");
                Body = new(img, top + " L771 732 L740 748 L732 845 L737 868 L751 900 L790 974 L782 1000 L747 984 L725 992 L683 987 L647 994 L621 998 L575 989 L561 994 L516 985 L475 1003 L455 960 L488 940 L508 895 L537 849 L546 831 L547 746 L531 720Z");
            }
            else if (n == 1)
            {
                Left = new(519, 745);
                Right = new(758, 749);
                ArmL = new(img, "M496 722 L536 735 Q530 808 541 836 Q518 875 478 919 L446 969 L434 991 H335 V804 L460 750 Z");
                ArmR = new(img, "M723 731 L766 720 L908 815 V1000 H814 L796 946 L781 922 L771 892 L742 796Z");
                LegL = new(img, "M478 964 L625 970 V1254 H385 V1001 L477 992Z");
                LegR = new(img, "M636 978 L689 979 L691 1007 L702 1056 L767 1056 L855 1110 V1254 H626 V1000Z");
                Body = new(img, top + " L770 737 L733 739 L767 846 L798 1056 L702 1059 L689 998 Q556 1003 475 982 L469 964 L480 924 L530 841 L524 755 L498 721Z");
            }
            else
            {
                Left = new(550, 731);
                Right = new(733, 730);
                ArmL = new(img, "M532 702 L553 702 L554 822 L538 858 L509 891 L493 906 L477 914 L455 939 L443 962 H323 V740 L495 748 Z");
                ArmR = new(img, "M724 700 L743 709 L900 803 V969 H828 L801 944 L783 913 L743 880 L714 815Z");
                LegL = new(img, "M476 1140 L552 1153 L546 1175 L568 1216 V1254 H382 V1157 H473Z");
                LegR = new(img, "M688 1151 L760 1141 L761 1158 H820 V1254 H658 V1192 L689 1170Z");
                Body = new(img, top + " L727 727 L720 809 L730 857 L750 885 L790 947 L914 1107 Q837 1155 639 1166 Q476 1161 346 1119 L458 955 L495 904 L522 878 L549 842 L547 724 L535 708Z");
            }
        }
    }
    internal sealed class WalkModel
    {
        public readonly Joint Body, Front, Rear;
        public readonly Point Offset, FrontAnkle, RearAnkle;
        public readonly Point[] FrontSole, RearSole;
        public readonly double Floor;
        public WalkModel(int n)
        {
            var img = Texture("Turn");
            var cell = Boxes[3][n * 3];
            Offset = new(cell.Left - 3, cell.Top - 3);
            Floor = cell.Bottom;
            if (n == 0)
            {
                Body = new(img, "M100,0 H365 V318 H258 L255 311 L249 317 L244 316 L241 321 L237 319 L235 326 L232 324 L227 326 L222 323 L220 325 L211 320 L208 322 L205 318 L197 318 L196 315 L188 314 L183 310 L174 311 H100Z");
                Front = new(img, "M103 325 H154 L163 338 L174 344 L196 356 L219 359 L199 413 H100Z");
                Rear = new(img, "M230 357 L243 353 L260 344 L266 338 L305 341 V413 H218 V370Z");
                FrontAnkle = new(178, 350);
                RearAnkle = new(253, 350);
                FrontSole = new Point[] { new(112, 379), new(125, 388), new(146, 399), new(166, 407), new(172, 404) };
                RearSole = new Point[] { new(230, 403), new(242, 408), new(255, 407), new(294, 392) };
            }
            else if (n == 1)
            {
                Body = new(img, "M100 418 H363 V740 H267 L260 748 L256 744 L257 754 L247 759 L233 761 L213 764 L211 749 L186 741 L166 733 L170 724 L164 720 L159 724 H100Z");
                Front = new(img, "M100 743 H150 L161 759 L181 769 L194 779 L205 782 L193 833 H100Z");
                Rear = new(img, "M212 788 L228 781 L240 774 L257 765 L274 755 L284 754 L310 833 H217Z");
                FrontAnkle = new(169, 769);
                RearAnkle = new(251, 769);
                FrontSole = new Point[] { new(109, 795), new(128, 810), new(147, 820), new(156, 825), new(164, 817) };
                RearSole = new Point[] { new(233, 823), new(244, 828), new(258, 826), new(292, 815) };
            }
            else
            {
                Body = new(img, "M100 836 H360 V1198 L289 1201 L276 1204 Q255 1215 219 1220 Q173 1220 138 1202 L120 1195 L104 1196Z");
                Front = new(img, "M103 1207 L121 1206 L131 1210 L137 1205 L166 1216 L167 1253 H103Z");
                Rear = new(img, "M236 1226 L256 1213 L280 1202 L309 1253 H223Z");
                FrontAnkle = new(151, 1212);
                RearAnkle = new(268, 1213);
                FrontSole = new Point[] { new(107, 1220), new(120, 1229), new(147, 1243), new(154, 1243) };
                RearSole = new Point[] { new(237, 1240), new(247, 1245), new(263, 1243), new(291, 1229) };
            }
        }
    }
    static readonly WalkModel?[] walk = new WalkModel?[3];
    internal static WalkModel Steps(int skin) => walk[skin] ??= new WalkModel(skin);
    static readonly Model?[] models = new Model?[3];
    internal static Model Doll(int skin) => models[skin] ??= new Model(skin);
    static readonly BitmapSource?[] cards = new BitmapSource?[3];
    // The closet and avatar are flat portraits and need no skeletal rig.
    internal static BitmapSource Card(int suit)
    {
        if (cards[suit] is BitmapSource ready)
            return ready;
        var uri = new Uri("pack://application:,,,/Assets/Doll/" + DefaultTex[suit] + ".png");
        using var stream = Application.GetResourceStream(uri).Stream;
        var thumb = new BitmapImage();
        thumb.BeginInit();
        thumb.StreamSource = stream;
        thumb.CacheOption = BitmapCacheOption.OnLoad;
        thumb.DecodePixelWidth = 480;
        thumb.EndInit();
        thumb.Freeze();
        return cards[suit] = thumb;
    }
    internal static void KeepCurrent(int suit)
    {
        for (int n = 0; n < 3; n++)
        {
            if (n == suit)
                continue;
            models[n] = null;
            walk[n] = null;
            textures.Remove(ActionTex[n]);
            for (int j = 0; j <= Sad; j++)
                atlas.Remove((n, j));
        }
    }
}
