using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// 右下のレイヤーパネル。
    /// 上のボタン（追加・削除・上へ・下へ）、選択中のレイヤーの不透明度と描画モード、レイヤーの一覧。
    /// 一覧は、レイヤーの構成が変わるたびに作り直す（数が少ないので簡単さを優先）。
    /// </summary>
    public class LayerPanelUI : MonoBehaviour
    {
        public Button addButton;
        public Button deleteButton;
        public Button upButton;
        public Button downButton;
        public Slider opacitySlider;
        public Text opacityValue;

        [Tooltip("描画モードのボタン。順番は LayerBlendMode と同じ（通常・乗算・スクリーン・オーバーレイ）")]
        public Button[] blendButtons = new Button[0];

        [Tooltip("レイヤーの行を並べる入れ物（VerticalLayoutGroup 付き）")]
        public RectTransform rowContainer;

        MakeupDocument document;
        LayerStack Stack => document.Stack;

        public void Bind(MakeupDocument document)
        {
            this.document = document;

            addButton.onClick.AddListener(document.AddLayer);
            deleteButton.onClick.AddListener(document.DeleteActiveLayer);
            upButton.onClick.AddListener(() => document.MoveActiveLayer(+1));
            downButton.onClick.AddListener(() => document.MoveActiveLayer(-1));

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

            for (int i = 0; i < blendButtons.Length; i++)
            {
                var mode = (LayerBlendMode)i;
                blendButtons[i].onClick.AddListener(() =>
                {
                    if (Stack.ActiveLayer != null) Stack.SetBlendMode(Stack.ActiveLayer, mode);
                });
            }

            Stack.StructureChanged += Rebuild;
            document.History.Changed += Rebuild; // 取り消しでレイヤーが戻ったときにも作り直す
            Rebuild();
        }

        void Rebuild()
        {
            // 一覧を作り直す（上にあるレイヤーほど上の行に出す）
            for (int i = rowContainer.childCount - 1; i >= 0; i--)
                Destroy(rowContainer.GetChild(i).gameObject);

            for (int i = Stack.Layers.Count - 1; i >= 0; i--)
            {
                var layer = Stack.Layers[i];
                int index = i;
                var row = LayerRowUI.Create(rowContainer);
                row.Setup(layer, index == Stack.ActiveIndex,
                    onSelect: () => Stack.ActiveIndex = index,
                    onToggleVisible: () => Stack.SetVisible(layer, !layer.Visible));
            }

            // 選択中のレイヤーの設定を表示する
            var active = Stack.ActiveLayer;
            if (active != null)
            {
                opacitySlider.SetValueWithoutNotify(Mathf.Round(active.Opacity * 100f));
                opacityValue.text = Mathf.RoundToInt(active.Opacity * 100f) + " %";
                for (int i = 0; i < blendButtons.Length; i++)
                    ((Image)blendButtons[i].targetGraphic).color = (int)active.BlendMode == i ? UIFactory.AccentColor : UIFactory.ButtonColor;
            }

            addButton.interactable = document.CanAddLayer;
            deleteButton.interactable = Stack.Layers.Count > 1;
            upButton.interactable = Stack.ActiveIndex < Stack.Layers.Count - 1;
            downButton.interactable = Stack.ActiveIndex > 0;
        }
    }
}
