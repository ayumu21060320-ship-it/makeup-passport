using System;
using System.Collections.Generic;
using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 素顔＋塗れるレイヤーの重なり。
    /// Layers[0] が一番下（素顔のすぐ上）、最後が一番上。
    /// 合成した最終画像は Composite / GetCompositeImage で取れる。
    ///
    /// ここでの操作は「取り消し」に記録しない。取り消せる操作は MakeupDocument から行う。
    /// </summary>
    public class LayerStack
    {
        public readonly int Width;
        public readonly int Height;

        /// <summary>
        /// 素顔。塗っても変わらない（テープの見た目だけはここに描く）。
        /// 色は不透明として扱い、a（透明度の場所）には「テカり」（光り方。0 = つやなし、1 = よく光る）を入れる
        /// </summary>
        public readonly Color[] BasePixels;

        readonly List<PaintLayer> layers = new List<PaintLayer>();
        public IReadOnlyList<PaintLayer> Layers => layers;

        int activeIndex = -1;
        PixelRect compositeDirty; // 合成をやり直す必要がある範囲

        /// <summary>レイヤーの数・順番・表示・描画モード・選択中のレイヤーが変わったとき（パネルの作り直し用）</summary>
        public event Action StructureChanged;

        public LayerStack(int width, int height, Color[] basePixels)
        {
            Width = width;
            Height = height;
            BasePixels = new Color[width * height];
            for (int i = 0; i < BasePixels.Length; i++)
            {
                Color c = basePixels[i];
                BasePixels[i] = c; // a はテカり
            }
            compositeDirty = PixelRect.Full(width, height);
        }

        // ---------------- 選択中のレイヤー ----------------

        public int ActiveIndex
        {
            get => activeIndex;
            set
            {
                int v = layers.Count == 0 ? -1 : Mathf.Clamp(value, 0, layers.Count - 1);
                if (v == activeIndex) return;
                activeIndex = v;
                StructureChanged?.Invoke();
            }
        }

        public PaintLayer ActiveLayer => activeIndex >= 0 && activeIndex < layers.Count ? layers[activeIndex] : null;

        public int IndexOf(PaintLayer layer) => layers.IndexOf(layer);

        // ---------------- 追加・削除・並べ替え ----------------

        /// <summary>index の位置にレイヤーを入れて、それを選択中にする</summary>
        public void Insert(int index, PaintLayer layer)
        {
            index = Mathf.Clamp(index, 0, layers.Count);
            layers.Insert(index, layer);
            activeIndex = index;
            MarkAllDirty();
            StructureChanged?.Invoke();
        }

        /// <summary>index のレイヤーを外す（テクスチャは捨てない。取り消しで戻すため）</summary>
        public PaintLayer RemoveAt(int index)
        {
            var layer = layers[index];
            layers.RemoveAt(index);
            if (activeIndex >= layers.Count) activeIndex = layers.Count - 1;
            MarkAllDirty();
            StructureChanged?.Invoke();
            return layer;
        }

        /// <summary>from の位置のレイヤーを to の位置に動かす</summary>
        public void Move(int from, int to)
        {
            to = Mathf.Clamp(to, 0, layers.Count - 1);
            if (from == to) return;
            var layer = layers[from];
            layers.RemoveAt(from);
            layers.Insert(to, layer);
            activeIndex = to;
            MarkAllDirty();
            StructureChanged?.Invoke();
        }

        // ---------------- 表示・不透明度・描画モード ----------------

        public void SetVisible(PaintLayer layer, bool visible)
        {
            if (layer.Visible == visible) return;
            layer.Visible = visible;
            MarkAllDirty();
            StructureChanged?.Invoke();
        }

        /// <summary>不透明度（0〜1）。スライダーで連続して変わるので StructureChanged は出さない。</summary>
        public void SetOpacity(PaintLayer layer, float opacity)
        {
            opacity = Mathf.Clamp01(opacity);
            if (Mathf.Approximately(layer.Opacity, opacity)) return;
            layer.Opacity = opacity;
            MarkAllDirty();
        }

        public void SetBlendMode(PaintLayer layer, LayerBlendMode mode)
        {
            if (layer.BlendMode == mode) return;
            layer.BlendMode = mode;
            MarkAllDirty();
            StructureChanged?.Invoke();
        }

        // ---------------- 合成 ----------------

        /// <summary>この範囲の見た目が変わった（合成をやり直す）</summary>
        public void MarkDirty(PixelRect rect) => compositeDirty = compositeDirty.Union(rect.ClampTo(Width, Height));

        public void MarkAllDirty() => compositeDirty = PixelRect.Full(Width, Height);

        /// <summary>合成のやり直しが要る範囲を受け取り、記録を空にする</summary>
        public bool TakeDirty(out PixelRect rect)
        {
            rect = compositeDirty;
            compositeDirty = PixelRect.Empty;
            return !rect.IsEmpty;
        }

        /// <summary>全レイヤーを合成した最終画像を新しい配列で返す（一致度判定などに使う）</summary>
        public Color[] GetCompositeImage()
        {
            var result = new Color[Width * Height];
            Composite(result);
            return result;
        }

        /// <summary>全レイヤーを合成して dst に書き込む</summary>
        public void Composite(Color[] dst) => CompositeRegion(dst, PixelRect.Full(Width, Height));

        /// <summary>rect の範囲だけ合成して dst に書き込む（dst は Width*Height の大きさ）</summary>
        public void CompositeRegion(Color[] dst, PixelRect rect)
        {
            rect = rect.ClampTo(Width, Height);
            if (rect.IsEmpty) return;

            // 見えているレイヤーだけを先に配列にしておく（1ピクセルごとにリストをたどると遅いため）
            var visible = GetVisibleLayers();

            for (int y = rect.yMin; y < rect.yMax; y++)
            {
                int row = y * Width;
                for (int x = rect.xMin; x < rect.xMax; x++)
                {
                    dst[row + x] = CompositePixel(row + x, visible);
                }
            }
        }

        /// <summary>1ピクセルだけ合成した色（スポイト用）</summary>
        public Color SampleComposite(int x, int y)
        {
            x = Mathf.Clamp(x, 0, Width - 1);
            y = Mathf.Clamp(y, 0, Height - 1);
            return CompositePixel(y * Width + x, GetVisibleLayers());
        }

        PaintLayer[] GetVisibleLayers()
        {
            var list = new List<PaintLayer>(layers.Count);
            foreach (var l in layers)
                if (l.Visible && l.Opacity > 0f) list.Add(l);
            return list.ToArray();
        }

        /// <summary>テカりを抑えたときの値（フェイスパウダー）</summary>
        public const float MatteGloss = 0.05f;

        /// <summary>
        /// 1ピクセルの合成。色はレイヤーを順に重ね、a（テカり）は素顔のテカりから、
        /// フェイスパウダーのレイヤーを塗った分だけつやなしに近づける
        /// </summary>
        Color CompositePixel(int index, PaintLayer[] visible)
        {
            Color b = BasePixels[index];
            float gloss = b.a;
            Color c = new Color(b.r, b.g, b.b, 1f);
            for (int i = 0; i < visible.Length; i++)
            {
                var layer = visible[i];
                Color top = layer.Pixels[index];
                float a = top.a * layer.Opacity;
                if (a <= 0f) continue;
                if (layer.Matte)
                {
                    gloss += (MatteGloss - gloss) * a;                       // テカりを抑える
                    c = BlendMath.Blend(c, top, a * 0.15f, LayerBlendMode.Normal); // 色はほんの少しだけ
                }
                else c = BlendMath.Blend(c, top, a, layer.BlendMode);
            }
            c.a = gloss;
            return c;
        }
    }
}
