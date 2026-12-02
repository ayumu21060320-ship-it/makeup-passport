using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 色の合成の計算式だけを集めたクラス。
    /// 計算は Photoshop と同じく、画面に見えている色の値（ガンマ空間の 0〜1）のまま行う。
    /// </summary>
    public static class BlendMath
    {
        /// <summary>
        /// 下の色 under（不透明）の上に、上の色 top を描画モード mode・不透明度 alpha で重ねた色を返す。
        /// alpha = 0 なら下の色のまま、1 なら描画モードの結果そのもの。
        /// </summary>
        public static Color Blend(Color under, Color top, float alpha, LayerBlendMode mode)
        {
            if (alpha <= 0f) return under;
            if (alpha > 1f) alpha = 1f;

            float r = Channel(under.r, top.r, mode);
            float g = Channel(under.g, top.g, mode);
            float b = Channel(under.b, top.b, mode);

            return new Color(
                under.r + (r - under.r) * alpha,
                under.g + (g - under.g) * alpha,
                under.b + (b - under.b) * alpha,
                1f);
        }

        /// <summary>1チャンネル分の描画モードの式。u = 下の値、t = 上の値</summary>
        static float Channel(float u, float t, LayerBlendMode mode)
        {
            switch (mode)
            {
                case LayerBlendMode.Multiply:
                    return u * t; // 掛け算 → 暗くなる（影）
                case LayerBlendMode.Screen:
                    return 1f - (1f - u) * (1f - t); // 反転して掛けて反転 → 明るくなる（ハイライト）
                case LayerBlendMode.Overlay:
                    // 下が暗いところは乗算、明るいところはスクリーン → コントラストを保ったまま色が乗る（チーク）
                    return u < 0.5f ? 2f * u * t : 1f - 2f * (1f - u) * (1f - t);
                default:
                    return t; // 通常
            }
        }
    }
}
