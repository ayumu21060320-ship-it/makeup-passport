using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// カラーピッカー（Photoshop の色の選び方と同じ形）。
    /// - 四角：横が鮮やかさ（左=白っぽい／右=鮮やか）、縦が明るさ（下=黒／上=明るい）
    /// - 縦長の帯：色合い（赤→黄→緑→水色→青→紫→赤）
    /// どちらも押したままドラッグすると色が変わり続ける。
    /// </summary>
    public class ColorPickerUI : MonoBehaviour
    {
        public RawImage svSquare;    // 鮮やかさ×明るさの四角
        public RawImage hueBar;      // 色合いの帯
        public RectTransform svMarker;  // 四角の中の今の位置の印
        public RectTransform hueMarker; // 帯の中の今の位置の印

        const int SvTextureSize = 64; // 小さく作って、表示のときになめらかに引き伸ばす

        BrushSettings brush;
        Texture2D svTexture;
        float h, s, v;    // 今の色（色合い・鮮やかさ・明るさ、すべて 0〜1）
        bool settingColor; // 自分でブラシの色を変えている最中（もどってきた通知を無視する）

        public void Bind(BrushSettings brush)
        {
            this.brush = brush;

            svTexture = TextureUtil.CreateTexture(SvTextureSize, SvTextureSize, "ColorPickerSV");
            svSquare.texture = svTexture;
            svSquare.color = Color.white;
            hueBar.texture = CreateHueTexture(64);
            hueBar.color = Color.white;

            PickerArea.Attach(svSquare, OnSvPicked);
            PickerArea.Attach(hueBar, OnHuePicked);

            brush.Changed += OnBrushChanged;
            Color.RGBToHSV(brush.Color, out h, out s, out v);
            RedrawSquare();
            MoveMarkers();
        }

        void OnSvPicked(Vector2 uv)
        {
            s = uv.x;
            v = uv.y;
            ApplyToBrush();
        }

        void OnHuePicked(Vector2 uv)
        {
            h = Mathf.Min(uv.y, 0.999f); // 1.0 は 0 と同じ赤なので、少しだけ手前で止める
            RedrawSquare();
            ApplyToBrush();
        }

        void ApplyToBrush()
        {
            settingColor = true;
            brush.Color = Color.HSVToRGB(h, s, v);
            settingColor = false;
            MoveMarkers();
        }

        /// <summary>スポイトやパレットで色が変わったとき、ピッカーの位置を合わせる</summary>
        void OnBrushChanged()
        {
            if (settingColor) return;
            Color.RGBToHSV(brush.Color, out float nh, out float ns, out float nv);
            // 白・黒・灰色は色合いが決まらないので、色合いは前のままにする
            if (ns > 0.001f && nv > 0.001f && Mathf.Abs(nh - h) > 0.0001f)
            {
                h = nh;
                RedrawSquare();
            }
            s = ns;
            v = nv;
            MoveMarkers();
        }

        void RedrawSquare()
        {
            var px = new Color[SvTextureSize * SvTextureSize];
            for (int y = 0; y < SvTextureSize; y++)
                for (int x = 0; x < SvTextureSize; x++)
                    px[y * SvTextureSize + x] = Color.HSVToRGB(h, x / (SvTextureSize - 1f), y / (SvTextureSize - 1f));
            TextureUtil.WriteRegion(svTexture, px, PixelRect.Full(SvTextureSize, SvTextureSize));
            svTexture.Apply(false);
        }

        void MoveMarkers()
        {
            if (svMarker != null)
            {
                svMarker.anchorMin = svMarker.anchorMax = new Vector2(s, v);
                svMarker.anchoredPosition = Vector2.zero;
            }
            if (hueMarker != null)
            {
                hueMarker.anchorMin = new Vector2(0, h);
                hueMarker.anchorMax = new Vector2(1, h);
                hueMarker.anchoredPosition = Vector2.zero;
            }
        }

        static Texture2D CreateHueTexture(int height)
        {
            var px = new Color[height];
            for (int y = 0; y < height; y++) px[y] = Color.HSVToRGB(y / (float)height, 1f, 1f);
            return TextureUtil.CreateTexture(1, height, px, "ColorPickerHue");
        }
    }
}
