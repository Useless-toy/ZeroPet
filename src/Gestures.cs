namespace ZeroPet;

public partial class Art
{
    // The action textures use an individual face pivot and a per-action baseline.
    // Arms holding items move with the occupied part of the pose.
    void Gesture(int key, bool mirror)
    {
        var img = Sprites.Get(pose.Suit, key);
        double w = img.PixelWidth, h = img.PixelHeight;
        double standHeight = key switch
        {
            Sprites.Sit => 274,
            Sprites.Pad or Sprites.Sleep => 266,
            Sprites.Read => 273,
            Sprites.Lift => 298,
            Sprites.Cheer => 306,
            _ => 314
        };
        double k = standHeight / h;
        double pulse = Sin(2.65 * t), rhythm = Sin(7.6 * e);
        double lift = a switch
        {
            Act.Wave or Act.Wink => -3.6 * Abs(Sin(e * 4.9)),
            Act.Hug => -2.8 * Sin(5 * e),
            Act.Pat => 3.4 * Sin(e * 5.8),
            Act.Lift => 4 * Sin(e * 5.3),
            Act.Eat => -2.7 * Sin(e * 7.2),
            _ => 0
        };
        double angle = a switch
        {
            Act.Dance => rhythm * 2,
            Act.Wave => -3.1 + 2.1 * Sin(e * 6.3),
            Act.Wink => -6 + 2 * Sin(e * 5),
            Act.Pat => -3.9 * Sin(e * 4.5),
            Act.Hug => 1.9 * Sin(e * 3),
            Act.Sad => 1.5 * Sin(e * 3.6),
            Act.Game => 1.2 * Sin(e * 10),
            Act.Shock => Sin(29 * e) * 2,
            Act.Sit => pose.X * 2 + Sin(t * 1.5),
            _ => 0
        };
        Move(160, 337 + lift);
        Tilt(angle, 0, -95);
        if (mirror)
            Size(-1, 1);
        Size(k, k);
        Move(-w / 2, -h);
        if (a == Act.Walk)
        {
            Stride();
            Pop(4 + (mirror ? 1 : 0));
            return;
        }
        var bounds = new Rect(0, 0, w, h);
        // The pivot is below the hands and props. Keep the two palms
        // and the held object on the same bone.
        double neck = h * (key switch
        {
            Sprites.Hug => .706,
            Sprites.Pat => .68,
            Sprites.Eat or Sprites.Drink or Sprites.Star or Sprites.Sad => .684,
            Sprites.Lift => .67,
            _ => .63
        });
        bool onePiece = key is Sprites.Read or Sprites.Sleep or Sprites.Pad or Sprites.Sit or Sprites.Wave or Sprites.Cheer;
        double tilt = a switch
        {
            Act.Read or Act.Focus => Sin(e * 2.7) * 1.8,
            Act.Sleep or Act.Yawn => Sin(t * 1.85) * 1.25,
            Act.Pat => Sin(e * 6.2) * 2.25,
            Act.Sad => Sin(t * 3.4) * 2,
            Act.Star => -2 + 1.8 * Sin(e * 2),
            Act.Tea => Sin(e * 3.3) * 2.1,
            Act.Eat => 1.7 * Sin(e * 7),
            Act.Wave => 1.8 * Sin(e * 8.8),
            Act.Sit => 2 * pose.X,
            _ => .8 * pulse
        };
        double bob = a switch
        {
            Act.Sleep or Act.Yawn => -2 * Cos(t * 1.85),
            Act.Eat => 3.5 * Sin(e * 7.2),
            Act.Tea => 3.1 * Sin(e * 3.3),
            Act.Pat => 3 * Sin(e * 6),
            Act.Hug => -1.8 * Sin(e * 5),
            Act.Game => -1.5 * Abs(Sin(e * 6.4)),
            _ => -1.55 * pulse
        };
        double cx = w / 2;
        if (key == Sprites.Cheer)
            cx += 5;
        if (a == Act.Spin)
        {
            tilt = 0;
            bob = 0;
        }
        if (key == Sprites.Back || key == Sprites.Side)
        {
            d.DrawImage(img, bounds);
            Pop(4 + (mirror ? 1 : 0));
            return;
        }
        if (onePiece)
        {
            Move(0, bob * .48);
            Tilt(tilt * .77, cx, h * .73);
            d.DrawImage(img, bounds);
            if (key == Sprites.Wave)
                GreetingHand(img);
        }
        else
        {
            d.PushClip(new RectangleGeometry(new Rect(0, neck - 5, w, h - neck + 5)));
            d.DrawImage(img, bounds);
            Pop();
            Move(0, bob * .71);
            Tilt(tilt * .88, cx, neck - 2);
            d.PushClip(new RectangleGeometry(new Rect(0, 0, w, neck + 2)));
            d.DrawImage(img, bounds);
            Pop();
        }
        double eyeY = h * (key switch
        {
            Sprites.Read => .487,
            Sprites.Sleep => .499,
            Sprites.Pad => .48,
            Sprites.Sit => .424,
            Sprites.Cheer => .374,
            Sprites.Sad => .405,
            Sprites.Lift => .377,
            Sprites.Wave => .379,
            Sprites.Hug => .377,
            Sprites.Pat => .393,
            Sprites.Star or Sprites.Drink => .372,
            _ => .382
        });
        double ax = cx + (key switch
        {
            Sprites.Wave => 7,
            Sprites.Sleep => 12,
            Sprites.Cheer => 8,
            _ => 3
        });
        double angleEyes = key switch
        {
            Sprites.Sleep => -19,
            Sprites.Wave => 2,
            Sprites.Lift => -3,
            Sprites.Sad => 2,
            Sprites.Cheer => -10,
            _ => -5
        };
        Accessory(ax, eyeY, angleEyes, w / 833d, pose.Accessory);
        if (key is Sprites.Hug or Sprites.Star or Sprites.Drink or Sprites.Sit or Sprites.Read)
        {
            double alpha = .21 + .48 * (.5 + .5 * Sin(t * 4.5));
            Fade(alpha);
            Star(ax - 36, eyeY, 3, "FFFFFF", null, t * 28);
            Star(ax + 35, eyeY - 5, 3, "FFFFFF", null, -t * 28);
            Pop();
        }
        if (key == Sprites.Sleep || key == Sprites.Sad)
        {
            Fade(.5 + .3 * pulse);
            O(ax, eyeY + 21, 4, 3, key == Sprites.Sleep ? "97FF9CAA" : "4DFFA4BA");
            Pop();
        }
        if (key == Sprites.Drink)
        {
            for (int i = 0; i < 2; i++)
            {
                double f = (e * .78 + i * .48) % 1;
                Move(cx - 10 + i * 18 + 2 * Sin(6 * f), h * .494 - 21 * f);
                Fade(.64 * Sin(f * PI));
                L("M0,1 Q6,-4 1,-11 Q-5,-15 1,-21", "FFFFFF", 3);
                Pop(2);
            }
        }
        else if (key == Sprites.Star)
        {
            Move(cx + 6, h * .546);
            Fade(.42 + .25 * Sin(e * 5.8));
            O(0, 0, 55, 55, "~FFFFF8A5/7AFFF4A3/00FFDD44");
            Star(0, 0, 22 + 6 * Sin(e * 4.7), "FFFFFF");
            Pop(2);
        }
        else if (key == Sprites.Hug)
        {
            double f = (e * 1.2) % 1;
            Move(cx + 6, h * .592);
            Fade(.49 * Sin(f * PI));
            O(0, 0, 44, 41, "~FFFFCCD9/7BFFC1CD/00FFCCE8");
            Star(-27, -20, 6 + 4 * Sin(f * PI), "FFFFFF", null, 20 * f);
            Pop(2);
        }
        else if (key == Sprites.Pad)
        {
            Fade(.5 + .4 * Sin(e * 11));
            O(cx + 42, h * .694, 4, 4, "7AFFFF");
            Pop();
        }
        Pop(2);
        Pop(4 + (mirror ? 1 : 0));
    }


