using System;
using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>レイヤーパネルの1行（表示切り替え・見本・名前）。LayerPanelUI が実行中に作る。</summary>
    public class LayerRowUI : MonoBehaviour
    {
        public Button selectButton;     // 行全体（押すとそのレイヤーを選ぶ）
        public Button visibilityButton; // 表示／非表示
        public Text visibilityLabel;
        public RawImage thumbnail;
        public Text nameLabel;

        public static LayerRowUI Create(Transform parent)
        {
            var bg = UIFactory.CreateButton("LayerRow", parent, "");
            var row = bg.gameObject.AddComponent<LayerRowUI>();
            row.selectButton = bg;
            Destroy(bg.transform.Find("Label").gameObject); // 行のボタン自体の文字は使わない
            var le = bg.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 44;

            row.visibilityButton = UIFactory.CreateButton("Visibility", bg.transform, "表示", 16);
            UIFactory.Place((RectTransform)row.visibilityButton.transform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(4, 4), new Vector2(64, -4));
            row.visibilityLabel = row.visibilityButton.GetComponentInChildren<Text>();

            var thumbBg = UIFactory.CreatePanel("ThumbBg", bg.transform, new Color(0.55f, 0.55f, 0.58f, 1f));
            UIFactory.Place(thumbBg.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(70, 3), new Vector2(108, -3));
            thumbBg.raycastTarget = false;
            row.thumbnail = UIFactory.CreateRawImage("Thumbnail", thumbBg.transform);
            UIFactory.Stretch(row.thumbnail.rectTransform);
            row.thumbnail.raycastTarget = false;

            row.nameLabel = UIFactory.CreateText("Name", bg.transform, "", 18, TextAnchor.MiddleLeft);
            UIFactory.Place(row.nameLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(116, 0), new Vector2(-6, 0));
            return row;
        }

        public void Setup(PaintLayer layer, bool selected, Action onSelect, Action onToggleVisible)
        {
            nameLabel.text = layer.Name + "  [" + LayerBlendModeNames.ToJapanese(layer.BlendMode) + "]";
            visibilityLabel.text = layer.Visible ? "表示" : "非表示";
            thumbnail.texture = layer.Texture;
            thumbnail.color = layer.Visible ? Color.white : new Color(1, 1, 1, 0.3f);
            ((Image)selectButton.targetGraphic).color = selected ? UIFactory.AccentColor * 0.8f + Color.black * 0.2f : UIFactory.ButtonColor;
            selectButton.onClick.AddListener(() => onSelect());
            visibilityButton.onClick.AddListener(() => onToggleVisible());
        }
    }
}
