using System;
using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 水をかけられて化粧が流れ落ちる処理（不合格の演出用）。
    ///
    /// 顔の上のほう（頭のてっぺん側）から先に落ち、流れる向きに沿った筋ごとに
    /// 落ちる速さを少しずつ変えて「流れ落ちる」むらを出す。
    /// 流れる向き（down）は、テクスチャの中での「顔の下」の向き（仮の頭は下 = (0,-1)、MakeHuman は右 = (1,0)）。
    /// 素顔は別にあるので、化粧のレイヤーの濃さを 0 に近づけていくだけで、最後はすっぴんになる。
    ///
    /// 使い方：new MakeupWash(stack) で今の化粧を控えておき、Apply(0→1) を毎フレーム呼ぶ。
    /// </summary>
    public class MakeupWash
    {
        /// <summary>1つのテクセルが「落ち始めてから落ち切るまで」にかかる進み具合の幅</summary>
        const float FadeWidth = 0.18f;

        readonly LayerStack stack;
        readonly PaintLayer[] layers;      // 化粧が乗っているレイヤーだけ
        readonly Color[][] originals;      // 水をかける前の化粧
        readonly PixelRect[] bounds;       // 化粧が乗っている範囲（そこだけ計算して軽くする）
        readonly float[] delay;            // テクセルごとの「落ち始める時」（0〜1）
        readonly int width, height;

        public MakeupWash(LayerStack stack, int seed = 12345) : this(stack, new Vector2(0f, -1f), seed) { }

        /// <param name="down">テクスチャの中での顔の下（あご側）の向き。上下か左右のどちらか</param>
        public MakeupWash(LayerStack stack, Vector2 down, int seed = 12345)
        {
            this.stack = stack;
            width = stack.Width;
            height = stack.Height;

            // 化粧が乗っているレイヤーと、その範囲を控える
            var list = new System.Collections.Generic.List<PaintLayer>();
            var rects = new System.Collections.Generic.List<PixelRect>();
            foreach (var layer in stack.Layers)
            {
                var rect = PixelRect.Empty;
                for (int y = 0; y < height; y++)
                {
                    int row = y * width;
                    for (int x = 0; x < width; x++)
                        if (layer.Pixels[row + x].a > 0f)
                            rect = rect.Union(new PixelRect(x, y, x + 1, y + 1));
                }
                if (rect.IsEmpty) continue;
                list.Add(layer);
                rects.Add(rect);
            }
            layers = list.ToArray();
            bounds = rects.ToArray();
            originals = new Color[layers.Length][];
            for (int i = 0; i < layers.Length; i++) originals[i] = (Color[])layers[i].Pixels.Clone();

            // 流れる向きが横（左右）か縦（上下）か
            bool horizontal = Mathf.Abs(down.x) > Mathf.Abs(down.y);
            bool positive = horizontal ? down.x > 0f : down.y > 0f;
            int across = horizontal ? height : width; // 筋が並ぶ方向の長さ

            // 落ち始める時：上ほど早い ＋ 筋ごとのむら（ゆっくり変わるむら ＋ 細かいむら）
            var rng = new System.Random(seed);
            int knots = across / 16 + 2;
            var coarse = new float[knots];
            for (int i = 0; i < knots; i++) coarse[i] = (float)rng.NextDouble();
            var streak = new float[across];
            for (int a = 0; a < across; a++)
            {
                float f = a / 16f;
                int k = (int)f;
                float t = f - k;
                t = t * t * (3f - 2f * t);
                float smooth = coarse[k] + (coarse[k + 1] - coarse[k]) * t;
                streak[a] = smooth * 0.8f + (float)rng.NextDouble() * 0.2f;
            }

            delay = new float[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // 顔の上（流れ始める側）が 0、下が 1
                    float along = horizontal ? (x + 0.5f) / width : (y + 0.5f) / height;
                    float fromTop = positive ? along : 1f - along;
                    float s = streak[horizontal ? y : x];
                    delay[y * width + x] = fromTop * 0.55f + s * 0.27f;
                }
            }
        }

        /// <summary>化粧が乗っていたか（何も塗っていなければ、流す物が無い）</summary>
        public bool HasMakeup => layers.Length > 0;

        /// <summary>進み具合（0 = かけた瞬間、1 = 全部落ちた）に合わせて化粧を薄くする</summary>
        public void Apply(float progress)
        {
            progress = Mathf.Clamp01(progress);
            // 1 のときに一番遅いテクセルも確実に落ち切るように、進み具合を少し引き延ばす
            float p = progress * (1f + FadeWidth);

            for (int i = 0; i < layers.Length; i++)
            {
                Color[] src = originals[i];
                Color[] dst = layers[i].Pixels;
                PixelRect r = bounds[i];
                for (int y = r.yMin; y < r.yMax; y++)
                {
                    int row = y * width;
                    for (int x = r.xMin; x < r.xMax; x++)
                    {
                        int idx = row + x;
                        Color c = src[idx];
                        if (c.a <= 0f) continue;
                        float washed = Mathf.Clamp01((p - delay[idx]) / FadeWidth);
                        c.a *= 1f - washed;
                        dst[idx] = c;
                    }
                }
                layers[i].MarkDirty(r);
                stack.MarkDirty(r);
            }
        }
    }
}
