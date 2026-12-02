using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>下のスライダー（ブラシサイズ・不透明度（フロー）・硬さ）</summary>
    public class BrushSettingsUI : MonoBehaviour
    {
        public Slider sizeSlider;
        public Text sizeValue;
        public Slider flowSlider;
        public Text flowValue;
        public Slider hardnessSlider;
        public Text hardnessValue;

        BrushSettings brush;

        public void Bind(BrushSettings brush)
        {
            this.brush = brush;

            sizeSlider.minValue = BrushSettings.MinRadius;
            sizeSlider.maxValue = BrushSettings.MaxRadius;
            flowSlider.minValue = 1f;   // 画面では % で見せる
            flowSlider.maxValue = 100f;
            hardnessSlider.minValue = 0f;
            hardnessSlider.maxValue = 100f;
            sizeSlider.wholeNumbers = flowSlider.wholeNumbers = hardnessSlider.wholeNumbers = true;

            sizeSlider.onValueChanged.AddListener(v => brush.Radius = v);
            flowSlider.onValueChanged.AddListener(v => brush.Flow = v / 100f);
            hardnessSlider.onValueChanged.AddListener(v => brush.Hardness = v / 100f);

            brush.Changed += Refresh;
            Refresh();
        }

        /// <summary>設定の値をスライダーと数字に反映する（スライダーを動かした結果をもう一度送らないように WithoutNotify）</summary>
        void Refresh()
        {
            sizeSlider.SetValueWithoutNotify(brush.Radius);
            flowSlider.SetValueWithoutNotify(Mathf.Round(brush.Flow * 100f));
            hardnessSlider.SetValueWithoutNotify(Mathf.Round(brush.Hardness * 100f));
            sizeValue.text = Mathf.RoundToInt(brush.Radius) + " px";
            flowValue.text = Mathf.RoundToInt(brush.Flow * 100f) + " %";
            hardnessValue.text = Mathf.RoundToInt(brush.Hardness * 100f) + " %";
        }
    }
}
