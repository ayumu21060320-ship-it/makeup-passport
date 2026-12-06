using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 塗れるレイヤー1枚。
    /// 本体は Color[]（左下から1行ずつ並ぶ。index = y * Width + x）。
    /// 色は「透明度付きの色」で、塗っていない所は透明 (0,0,0,0)。
    /// Texture2D はレイヤーパネルの小さな見本表示用。画面の顔は LayerStack で合成した画像を出す。
    /// </summary>
    public class PaintLayer
    {
        public string Name;
        public readonly int Width;
        public readonly int Height;
        public readonly Color[] Pixels;

        // 表示・不透明度・描画モードは LayerStack 経由で変える（合成のやり直しが要るため）
        public bool Visible { get; internal set; } = true;
        public float Opacity { get; internal set; } = 1f;
        public LayerBlendMode BlendMode { get; internal set; } = LayerBlendMode.Normal;

        /// <summary>
        /// このレイヤーに塗れる場所の印（Pixels と同じ並び。1 = 塗れる、0 = 塗れない、間は少しだけ乗る）。
        /// 口紅のレイヤーなら唇だけ 1 にする。null なら全部塗れる。
        /// </summary>
        public float[] AllowedMask;

        /// <summary>
        /// 化粧下地用：塗る色を、ブラシの色の代わりにこの画像の色にする（素顔をぼかした画像）。null ならブラシの色
        /// </summary>
        public Color[] ColorSource;

        /// <summary>
        /// フェイスパウダー用：このレイヤーは色をほとんど変えず、塗った所のテカり（光り方）を抑える
        /// </summary>
        public bool Matte;

        Texture2D texture;
        PixelRect textureDirty; // Texture2D にまだ反映していない範囲

        public PaintLayer(string name, int width, int height)
        {
            Name = name;
            Width = width;
            Height = height;
            Pixels = new Color[width * height]; // 最初は全部透明
            textureDirty = PixelRect.Full(width, height);
        }

        /// <summary>見本表示用のテクスチャ（最初に使うときに作る）</summary>
        public Texture2D Texture
        {
            get
            {
                if (texture == null)
                {
                    texture = TextureUtil.CreateTexture(Width, Height, "Layer " + Name);
                    textureDirty = PixelRect.Full(Width, Height);
                }
                return texture;
            }
        }

        /// <summary>Pixels を書き換えたら呼ぶ。テクスチャへの反映待ちにする。</summary>
        public void MarkDirty(PixelRect rect)
        {
            textureDirty = textureDirty.Union(rect.ClampTo(Width, Height));
        }

        /// <summary>反映待ちの範囲があれば Texture2D に書き込む（LateUpdate でまとめて呼ぶ）</summary>
        public void ApplyToTexture()
        {
            if (texture == null || textureDirty.IsEmpty) return;
            TextureUtil.WriteRegion(texture, Pixels, textureDirty);
            texture.Apply(false);
            textureDirty = PixelRect.Empty;
        }

        /// <summary>テクスチャを捨てる（レイヤーを完全に消すとき）</summary>
        public void DestroyTexture()
        {
            if (texture != null) Object.Destroy(texture);
            texture = null;
        }
    }
}
