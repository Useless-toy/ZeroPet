namespace ZeroPet;

public partial class Art
{
    // Coordinates were measured at 5x scale in the hand registration proof.
    // A rotating palm ends precisely at the cuff. The hair under it stays put.
    static readonly (string Edge, double X, double Y)[] palms ={
        ("M148 250 L110 218 Q95 199 114 192 Q128 184 168 215 L139 168 Q130 153 146 144 Q158 138 174 152 L207 187 L193 142 Q188 120 205 117 Q220 111 229 128 L251 177 L266 202 L289 182 Q305 172 316 184 Q325 192 316 208 L302 228 L300 258 Q297 294 251 317 Q206 340 169 308 L155 292 L117 287 Q98 283 101 264 Q102 251 122 252 Z",233,310),
        ("M134 266 L101 242 Q84 227 98 211 Q111 198 158 229 L132 185 Q120 169 137 160 Q151 152 169 174 L197 202 L186 158 Q183 134 202 129 Q215 125 224 150 L257 221 Q278 188 303 196 Q328 204 310 232 L297 248 L297 277 Q294 302 263 326 Q234 346 210 348 Q183 350 148 309 L110 307 Q89 304 89 285 Q90 269 113 268 Z",235,333),
        ("M161 256 L118 228 Q104 213 120 203 Q134 195 181 222 L149 177 Q139 158 155 152 Q168 145 184 162 L211 193 L205 152 Q204 127 221 123 Q236 120 245 150 L272 211 Q292 174 311 183 Q332 191 320 216 L311 239 L309 273 Q302 303 263 326 Q231 348 199 330 L163 302 L127 295 Q100 291 105 271 Q107 258 128 257Z",247,320)
    };
    void GreetingHand(BitmapSource img)
    {
        var p = palms[pose.Suit];
        double swing = pose.Still ? 0 : Sin(10.5 * e) * 12.5 * (.65 + .35 * Cos(e * 2.4));
        if (Abs(swing) < .1)
            return;
        Move(10, 130);
        Size(.2, .2);
        d.PushClip(Path(p.Edge));
        P("M0 0 H490 V495 H0Z", "D5C6F7/988AC3/594877");
        P("M31 58 Q74 300 176 344 Q94 214 172 86 L157 27Z", "DACFF5/9F8ECC/9281BC");
        P("M110 90 Q139 205 308 251 Q235 194 209 123 L182 72Z", "EFE8FF/B6A7E2/9484BF");
        L("M109 60 Q146 214 328 265 M241 119 Q271 191 366 228", "78629E", 3.5);
        O(p.X, p.Y + 18, 76, 32, winter ? "F4E3CC" : plum ? "FEB960" : "352445");
        Pop();
        Tilt(swing, p.X, p.Y);
        d.PushClip(Path(p.Edge));
        d.DrawImage(img, new Rect(-50, -650, img.PixelWidth * 5, img.PixelHeight * 5));
        Pop(4);
    }
}
