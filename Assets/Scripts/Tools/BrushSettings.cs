using System;
using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// ブラシの設定（色・半径・硬さ・フロー）。
    /// スライダー・パレット・ツールが同じものを見る。値が変わると Changed が呼ばれる。
    /// </summary>
    public class BrushSettings
    {
        public const float MinRadius = 1f;
        public const float MaxRadius = 100f;
        public const float MinFlow = 0.01f;

        Color color = new Color(0.85f, 0.55f, 0.45f, 1f);
        float radius = 16f;
        float hardness = 0.5f;
        float flow = 0.3f;

        public event Action Changed;

        /// <summary>塗る色（不透明度は使わない。濃さはフローで決める）</summary>
        public Color Color
        {
            get => color;
            set { color = new Color(value.r, value.g, value.b, 1f); Changed?.Invoke(); }
        }

        /// <summary>半径（キャンバスのピクセル数）</summary>
        public float Radius
        {
            get => radius;
            set { radius = Mathf.Clamp(value, MinRadius, MaxRadius); Changed?.Invoke(); }
        }

        /// <summary>硬さ 0〜1。0 = ふちが大きくぼける、1 = くっきりした円</summary>
        public float Hardness
        {
            get => hardness;
            set { hardness = Mathf.Clamp01(value); Changed?.Invoke(); }
        }

        /// <summary>フロー 0〜1。1回のスタンプで乗せる濃さ。重ねるほど濃くなる。</summary>
        public float Flow
        {
            get => flow;
            set { flow = Mathf.Clamp(value, MinFlow, 1f); Changed?.Invoke(); }
        }
    }
}
