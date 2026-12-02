using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// Lab 色空間の色。人の目で見た「色の違い」が、数値の距離とだいたい比例するようにした色の表し方。
    /// L = 明るさ（0〜100）、a = 緑↔赤、b = 青↔黄。
    /// 2色の差（ΔE）が 2〜3 ならほぼ見分けられない、10 を超えるとはっきり違う、くらいの目安。
    /// </summary>
    public struct LabColor
    {
        public float L, a, b;

        public LabColor(float L, float a, float b)
        {
            this.L = L; this.a = a; this.b = b;
        }

        /// <summary>画面の色（sRGB、0〜1）を Lab に変換する</summary>
        public static LabColor FromColor(Color c)
        {
            // 1) sRGB → 光の強さに比例する値（リニア）
            float r = ToLinear(c.r), g = ToLinear(c.g), bl = ToLinear(c.b);

            // 2) リニア RGB → XYZ（D65 白色点）
            float x = r * 0.4124f + g * 0.3576f + bl * 0.1805f;
            float y = r * 0.2126f + g * 0.7152f + bl * 0.0722f;
            float z = r * 0.0193f + g * 0.1192f + bl * 0.9505f;

            // 3) XYZ → Lab
            float fx = F(x / 0.95047f), fy = F(y / 1.00000f), fz = F(z / 1.08883f);
            return new LabColor(116f * fy - 16f, 500f * (fx - fy), 200f * (fy - fz));
        }

        /// <summary>2色の差 ΔE（CIE76 という一番簡単な式。単純な距離）</summary>
        public static float DeltaE(LabColor p, LabColor q)
        {
            float dL = p.L - q.L, da = p.a - q.a, db = p.b - q.b;
            return Mathf.Sqrt(dL * dL + da * da + db * db);
        }

        static float ToLinear(float v)
        {
            v = Mathf.Clamp01(v);
            return v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
        }

        static float F(float t)
        {
            const float e = 216f / 24389f;
            const float k = 24389f / 27f;
            return t > e ? Mathf.Pow(t, 1f / 3f) : (k * t + 16f) / 116f;
        }
    }
}
