using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 仮の頭（PlaceholderHead + PlaceholderImages.DrawHeadTexture）の、化粧品を塗れる場所と、カメラが寄る先。
    /// 位置は DrawFace の顔の座標（0〜1、左下が 0,0）で書いてある。
    /// 本物のモデルでは、FaceModel の Areas に、塗れる場所の画像と寄る先を設定する。
    /// </summary>
    public static class PlaceholderFaceAreas
    {
        static readonly float[] EyeX = { 0.37f, 0.63f };

        /// <summary>
        /// 塗れる場所の印（テクスチャと同じ並び。1 = 塗れる、0 = 塗れない、間は少しだけ乗る）。
        /// ふちは少しぼかして、境目で急に色が切れないようにする。
        /// </summary>
        public static float[] DrawAreaMask(PaintArea area, int size)
        {
            var mask = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    Vector3 p = PlaceholderHead.PointOnSphere(u, v);
                    float value;
                    if (p.z < 0f)
                    {
                        // 正面側：DrawFace の顔の座標に直して調べる
                        float fx = 0.5f + p.x * 0.30f;
                        float fy = 0.45f + p.y * 0.38f;
                        value = FaceAreaValue(area, fx, fy);
                    }
                    else
                    {
                        // 後ろ側：髪（塗れない）。首のあたりの肌だけ、肌の化粧品で塗れる
                        value = area == PaintArea.Skin && p.y <= -0.2f ? 1f : 0f;
                    }
                    mask[y * size + x] = value;
                }
            }
            return mask;
        }

        /// <summary>顔の座標 (fx, fy) が、その場所にどれだけ入っているか（0〜1）</summary>
        static float FaceAreaValue(PaintArea area, float fx, float fy)
        {
            switch (area)
            {
                case PaintArea.Skin:
                    // 髪（顔の上のほう）以外。目は別の印（NoPaintMask）で塗れない
                    return Mathf.Clamp01((0.755f - fy) / 0.01f);
                case PaintArea.Brows:
                    return Max(Soft(fx, fy, EyeX[0], 0.612f, 0.095f, 0.042f), Soft(fx, fy, EyeX[1], 0.612f, 0.095f, 0.042f));
                case PaintArea.Eyelids:
                    return Max(Soft(fx, fy, EyeX[0], 0.556f, 0.100f, 0.055f), Soft(fx, fy, EyeX[1], 0.556f, 0.100f, 0.055f));
                case PaintArea.EyeLine:
                    return Max(Soft(fx, fy, EyeX[0], 0.540f, 0.085f, 0.045f), Soft(fx, fy, EyeX[1], 0.540f, 0.085f, 0.045f));
                case PaintArea.Cheeks:
                    return Max(Soft(fx, fy, 0.33f, 0.36f, 0.11f, 0.085f), Soft(fx, fy, 0.67f, 0.36f, 0.11f, 0.085f));
                case PaintArea.Lips:
                    return Soft(fx, fy, 0.50f, 0.25f, 0.115f, 0.045f);
                default:
                    return 1f;
            }
        }

        /// <summary>楕円の内側で 1、ふちの外側 10% でなめらかに 0 になる</summary>
        static float Soft(float fx, float fy, float cx, float cy, float rx, float ry)
        {
            float dx = (fx - cx) / rx, dy = (fy - cy) / ry;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            return Mathf.Clamp01((1.1f - d) / 0.1f);
        }

        static float Max(float a, float b) => a > b ? a : b;

        /// <summary>
        /// カメラが寄る先（頭のモデルの中の位置）と、寄る強さ（何倍に大きく見せるか）。
        /// 肌全体の化粧品は寄らない（false）。
        /// </summary>
        public static bool TryGetFocus(PaintArea area, out Vector3 localPoint, out float zoom)
        {
            float fx, fy;
            switch (area)
            {
                case PaintArea.Brows: fx = 0.5f; fy = 0.60f; zoom = 2.2f; break;
                case PaintArea.Eyelids: fx = 0.5f; fy = 0.56f; zoom = 2.4f; break;
                case PaintArea.EyeLine: fx = 0.5f; fy = 0.54f; zoom = 2.7f; break;
                case PaintArea.Cheeks: fx = 0.5f; fy = 0.38f; zoom = 1.6f; break;
                case PaintArea.Lips: fx = 0.5f; fy = 0.25f; zoom = 3.2f; break;
                default: localPoint = Vector3.zero; zoom = 1f; return false;
            }
            localPoint = LocalPointFromFace(fx, fy);
            return true;
        }

        /// <summary>顔の座標 → 仮の頭（半径 1 の球）の表面の点</summary>
        public static Vector3 LocalPointFromFace(float fx, float fy)
        {
            float x = (fx - 0.5f) / 0.30f;
            float y = (fy - 0.45f) / 0.38f;
            float z = -Mathf.Sqrt(Mathf.Max(0f, 1f - x * x - y * y));
            return new Vector3(x, y, z);
        }
    }
}
