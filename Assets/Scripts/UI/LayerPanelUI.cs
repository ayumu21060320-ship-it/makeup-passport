using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// 右下の「化粧ごとの表示」パネル。
    /// レイヤーは化粧品ごとに自動で分かれている（塗る順番どおり。上の行ほど上に重なる）。
    /// 行を押すとその化粧品を選び、「表示」で見え隠れを切り替え、スライダーで濃さ（不透明度）を変える。
    /// 一覧は、構成が変わるたびに作り直す（数が少ないので簡単さを優先）。
    /// </summary>
    public class LayerPanelUI : MonoBehaviour
    {
        public Slider opacitySlider;
        public Text opacityValue;

        [Tooltip("行を並べる入れ物（VerticalLayoutGroup 付き）")]
        public RectTransform rowContainer;

        MakeupDocument document;
        LayerStack Stack => document.Stack;

        public void Bind(MakeupDocument document)
        {
            this.document = document;

            opacitySlider.minValue = 0;
            opacitySlider.maxValue = 100;
            opacitySlider.wholeNumbers = true;
            opacitySlider.onValueChanged.AddListener(v =>
            {
                var layer = Stack.ActiveLayer;
                if (layer == null) return;
                Stack.SetOpacity(layer, v / 100f);
                opacityValue.text = Mathf.RoundToInt(v) + " %";
            });

            Stack.StructureChanged += Rebuild;
            document.History.Changed += Rebuild; // 取り消しで選択が変わったときにも作り直す
            Rebuild();
        }

        void Rebuild()
        {
            // 一覧を作り直す（上に重なる化粧ほど上の行に出す）
            for (int i = rowContainer.childCount - 1; i >= 0; i--)
            {
                var child = rowContainer.GetChild(i);
                child.SetParent(null, false); // すぐ一覧から外す（Destroy は次のフレームまで残るため）
                Destroy(child.gameObject);
            }

            for (int i = Stack.Layers.Count - 1; i >= 0; i--)
            {
                var layer = Stack.Layers[i];
                int index = i;
                var row = LayerRowUI.Create(rowContainer);
                row.Setup(layer, index == Stack.ActiveIndex,
                    onSelect: () => Stack.ActiveIndex = index,
                    onToggleVisible: () => Stack.SetVisible(layer, !layer.Visible));
            }

            var active = Stack.ActiveLayer;
            if (active != null)
            {
                opacitySlider.SetValueWithoutNotify(Mathf.Round(active.Opacity * 100f));
                opacityValue.text = Mathf.RoundToInt(active.Opacity * 100f) + " %";
            }
        }
    }
}
