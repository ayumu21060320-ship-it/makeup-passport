using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 素顔・パスポート写真の画像が用意されていないときに使う、仮の顔画像をコードで描く。
    /// 単色ではなく、楕円の顔・髪・眉・目・鼻・口を描く（部位ごとの判定を試せるように）。
    /// 部位の位置は RegionMaskSet.CreateDefaultEntries の仮の矩形と合わせてある。
    /// </summary>
    public static class PlaceholderImages
    {
        /// <summary>顔の色と形の違い</summary>
        public struct FaceLook
        {
            public Color background, skin, hair, brow, iris, lip;
            public float browThickness; // 眉の太さ（画像の高さに対する割合）
        }

        /// <summary>客（素顔）：色白・茶髪・細い眉・薄い唇</summary>
        public static FaceLook Customer => new FaceLook
        {
            background = new Color(0.80f, 0.84f, 0.88f),
            skin = new Color(0.96f, 0.84f, 0.74f),
            hair = new Color(0.45f, 0.30f, 0.18f),
            brow = new Color(0.50f, 0.36f, 0.25f),
            iris = new Color(0.45f, 0.32f, 0.20f),
            lip = new Color(0.88f, 0.66f, 0.62f),
            browThickness = 0.015f,
        };

        /// <summary>
        /// パスポート写真（お手本）：日焼けした肌・太い眉・赤い唇。
        /// 髪の色はメイクでは変えられないので、客と同じにする（判定にも入れない）。
        /// </summary>
        public static FaceLook Passport => new FaceLook
        {
            background = new Color(0.80f, 0.84f, 0.88f),
            skin = new Color(0.80f, 0.60f, 0.46f),
            hair = new Color(0.45f, 0.30f, 0.18f),
            brow = new Color(0.10f, 0.08f, 0.07f),
            iris = new Color(0.10f, 0.07f, 0.06f),
            lip = new Color(0.72f, 0.24f, 0.26f),
            browThickness = 0.035f,
        };

        /// <summary>size x size の顔画像を描いて Color[] で返す（左下が 0,0）</summary>
        public static Color[] DrawFace(int size, FaceLook look)
        {
            var px = new Color[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = look.background;

            Color shade = look.skin * 0.88f; shade.a = 1f;    // 鼻すじの影
            Color nostril = look.skin * 0.55f; nostril.a = 1f;

            // 座標はすべて 0〜1 の割合で指定する
            Ellipse(px, size, 0.50f, 0.45f, 0.30f, 0.38f, look.skin);          // 顔
            EllipseAbove(px, size, 0.50f, 0.66f, 0.36f, 0.30f, 0.76f, look.hair); // 髪（楕円の y>0.76 の部分）
            Box(px, size, 0.30f, 0.61f - look.browThickness * 0.5f, 0.14f, look.browThickness, look.brow); // 左眉
            Box(px, size, 0.56f, 0.61f - look.browThickness * 0.5f, 0.14f, look.browThickness, look.brow); // 右眉
            foreach (float ex in new[] { 0.37f, 0.63f })
            {
                Ellipse(px, size, ex, 0.54f, 0.07f, 0.03f, Color.white);       // 白目
                Ellipse(px, size, ex, 0.54f, 0.025f, 0.025f, look.iris);       // 黒目
            }
            Ellipse(px, size, 0.50f, 0.41f, 0.035f, 0.07f, shade);             // 鼻すじ
            Ellipse(px, size, 0.47f, 0.36f, 0.012f, 0.009f, nostril);          // 鼻の穴
            Ellipse(px, size, 0.53f, 0.36f, 0.012f, 0.009f, nostril);
            Ellipse(px, size, 0.50f, 0.25f, 0.10f, 0.03f, look.lip);           // 口
            return px;
        }

        /// <summary>
        /// 仮の頭（PlaceholderHead）に貼る、素顔のテクスチャを描く。
        /// 顔の正面は、DrawFace の顔の楕円を頭の正面にまっすぐ映した形にする。
        /// こうすると、正面から撮った審査の写真の中で、目・眉・口などが DrawFace と同じ位置に来る
        /// （部位マスクの仮の矩形がそのまま使える）。後頭部は髪、首のあたりは肌。
        /// </summary>
        public static Color[] DrawHeadTexture(int size, FaceLook look)
        {
            // 正面の絵（背景は肌の色にして、顔のふちに背景の色がにじまないようにする）
            const int faceSize = 1024;
            var faceLook = look;
            faceLook.background = look.skin;
            Color[] face = DrawFace(faceSize, faceLook);

            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    Vector3 p = PlaceholderHead.PointOnSphere(u, v);
                    Color c;
                    if (p.z < 0f)
                    {
                        // 正面側：球の上の (x, y) を、DrawFace の顔の楕円（中心 0.5,0.45・半径 0.30,0.38）に当てはめる
                        float fx = 0.5f + p.x * 0.30f;
                        float fy = 0.45f + p.y * 0.38f;
                        int ix = Mathf.Clamp(Mathf.FloorToInt(fx * faceSize), 0, faceSize - 1);
                        int iy = Mathf.Clamp(Mathf.FloorToInt(fy * faceSize), 0, faceSize - 1);
                        c = face[iy * faceSize + ix];
                    }
                    else
                    {
                        c = p.y > -0.2f ? look.hair : look.skin; // 後ろ側：髪（首の近くは肌）
                    }
                    px[y * size + x] = c;
                }
            }
            return px;
        }

        /// <summary>
        /// 仮の頭の「化粧が乗らない所」の印を作る（白目・黒目 = 1、それ以外 = 0）。
        /// DrawHeadTexture と同じ描き方で、目だけ白・ほかは黒の顔を描いて、その明るさを使う。
        /// </summary>
        public static float[] DrawHeadNoPaintMask(int size)
        {
            var black = Color.black;
            var look = new FaceLook
            {
                background = black, skin = black, hair = black, brow = black, lip = black,
                iris = Color.white, // 黒目も塗れない（白目は DrawFace で白く描かれる）
                browThickness = Customer.browThickness,
            };
            Color[] px = DrawHeadTexture(size, look);
            var mask = new float[px.Length];
            for (int i = 0; i < px.Length; i++) mask[i] = px[i].r;
            return mask;
        }

        /// <summary>楕円を塗る（ふちは1ピクセルぶん半透明にしてギザギザを減らす）</summary>
        static void Ellipse(Color[] px, int size, float cx, float cy, float rx, float ry, Color color)
            => EllipseAbove(px, size, cx, cy, rx, ry, -1f, color);

        /// <summary>楕円のうち、y が minY より上の部分だけ塗る</summary>
        static void EllipseAbove(Color[] px, int size, float cx, float cy, float rx, float ry, float minY, Color color)
        {
            float pcx = cx * size, pcy = cy * size, prx = rx * size, pry = ry * size;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(pcx - prx - 1)), x1 = Mathf.Min(size, Mathf.CeilToInt(pcx + prx + 1));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(pcy - pry - 1)), y1 = Mathf.Min(size, Mathf.CeilToInt(pcy + pry + 1));
            y0 = Mathf.Max(y0, Mathf.CeilToInt(minY * size));
            float edge = Mathf.Min(prx, pry);

            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    float dx = (x + 0.5f - pcx) / prx, dy = (y + 0.5f - pcy) / pry;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float coverage = Mathf.Clamp01((1f - d) * edge + 0.5f); // ふちからの距離（ピクセル）
                    if (coverage <= 0f) continue;
                    int i = y * size + x;
                    px[i] = Color.Lerp(px[i], color, coverage);
                }
            }
        }

        static void Box(Color[] px, int size, float x, float y, float w, float h, Color color)
        {
            int x0 = Mathf.Clamp(Mathf.RoundToInt(x * size), 0, size), x1 = Mathf.Clamp(Mathf.RoundToInt((x + w) * size), 0, size);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(y * size), 0, size), y1 = Mathf.Clamp(Mathf.RoundToInt((y + h) * size), 0, size);
            for (int py = y0; py < y1; py++)
                for (int pxx = x0; pxx < x1; pxx++)
                    px[py * size + pxx] = color;
        }
    }
}
