using System.Collections.Generic;
using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// MakeHuman（hm08 の体）の肌テクスチャの中での、顔の部位の位置。
    /// MakeHuman のモデルは、顔の形を変えても肌テクスチャの並び（UV）は同じなので、どのモデルにも使える。
    ///
    /// 位置は「2048x2048 の肌テクスチャを画像として開いたときのピクセル（左上が 0,0）」で書いてある。
    /// 顔は横向きに置かれていて、頭のてっぺんが左（x が小さい方）、あごが右、顔の中心線は y = 1058。
    /// モデルから見て左の目・眉・ほほは y が小さい方（上）にある。
    /// 値は customer01（Young asian male）のメッシュの頂点と肌の画像から測った。
    /// </summary>
    public static class MakeHumanFaceLayout
    {
        public const float LayoutSize = 2048f;
        const float CenterY = 1058f; // 顔の中心線（ここで左右を折り返す）

        /// <summary>塗る範囲（頭の部分）。画像の座標で x 1280〜2048、y 336〜1840</summary>
        public static readonly Rect PaintCropImage = new Rect(1280f, 336f, 768f, 1504f);

        /// <summary>楕円1つ（画像の座標。rx は横＝顔の上下方向、ry は縦＝顔の左右方向の半径）</summary>
        public struct Ellipse
        {
            public float cx, cy, rx, ry;
            public Ellipse(float cx, float cy, float rx, float ry) { this.cx = cx; this.cy = cy; this.rx = rx; this.ry = ry; }
            /// <summary>顔の中心線で左右を折り返したもう片方</summary>
            public Ellipse Mirror => new Ellipse(cx, 2f * CenterY - cy, rx, ry);
        }

        static Ellipse[] Pair(Ellipse e) => new[] { e, e.Mirror };

        // ---------------- 化粧品を塗れる場所 ----------------

        /// <summary>化粧品ごとの塗れる場所（楕円の集まり）。肌全体（Skin）は null ＝塗る範囲全部</summary>
        public static Ellipse[] AreaShapes(PaintArea area)
        {
            switch (area)
            {
                case PaintArea.Lips: return new[] { new Ellipse(1868f, CenterY, 46f, 54f) };
                case PaintArea.Brows: return Pair(new Ellipse(1662f, 980f, 26f, 66f));
                case PaintArea.Eyelids: return Pair(new Ellipse(1700f, 978f, 32f, 70f));
                case PaintArea.EyeLine: return Pair(new Ellipse(1710f, 976f, 15f, 64f));
                case PaintArea.Cheeks: return Pair(new Ellipse(1805f, 935f, 40f, 58f));
                default: return null;
            }
        }

        /// <summary>カメラが寄る先（画像の座標）と寄る強さ。肌全体は寄らない</summary>
        public static bool TryGetFocusImage(PaintArea area, out Vector2 imagePoint, out float zoom)
        {
            switch (area)
            {
                case PaintArea.Brows: imagePoint = new Vector2(1662f, CenterY); zoom = 2.2f; return true;
                case PaintArea.Eyelids: imagePoint = new Vector2(1700f, CenterY); zoom = 2.4f; return true;
                case PaintArea.EyeLine: imagePoint = new Vector2(1710f, CenterY); zoom = 2.7f; return true;
                case PaintArea.Cheeks: imagePoint = new Vector2(1805f, CenterY); zoom = 1.6f; return true;
                case PaintArea.Lips: imagePoint = new Vector2(1868f, CenterY); zoom = 3.2f; return true;
                default: imagePoint = Vector2.zero; zoom = 1f; return false;
            }
        }

        // ---------------- 審査で比べる部位 ----------------

        /// <summary>審査で比べる部位の場所（楕円の集まり）と重み</summary>
        public static List<(FaceRegion region, float weight, Ellipse[] shapes)> JudgeRegions()
        {
            return new List<(FaceRegion, float, Ellipse[])>
            {
                (FaceRegion.Eyes, 3f, Pair(new Ellipse(1700f, 976f, 30f, 70f))),
                (FaceRegion.Brows, 1.5f, Pair(new Ellipse(1662f, 980f, 22f, 60f))),
                (FaceRegion.Nose, 1.5f, new[] { new Ellipse(1760f, CenterY, 45f, 28f) }),
                (FaceRegion.Mouth, 1.5f, new[] { new Ellipse(1868f, CenterY, 42f, 50f) }),
                (FaceRegion.Contour, 2f, Pair(new Ellipse(1855f, 880f, 70f, 30f))),
                (FaceRegion.Skin, 2f, new[]
                {
                    new Ellipse(1625f, CenterY, 30f, 90f),             // おでこ
                    new Ellipse(1805f, 935f, 40f, 58f),                // 左のほほ
                    new Ellipse(1805f, 2f * CenterY - 935f, 40f, 58f), // 右のほほ
                    new Ellipse(1945f, CenterY, 25f, 60f),             // あご
                }),
            };
        }

        /// <summary>
        /// 楕円の集まりを、塗る範囲（docWidth x docHeight。Unity のテクスチャと同じく左下が 0,0）の印にする。
        /// 内側は 1、ふちの外側 15% でなめらかに 0。textureSize は肌テクスチャの大きさ（2048 以外でも割合で合わせる）
        /// </summary>
        public static float[] Rasterize(Ellipse[] shapes, RectInt cropTexels, int textureSize)
        {
            int w = cropTexels.width, h = cropTexels.height;
            var mask = new float[w * h];
            float s = LayoutSize / textureSize; // テクセル → 画像の座標（2048 基準）
            for (int dy = 0; dy < h; dy++)
            {
                // Unity のテクスチャは下から数えるので、画像の座標（上から）に直す
                float iy = (textureSize - (cropTexels.y + dy + 0.5f)) * s;
                for (int dx = 0; dx < w; dx++)
                {
                    float ix = (cropTexels.x + dx + 0.5f) * s;
                    float v = 0f;
                    foreach (var e in shapes)
                    {
                        float ex = (ix - e.cx) / e.rx, ey = (iy - e.cy) / e.ry;
                        float d = Mathf.Sqrt(ex * ex + ey * ey);
                        v = Mathf.Max(v, Mathf.Clamp01((1.15f - d) / 0.15f));
                    }
                    mask[dy * w + dx] = v;
                }
            }
            return mask;
        }

        /// <summary>塗る範囲（テクセル。左下が 0,0）を、テクスチャの大きさに合わせて求める</summary>
        public static RectInt CropTexels(int textureSize)
        {
            float s = textureSize / LayoutSize;
            int x = Mathf.RoundToInt(PaintCropImage.xMin * s);
            int w = Mathf.Min(textureSize - x, Mathf.RoundToInt(PaintCropImage.width * s));
            int h = Mathf.RoundToInt(PaintCropImage.height * s);
            int y = Mathf.RoundToInt((LayoutSize - PaintCropImage.yMax) * s); // 画像の下端 → テクスチャの下からの位置
            return new RectInt(x, y, w, h);
        }

        /// <summary>
        /// 顔の「下」（あご側）の向きを、塗る範囲の中の向き（x, y。y は上向き）で返す。
        /// このレイアウトではあごは画像の右 = +x。水で化粧が流れる向きに使う
        /// </summary>
        public static Vector2 DownDirection => new Vector2(1f, 0f);
    }
}
