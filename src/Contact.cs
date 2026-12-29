namespace ZeroPet;

internal enum Target
{
    None, Tuft, Palm, Heart, Bread, Cup, Star, Book, Pad
}

// Coordinates are in the logical drawing stage. They stay fixed when the
// desktop DPI, pet zoom, speech bubble or monitor positions change.
internal static class Contact
{
    internal static Target Resolve(Act act, Point pointer, double width, double height) =>
        width > 0 && height > 0 ? At(act, pointer.X * Art.W / width, pointer.Y * Art.H / height) : Target.None;
    internal static Target At(Act act, double x, double y)
    {
        bool Near(double u, double v, double rx, double ry) =>
            Pow((x - u) / rx, 2) + Pow((y - v) / ry, 2) <= 1;
        return act switch
        {
            Act.Idle or Act.Think or Act.Wink or Act.Sprout or Act.Yawn when Near(159, 39, 37, 22) => Target.Tuft,
            Act.Wave when Near(90, 168, 31, 32) => Target.Palm,
            Act.Hug when Near(162, 206, 44, 38) => Target.Heart,
            Act.Eat when Near(161, 184, 33, 29) => Target.Bread,
            Act.Tea when Near(161, 202, 30, 27) => Target.Cup,
            Act.Star when Near(162, 193, 29, 28) => Target.Star,
            Act.Read or Act.Focus when Near(161, 263, 52, 37) => Target.Book,
            Act.Game when Near(161, 254, 52, 33) => Target.Pad,
            _ => Target.None
        };
    }

    internal static void Tap(Companion buddy, Target hit)
    {
        var p = buddy.P;
        if (hit == Target.None)
            return;
        if (hit == Target.Pad)
        {
            buddy.Open(1);
            return;
        }
        if (hit == Target.Book && p.HasTimer)
        {
            buddy.Open(2);
            return;
        }
        if (buddy.Pet.Posture != Act.Idle)
            buddy.Pet.Rest(Act.Idle);
        p.Change(3, 0, 0, 1);
        switch (hit)
        {
            case Target.Tuft:
                buddy.React(Act.Sprout, Buddy.Pick("啵！又弹回来了。", "这里是我的信号天线！", "呀，呆毛要打结啦。"), 1.85);
                break;
            case Target.Palm:
                buddy.React(Act.Cheer, Buddy.Pick("啪！击掌成功。", "好耶，默契满分！", "击掌！今天也一起加油。"), 2.5);
                break;
            case Target.Heart:
                buddy.React(Act.Pat, Buddy.Pick("你的心意，我收到啦！", "好暖和。再送你一颗心。"), 2.7);
                break;
            case Target.Bread:
                buddy.React(Act.Wink, "掰一半给你。小心烫！", 2);
                break;
            case Target.Cup:
                buddy.React(Act.Cheer, "叮！干杯，记得补充水分哦。", 2);
                break;
            case Target.Star:
                buddy.React(Act.Spin, "收到愿望，送去海特洛的夜空！", 2.09);
                break;
            case Target.Book:
                buddy.React(Act.Think, Buddy.Pick("翻到这一页，写着你的名字哎。", "猜猜看，下一页会发生什么？"), 2.8);
                break;
        }
    }
}
