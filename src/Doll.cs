namespace ZeroPet;

public partial class Art
{
    // All illustrations share a single 320 x 360 stage, grounded at (160,337).
    public void Draw(Pose p, bool shadow = true)
    {
        pose = p;
        double phase = e * 7.6;
        bool seated = a is Act.Sit or Act.Sleep or Act.Game or Act.Focus or Act.Read;
        double jump = a switch
        {
            Act.Cheer or Act.Dance => 15 * Abs(Sin(phase)),
            Act.Jump => 17 * Abs(Sin(PI * e / .55)),
            Act.Walk => 0,
            Act.Spin => 15 * Abs(Sin(6 * e)),
            Act.Shock => 7 * Abs(Sin(e * 12) * Exp(-e)),
            _ => 0
        };
        if (shadow && a != Act.Lift)
            O(160, 338, (seated ? 84 : 70) - jump * .38, 11, "~63454172/39454172/00454172");
        double dx = a == Act.Dance ? Sin(phase) * 9 : a == Act.Shock ? Cos(e * 32) * 2 : 0;
        double move = a == Act.Lift ? Clamp(p.Speed / 150, -8, 8) : a == Act.Dance ? Sin(phase) * 4.2 : 0;
        Move(dx, -jump);
        Tilt(move, 160, a == Act.Lift ? 118 : 300);
        var sprite = a switch
        {
            Act.Wave => Sprites.Wave,
            Act.Pat => Sprites.Pat,
            Act.Hug => Sprites.Hug,
            Act.Read or Act.Focus => Sprites.Read,
            Act.Sleep => Sprites.Sleep,
            Act.Eat => Sprites.Eat,
            Act.Tea => Sprites.Drink,
            Act.Star => Sprites.Star,
            Act.Game => Sprites.Pad,
            Act.Sit => Sprites.Sit,
            Act.Shock or Act.Lift => Sprites.Lift,
            Act.Cheer or Act.Dance => Sprites.Cheer,
            Act.Sad => Sprites.Sad,
            Act.Walk => Sprites.Side,
            _ => -1
        };
        bool mirror = a == Act.Walk && p.Direction > 0;
        if (a == Act.Spin)
        {
            // Quarter turns use the side and back drawings, keeping a round silhouette.
            int quadrant = (int)Floor(e * 6 / (PI / 2) + .5) % 4;
            sprite = quadrant switch
            {
                1 or 3 => Sprites.Side,
                2 => Sprites.Back,
                _ => -1
            };
            mirror = quadrant == 3;
            Tilt(Sin(e * 6) * 5, 160, 285);
        }
        if (a == Act.Dance)
            mirror = Cos(phase) < 0;
        if (sprite < 0)
            Stand();
        else
            Gesture(sprite, mirror);
        if (a == Act.Spin)
            Pop();
        Pop(2);
        if (a != Act.Walk)
            Particles(seated ? 35 : 0);
    }
    public void Card(int suit, int accessory, bool shadow = true)
    {
        if (shadow)
            O(160, 338, 70, 11, "~63454172/39454172/00454172");
        Move(160, 337);
        Size(.251, .251);
        Move(-632, -1250);
        d.DrawImage(Sprites.Card(suit), new Rect(0, 0, 1254, 1254));
        Accessory(633, 516, -5, 1, accessory);
        Pop(3);
    }
    void Stand()
    {
        // Local joint positions are measured on the approved 1254px master.
        double wave = Sin(t * 2.45);
        double dx = pose.X * 5, dy = 2.6 * wave;
        var q = Sprites.Doll(pose.Suit);
        Move(160, 337);
        Size(.251, .251);
        Move(-632, -1250);
        double leap = a == Act.Jump ? Abs(Sin(PI * e / .55)) : 0;
        double flop = a == Act.Sprout ? Sin(e * 17) * Exp(-1.85 * e) : 0;
        double angle = 3.4 * flop + (a == Act.Think ? -6 : a == Act.Wink ? -5.5 + 2 * Sin(5 * e) : a == Act.Yawn ? 4 * Sin(2.4 * e) : 0) + pose.X * 1.85 + Sin(t * 1.43) * .93;
        double lift = a == Act.Jump ? leap * (plum ? 9 : winter ? 12 : 16) : 0;
        double height = plum ? 1153 : 986, leftHip = plum ? 516 : 553, rightHip = plum ? 722 : 708;
        Tilt(lift, leftHip, height);
        q.LegL.Draw(d, screen);
        Pop();
        Tilt(-lift, rightHip, height);
        q.LegR.Draw(d, screen);
        Pop();
        Move(0, dy);
        // Overlap behind the collar and the sleeves keeps the joins covered while swaying.
        string fill = winter ? "EBD7C7" : plum ? "AE251E" : "252237";
        O(566, 744, plum ? 22 : 34, 35, fill);
        O(700, 749, plum ? 21 : 36, 36, fill);
        O(635, 669, winter ? 97 : 39, 28, winter ? "E4B6A5" : plum ? "A62A2F" : "423044");
        double arm = (a == Act.Jump ? leap * (winter ? 27 : plum ? 33 : 38) : 0) + wave * 1.18;
        Tilt(arm, q.Left.X, q.Left.Y);
        q.ArmL.Draw(d, screen);
        Pop();
        Tilt(-arm, q.Right.X, q.Right.Y);
        q.ArmR.Draw(d, screen);
        Pop();
        q.Body.Draw(d, screen);
        Move(dx, dy - 1 + pose.Y * 2.8);
        Tilt(angle, 634, 654);
        q.Head.Draw(d, screen);
        Tilt(Sin(t * 3.05) * 2.15 + pose.X * 1.4 + 19 * flop, 567, 93);
        q.Tuft.Draw(d, screen);
        Pop();
        double bt = t % 4.54, bt2 = t % 10.6;
        bool wink = a == Act.Wink;
        bool blink = !pose.Still && ((bt > 3.91 && bt < 4.055) || (bt2 > 6.3 && bt2 < 6.41));
        bool closed = a == Act.Yawn || (a == Act.Sprout && e < .86) || (!wink && blink);
        if (!closed)
            Look();
        if (closed)
            Sprites.Expression.Left.Draw(d, screen);
        if (closed || wink)
            Sprites.Expression.Right.Draw(d, screen);
        if (a is Act.Yawn or Act.Think)
        {
            P("M601 572 Q652 561 698 570 L696 631 Q652 646 602 633Z", "FFE8E0/FFE9E3/FFEAE6");
            if (a == Act.Think)
                L("M627 602 Q645 596 658 604", "873444", 5);
            else
                O(646, 603, 13 + 3 * Sin(e * 2.2), 17 + 6 * Sin(e * 2.2), "892D47/F67B86/FFABB1", "97363D", 3);
        }
        else if ((closed && a != Act.Sprout) || (!pose.Still && pose.Talk > 0 && Sin(t * 15) < .28))
            Sprites.Expression.Smile.Draw(d, screen);
        Accessory(633, 516, -5, 1, pose.Accessory);
        Pop(6);
    }
    void Look()
    {
        double x = pose.X * 9.6, y = pose.Y * 5.4;
        if (Abs(x) + Abs(y) > .1)
        {
            foreach (string eye in new[]{
                "M453 503 C470 480 491 474 518 479 Q565 486 572 525 Q575 552 557 560 L487 569 C458 562 439 524 453 503Z",
                "M701 498 Q712 451 755 451 Q793 445 807 462 Q833 504 785 535 L725 543 Q696 538 701 498Z"
            })
            {
                d.PushClip(Path(eye));
                P(eye, "99839F/F5F2FF/FFFBFD");
                Move(x, y);
                Sprites.Doll(pose.Suit).Eyes.Draw(d, screen);
                Pop(2);
            }
        }
        // Diffraction glints move separately from the pupil and the head.
        double f = Sin(t * 2.8) * .5 + .5;
        Fade(.22 + .58 * f);
        Star(501 + x, 542 + y, 6 + 5 * f, "FFFFFF", null, t * 32);
        Star(765 + x, 517 + y, 6 + 5 * f, "FFFFFF", null, t * 32);
        Pop();
    }
    // Accessories are attached in face coordinates, so they track tilts and jumps.
    void Accessory(double x, double y, double degrees, double scale, int kind)
    {
        if (kind == 0)
            return;
        Move(x, y);
        Tilt(degrees);
        Size(scale, scale);
        switch (kind)
        {
            case 1:
                Tilt(-14, -251, -175);
                L("M-292 -184 L-216 -163 M-287 -164 L-221 -143", "665C96", 12);
                L("M-292 -188 L-216 -167 M-287 -168 L-221 -147", "FFF1B2", 5);
                Star(-260, -176, 48, "FFFFCB/FFCA59/E78945", "A15B48");
                Star(-216, -146, 26, "D7FFFF/60AFFD/5455C7", "504482");
                Pop();
                break;
            case 2:
                Tilt(-14, -190, -370);
                P("M-282,-382 L-303,-475 L-243,-433 L-208,-520 L-165,-439 L-105,-469 L-127,-366 Q-196,-391 -282,-382Z", gold, "884752", 6);
                L("M-274,-394 Q-194,-403 -131,-380", "FFF4BB", 10);
                O(-207, -431, 20, 24, "FFA6DC/D02E6C", "FFF7B2", 6);
                O(-213, -441, 6, 7, "FFFFFF");
                O(-303, -475, 10, 10, gold, line, 3);
                O(-208, -520, 10, 10, gold, line, 3);
                O(-105, -469, 10, 10, gold, line, 3);
                Pop();
                break;
            case 3:
                foreach (int sign in new[] { -1, 1 })
                {
                    O(sign * 118, 3, 94, 85, "124572BB/00FFFFFF/1BD0EFFF", "5B3A67", 10);
                    O(sign * 118, 3, 89, 80, null, "D1B7D8", 3);
                }
                L("M-25,-7 Q0,-25 25,-7 M-212,-15 L-240,-25 M213,-12 L236,-22", "553458", 10);
                L("M-187,-31 Q-169,-59 -142,-65 M53,-38 Q75,-65 107,-67", "B9FFFFFF", 9);
                break;
        }
        Pop(3);
    }
}
