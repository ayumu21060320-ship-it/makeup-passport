using System;
using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 部位1つ分の設定：重み・マスク画像・マスク画像が無いときの仮の矩形。
    /// インスペクターで編集できる。
    /// </summary>
    [Serializable]
    public class RegionMaskEntry
    {
        public FaceRegion region;

        [Tooltip("総合点を出すときの重み。大きいほどこの部位の出来が合否に効く")]
        public float weight = 1f;

        [Tooltip("部位マスク画像（白い所がこの部位。大きさは自由。空なら下の矩形を使う）")]
        public Texture2D mask;

        [Tooltip("マスク画像が無いときに使う矩形。0〜1 の割合で、左下が (0,0)")]
        public Rect[] fallbackRects = new Rect[0];

        public RegionMaskEntry() { }

        public RegionMaskEntry(FaceRegion region, float weight, params Rect[] rects)
        {
            this.region = region;
            this.weight = weight;
            fallbackRects = rects;
        }
    }

    /// <summary>
    /// 全部位のマスクの組。判定用の小さな解像度（64x64 など）の重み配列に変換して使う。
    /// 審査官ごとに違う組を持たせれば「目しか見ない審査官」なども作れる（フェーズ2）。
    /// </summary>
    [Serializable]
    public class RegionMaskSet
    {
        public RegionMaskEntry[] entries = CreateDefaultEntries();

        /// <summary>
        /// 仮の矩形マスク。PlaceholderImages が描く仮の顔の位置に合わせてある。
        /// 本物の顔画像を使うときは、マスク画像を差し替えるか、ここの数値を直す。
        /// 髪はメイクでは変えられないので判定に入れない（入れたいときは FaceRegion.Hair の行を足す）。
        /// </summary>
        public static RegionMaskEntry[] CreateDefaultEntries()
        {
            return new[]
            {
                new RegionMaskEntry(FaceRegion.Eyes, 3f, new Rect(0.28f, 0.50f, 0.44f, 0.08f)),
                new RegionMaskEntry(FaceRegion.Brows, 1.5f,
                    new Rect(0.29f, 0.585f, 0.16f, 0.05f),   // 左の眉
                    new Rect(0.55f, 0.585f, 0.16f, 0.05f)),  // 右の眉
                new RegionMaskEntry(FaceRegion.Nose, 1.5f, new Rect(0.44f, 0.35f, 0.12f, 0.14f)),
                new RegionMaskEntry(FaceRegion.Mouth, 1.5f, new Rect(0.38f, 0.21f, 0.24f, 0.08f)),
                new RegionMaskEntry(FaceRegion.Contour, 2f,
                    new Rect(0.16f, 0.22f, 0.08f, 0.40f),   // 左のほほの線
                    new Rect(0.76f, 0.22f, 0.08f, 0.40f),   // 右のほほの線
                    new Rect(0.38f, 0.04f, 0.24f, 0.07f)),  // あご
                new RegionMaskEntry(FaceRegion.Skin, 2f,
                    new Rect(0.32f, 0.65f, 0.36f, 0.08f),   // おでこ
                    new Rect(0.25f, 0.28f, 0.14f, 0.16f),   // 左のほほ
                    new Rect(0.61f, 0.28f, 0.14f, 0.16f)),  // 右のほほ
            };
        }

        /// <summary>
        /// 1部位分のマスクを size x size の重み（0〜1）の配列にする。
        /// マスク画像があれば明るさ（白=1）を、無ければ矩形の内側を 1 にする。
        /// </summary>
        public static float[] BuildWeights(RegionMaskEntry entry, int size)
        {
            var weights = new float[size * size];

            if (entry.mask != null)
            {
                Color[] px = TextureUtil.ReadPixels(entry.mask, size, size);
                for (int i = 0; i < weights.Length; i++)
                {
                    Color c = px[i];
                    weights[i] = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) * c.a;
                }
                return weights;
            }

            foreach (var r in entry.fallbackRects)
            {
                int x0 = Mathf.Clamp(Mathf.RoundToInt(r.xMin * size), 0, size);
                int x1 = Mathf.Clamp(Mathf.RoundToInt(r.xMax * size), 0, size);
                int y0 = Mathf.Clamp(Mathf.RoundToInt(r.yMin * size), 0, size);
                int y1 = Mathf.Clamp(Mathf.RoundToInt(r.yMax * size), 0, size);
                for (int y = y0; y < y1; y++)
                    for (int x = x0; x < x1; x++)
                        weights[y * size + x] = 1f;
            }
            return weights;
        }
    }
}
