using System;
using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 円形ソフトブラシの「スタンプ（1点押し）」と、線の補間。
    ///
    /// マウスを速く動かすと、1フレームで何十ピクセルも飛ぶ。
    /// そこで、前回の位置から今回の位置までを一定の間隔（半径の 1/4）で区切り、
    /// その全部の点にスタンプを押す。こうすると線が途切れない。
    /// </summary>
    public class BrushStamper
    {
        /// <summary>スタンプの間隔 = 半径 × この値</summary>
        public const float SpacingRatio = 0.25f;

        Vector2 lastPosition;
        float distanceSinceLastDab; // 最後にスタンプを押してから進んだ距離

        /// <summary>押した瞬間。その場所に1回スタンプする。</summary>
        public void Begin(Vector2 position, Action<Vector2> stamp)
        {
            stamp(position);
            lastPosition = position;
            distanceSinceLastDab = 0f;
        }

        /// <summary>ドラッグ。前回の位置からここまで、spacing ごとにスタンプする。</summary>
        public void MoveTo(Vector2 position, float spacing, Action<Vector2> stamp)
        {
            spacing = Mathf.Max(0.5f, spacing);
            float distance = Vector2.Distance(lastPosition, position);
            if (distance < 0.0001f) return;

            // 次のスタンプは、線分の始めから (spacing - すでに進んだ距離) の所
            float next = spacing - distanceSinceLastDab;
            while (next <= distance)
            {
                stamp(Vector2.Lerp(lastPosition, position, next / distance));
                next += spacing;
            }
            distanceSinceLastDab = distance - (next - spacing);
            lastPosition = position;
        }

        /// <summary>
        /// pixels（レイヤー）の center の位置に円形ブラシを1回押す。
        /// erase = true なら色を乗せる代わりに透明にしていく（消しゴム）。
        /// noPaint（塗れない所の印。1 = 塗れない、0 = 塗れる、null = 全部塗れる）が 1 の所には何もしない。
        /// allowed（塗れる場所の印。1 = 塗れる、0 = 塗れない、null = 全部塗れる）が 0 の所にも何もしない。
        /// 書き換えた範囲を返す。
        /// </summary>
        public static PixelRect StampDab(Color[] pixels, int width, int height, Vector2 center,
                                         BrushSettings brush, bool erase, float[] noPaint = null, float[] allowed = null,
                                         Color[] colorSource = null)
        {
            float radius = brush.Radius;
            float hardness = brush.Hardness;
            float flow = brush.Flow;
            Color color = brush.Color;

            var rect = new PixelRect(
                Mathf.FloorToInt(center.x - radius), Mathf.FloorToInt(center.y - radius),
                Mathf.CeilToInt(center.x + radius) + 1, Mathf.CeilToInt(center.y + radius) + 1)
                .ClampTo(width, height);
            if (rect.IsEmpty) return rect;

            for (int y = rect.yMin; y < rect.yMax; y++)
            {
                float dy = (y + 0.5f) - center.y; // ピクセルの中心で距離を測る
                int row = y * width;
                for (int x = rect.xMin; x < rect.xMax; x++)
                {
                    float dx = (x + 0.5f) - center.x;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / radius; // 0 = 中心、1 = ふち
                    float strength = Falloff(d, hardness) * flow;
                    int i = row + x;
                    if (noPaint != null) strength *= 1f - noPaint[i]; // 目の上などには乗らない
                    if (allowed != null) strength *= allowed[i];       // 口紅なら唇だけ、など
                    if (strength <= 0f) continue;

                    Color c = colorSource != null ? colorSource[i] : color; // 化粧下地は素顔をぼかした色
                    pixels[i] = erase ? Erase(pixels[i], strength) : PaintOver(pixels[i], c, strength);
                }
            }
            return rect;
        }

        /// <summary>
        /// 中心からの距離 d（0〜1）に対する濃さ（0〜1）。
        /// 硬さ h の内側は 1、そこから外側のふちに向けてなめらかに 0 に落ちる。
        /// </summary>
        public static float Falloff(float d, float hardness)
        {
            if (d >= 1f) return 0f;
            if (d <= hardness) return 1f;
            float t = (d - hardness) / (1f - hardness); // 0〜1
            return 1f - t * t * (3f - 2f * t);          // なめらかな曲線（smoothstep の逆）
        }

        /// <summary>透明度付きの色 dst の上に、色 src を濃さ a で重ねる（普通の重ね塗り）</summary>
        static Color PaintOver(Color dst, Color src, float a)
        {
            float outA = a + dst.a * (1f - a);
            if (outA <= 0f) return new Color(0, 0, 0, 0);
            float k = dst.a * (1f - a);
            return new Color(
                (src.r * a + dst.r * k) / outA,
                (src.g * a + dst.g * k) / outA,
                (src.b * a + dst.b * k) / outA,
                outA);
        }

        /// <summary>透明度を a の割合だけ減らす（色はそのまま）</summary>
        static Color Erase(Color dst, float a)
        {
            dst.a *= 1f - a;
            return dst;
        }
    }
}
