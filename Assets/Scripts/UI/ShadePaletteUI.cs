using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// 下の色パレット。今の化粧品の色番が並ぶ（化粧品を切り替えると並びも変わる）。
    /// - 色番を押すと「1色目」に入る
    /// - 「2色目」の枠を押してから色番を押すと、2色目に入り、2色を混ぜた色になる。割合はスライダーで決める
    /// - 「混ぜない」で1色だけに戻る
    /// </summary>
    public class ShadePaletteUI : MonoBehaviour
    {
        public Text titleText;             // 例：「ファンデーションの色」
        public RectTransform swatchContainer; // 色番のボタンを並べる入れ物（GridLayoutGroup 付き）
        public Button firstSlot;           // 1色目の枠
        public Button secondSlot;          // 2色目の枠
        public Button clearMixButton;      // 混ぜない
        public Slider mixSlider;           // 2色目の割合
        public Text mixValue;
        public Image currentColor;         // 今の色
        public Text colorName;             // 今の色の名前

        MakeupKit kit;
        int builtFor = -1; // 色番のボタンを作った化粧品の番号

        public void Bind(MakeupKit kit)
        {
            this.kit = kit;
            firstSlot.onClick.AddListener(() => kit.SetEditingSlot(MakeupKit.Slot.First));
            secondSlot.onClick.AddListener(() => kit.SetEditingSlot(MakeupKit.Slot.Second));
            clearMixButton.onClick.AddListener(kit.ClearSecond);
            mixSlider.minValue = 0;
            mixSlider.maxValue = 100;
            mixSlider.wholeNumbers = true;
            mixSlider.onValueChanged.AddListener(v => kit.SetMix(v / 100f));
            kit.Changed += Refresh;
            Refresh();
        }

        void Refresh()
        {
            if (builtFor != kit.CurrentIndex) BuildSwatches();

            var shades = kit.Current.shades;
            titleText.text = kit.Current.name + "の色";

            // 色番のボタンに「1」「2」の印を付ける
            for (int i = 0; i < swatchContainer.childCount; i++)
            {
                var label = swatchContainer.GetChild(i).GetComponentInChildren<Text>();
                label.text = i == kit.FirstShade ? "1" : i == kit.SecondShade ? "2" : "";
            }

            // 枠の色と、選んでいる枠の強調
            SetSlot(firstSlot, shades[kit.FirstShade].color, kit.EditingSlot == MakeupKit.Slot.First);
            bool mixing = kit.IsMixing;
            SetSlot(secondSlot, mixing ? shades[kit.SecondShade].color : new Color(0.3f, 0.3f, 0.33f), kit.EditingSlot == MakeupKit.Slot.Second);
            secondSlot.GetComponentInChildren<Text>().text = mixing ? "" : "2色目";

            mixSlider.interactable = mixing;
            clearMixButton.interactable = mixing;
            mixSlider.SetValueWithoutNotify(Mathf.Round(kit.Mix * 100f));
            mixValue.text = mixing ? $"2色目 {Mathf.RoundToInt(kit.Mix * 100f)}%" : "混ぜていない";

            currentColor.color = kit.CurrentColor;
            colorName.text = kit.CurrentColorName;
        }

        /// <summary>今の化粧品の色番のボタンを作り直す</summary>
        void BuildSwatches()
        {
            builtFor = kit.CurrentIndex;
            for (int i = swatchContainer.childCount - 1; i >= 0; i--)
            {
                var child = swatchContainer.GetChild(i);
                child.SetParent(null, false); // すぐ一覧から外す（Destroy は次のフレームまで残るため）
                Destroy(child.gameObject);
            }

            var shades = kit.Current.shades;
            for (int i = 0; i < shades.Count; i++)
            {
                int index = i;
                var b = UIFactory.CreateButton("Shade_" + shades[i].name, swatchContainer, "", 20);
                ((Image)b.targetGraphic).color = shades[i].color;
                var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(0.9f, 0.9f, 0.9f); b.colors = cb;
                var label = b.GetComponentInChildren<Text>();
                label.color = Color.black;
                label.fontStyle = FontStyle.Bold;
                b.onClick.AddListener(() => kit.ChooseShade(index));
            }
        }

        static void SetSlot(Button slot, Color color, bool editing)
        {
            ((Image)slot.targetGraphic).color = color;
            var outline = slot.GetComponent<Outline>();
            if (outline == null) outline = slot.gameObject.AddComponent<Outline>();
            outline.effectColor = UIFactory.AccentColor;
            outline.effectDistance = new Vector2(4, -4);
            outline.enabled = editing;
        }
    }
}
