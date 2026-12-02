namespace Makeup
{
    /// <summary>レイヤーの描画モード。増やすときは BlendMath.Blend にも計算式を足す。</summary>
    public enum LayerBlendMode
    {
        Normal,   // 通常
        Multiply, // 乗算（影）
        Screen,   // スクリーン（ハイライト）
        Overlay,  // オーバーレイ（チーク）
    }

    public static class LayerBlendModeNames
    {
        /// <summary>画面に出す名前</summary>
        public static string ToJapanese(LayerBlendMode mode)
        {
            switch (mode)
            {
                case LayerBlendMode.Multiply: return "乗算";
                case LayerBlendMode.Screen: return "スクリーン";
                case LayerBlendMode.Overlay: return "オーバーレイ";
                default: return "通常";
            }
        }
    }
}
