using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>下の色パレット。色の四角を押すとブラシの色になる。今の色は見本に表示する。</summary>
    public class ColorPaletteUI : MonoBehaviour
    {
        /// <summary>パレットの色（シーン自動作成のときに、この順でボタンを作る）</summary>
        public static readonly Color[] DefaultColors =
        {
            // 肌の色
            new Color(0.98f, 0.88f, 0.80f), new Color(0.94f, 0.78f, 0.66f), new Color(0.86f, 0.66f, 0.52f),
            new Color(0.76f, 0.56f, 0.42f), new Color(0.60f, 0.42f, 0.30f), new Color(0.40f, 0.27f, 0.20f),
            // 髪・眉
            new Color(0.08f, 0.07f, 0.07f), new Color(0.25f, 0.17f, 0.12f), new Color(0.50f, 0.35f, 0.22f),
            new Color(0.85f, 0.72f, 0.45f),
            // 唇・チーク
            new Color(0.75f, 0.22f, 0.25f), new Color(0.90f, 0.45f, 0.50f), new Color(0.95f, 0.65f, 0.65f),
            // 影・ハイライト・その他
            new Color(0.45f, 0.40f, 0.50f), new Color(1f, 1f, 1f), new Color(0.50f, 0.50f, 0.50f),
            new Color(0.30f, 0.45f, 0.70f), new Color(0.35f, 0.55f, 0.35f), new Color(0.95f, 0.85f, 0.40f),
            new Color(0f, 0f, 0f),
        };

        [Tooltip("色のボタン。押すとそのボタンの Image の色がブラシの色になる")]
        public Button[] swatches = new Button[0];

        [Tooltip("今のブラシの色を表示する四角")]
        public Image currentColor;

        BrushSettings brush;

        public void Bind(BrushSettings brush)
        {
            this.brush = brush;
            foreach (var sw in swatches)
            {
                var img = sw.targetGraphic as Image;
                if (img == null) continue;
                sw.onClick.AddListener(() => brush.Color = img.color);
            }
            brush.Changed += Refresh;
            Refresh();
        }

        void Refresh()
        {
            if (currentColor != null) currentColor.color = brush.Color;
        }
    }
}