    void Stride()
    {
        // Both ankles are tracked independently. The stance foot stays on the
        // ground as its toe rolls forward. Only the opposite foot leaves it.
        var rig = Sprites.Steps(pose.Suit);
        Move(-rig.Offset.X, -rig.Offset.Y);
        double phase = e * 9, osc = Cos(phase), swing = Sin(phase);
        double bob = -4 * Pow(swing, 2);
        void Shoe(bool near)
        {
            var pin = near ? rig.FrontAnkle : rig.RearAnkle;
            var bottom = near ? rig.FrontSole : rig.RearSole;
            double distance = near ? -osc : osc;
            double flying = Max(0, near ? -swing : swing);
            double rotation = (near ? -26 : 15) - distance * (plum ? 11 : 15) + 5 * Sin(phase * 2);
            double r = rotation * PI / 180;
            double x = 210 + (near ? -3 : 3) + (plum ? 48 : winter ? 32 : 37) * distance;
            double lowest = bottom.Max(v => (v.X - pin.X) * Sin(r) + (v.Y - pin.Y) * Cos(r));
            double y = rig.Floor - lowest - flying * (plum ? 12 : 16);
            // A short upper leg bridges the moving cuff to a point under the
            // shorts, sweater or skirt. The hem is always drawn above this link.
            double hip = plum ? 1180 : winter ? 725 : 302, anchor = near ? 202 : 223;
            double length = Sqrt(Pow(x - anchor, 2) + Pow(y - hip - bob, 2));
            Move(anchor, hip + bob);
            Tilt(Atan2(anchor - x, y - hip - bob) * 180 / PI);
            double size = plum ? 14 : winter ? 17.4 : 15.5;
            d.DrawRoundedRectangle(Ink(plum ? "!9A201B/CE433B/AC2723" : winter ? "!D2AA92/FFF3E6/DEC1AB" : near ? "!FABFB6/FFEAE2/FACCC3" : "!ECA59B/FED9D0/E9AFA7"),
                Stroke(plum ? "882329" : winter ? "AC7963" : "C48086", 1.3), new Rect(-size, -14, 2 * size, length + 24), size, size);
            if (winter)
                for (int j = -3; j <= 3; j++)
                    d.DrawLine(Stroke(j < 0 ? "6DB4846D" : "4DA57258", .85)!, new Point(j * 4.7, 6), new Point(j * 4.7, length + 4));
            Pop(2);
            Move(x, y);
            Tilt(rotation);
            Move(-pin.X, -pin.Y);
            (near ? rig.Front : rig.Rear).Draw(d);
            Pop(3);
        }
        Shoe(false);
        Shoe(true);
        Move(0, bob);
        Tilt(.95 * swing, 210, rig.Floor - 102);
        rig.Body.Draw(d);
        Pop(3);
        if (pose.Accessory == 1)
            Star(154, 84 + bob, 13, gold, line, 24);
        if (pose.Accessory == 2)
            Accessory(177, 168 + bob, 10, .31, 2);
        if (pose.Accessory == 3)
        {
            O(68, 160 + bob, 24, 29, "105772BB", "5B3A67", 3);
            L("M90,156 L130,144", "643E6F", 3);
        }
    }
}
