using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 貼ったテープの見た目を、素顔（ファンデーションより下）に描く。
    /// 肌色の半透明の細長い四角で、ふちが少し白っぽく光る。上からファンデーションを塗れば隠れる。
    /// </summary>
    public static class TapeVisual
    {
        public static readonly Color TapeColor = new Color(0.95f, 0.88f, 0.80f, 1f);
        public static readonly Color EdgeColor = new Color(1f, 0.97f, 0.93f, 1f);
        public const float TapeGloss = 0.85f; // テープのテカり（肌は 0.3 くらい）

        /// <summary>
        /// pixels（幅 w・高さ h）に、center を中心、向き dir（長い方の向き）で、長さ length・幅 width のテープを描く。
        /// 書き換えた範囲を返す
        /// </summary>
        public static PixelRect Draw(Color[] pixels, int w, int h, Vector2 center, Vector2 dir, float length, float width)
        {
            if (dir.sqrMagnitude < 1e-6f) dir = new Vector2(1f, 0f);
            dir.Normalize();
            Vector2 side = new Vector2(-dir.y, dir.x);
            float hl = length * 0.5f, hw = width * 0.5f;
            float reach = hl + hw;

            var rect = new PixelRect(
                Mathf.FloorToInt(center.x - reach), Mathf.FloorToInt(center.y - reach),
                Mathf.CeilToInt(center.x + reach) + 1, Mathf.CeilToInt(center.y + reach) + 1).ClampTo(w, h);
            if (rect.IsEmpty) return rect;

            for (int y = rect.yMin; y < rect.yMax; y++)
            {
                for (int x = rect.xMin; x < rect.xMax; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                    float a = Mathf.Abs(Vector2.Dot(p, dir)), b = Mathf.Abs(Vector2.Dot(p, side));
                    // 角を少し丸めた四角の、ふちからの距離（内側が正）
                    float inside = Mathf.Min(hl - a, hw - b);
                    if (inside < -0.5f) continue;
                    float coverage = Mathf.Clamp01(inside + 0.5f);
                    int i = y * w + x;
                    Color c = Color.Lerp(pixels[i], TapeColor, 0.6f * coverage);
                    if (inside < 2f) c = Color.Lerp(c, EdgeColor, 0.75f * coverage); // ふちが光る（太めにして見やすく）
                    c.a = Mathf.Lerp(pixels[i].a, TapeGloss, coverage); // テープはテカる（パウダーで抑えられる）
                    pixels[i] = c;
                }
            }
            return rect;
        }
    }
}
