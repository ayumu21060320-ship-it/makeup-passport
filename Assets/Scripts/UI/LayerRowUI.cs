using System;
using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>レイヤーパネルの1マス（目のアイコンで表示切り替え・見本・名前）。LayerPanelUI が実行中に作る。</summary>
    public class LayerRowUI : MonoBehaviour
    {
        public Button selectButton;     // マス全体（押すとそのレイヤーを選ぶ）
        public Button visibilityButton; // 表示／非表示（目のアイコン）
        public Text visibilityLabel;
        public RawImage thumbnail;
        public Text nameLabel;

        public static LayerRowUI Create(Transform parent)
        {
            var bg = UIFactory.CreateButton("LayerRow", parent, "", 14);
            var row = bg.gameObject.AddComponent<LayerRowUI>();
            row.selectButton = bg;
            Destroy(bg.transform.Find("Label").gameObject); // マスのボタン自体の文字は使わない
            UIFactory.AddSelectionBar(bg);

            // 目のアイコン（押すと見え隠れを切り替える）
            row.visibilityButton = UIFactory.CreateButton("Visibility", bg.transform, "", 18);
            ((Image)row.visibilityButton.targetGraphic).color = new Color(0, 0, 0, 0); // 地は透明
            UIFactory.Place((RectTransform)row.visibilityButton.transform, Vector2.zero, new Vector2(0, 1), new Vector2(6, 0), new Vector2(32, 0));
            row.visibilityLabel = row.visibilityButton.GetComponentInChildren<Text>();
            row.visibilityLabel.font = UIFactory.IconFont;

            // 塗った見本（小さい四角）
            var thumbBg = UIFactory.CreatePanel("ThumbBg", bg.transform, new Color(0.55f, 0.55f, 0.58f, 1f));
            UIFactory.Place(thumbBg.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(36, 4), new Vector2(58, -4));
            thumbBg.raycastTarget = false;
            row.thumbnail = UIFactory.CreateRawImage("Thumbnail", thumbBg.transform);
            UIFactory.Stretch(row.thumbnail.rectTransform);
            row.thumbnail.raycastTarget = false;

            row.nameLabel = UIFactory.CreateText("Name", bg.transform, "", 14, TextAnchor.MiddleLeft);
            UIFactory.Place(row.nameLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(64, 0), new Vector2(-4, 0));
            return row;
        }

        public void Setup(PaintLayer layer, bool selected, Action onSelect, Action onToggleVisible)
        {
            nameLabel.text = layer.Name;
            visibilityLabel.text = layer.Visible ? UIFactory.Icons.Visible : UIFactory.Icons.Hidden;
            visibilityLabel.color = layer.Visible ? UIFactory.TextColor : UIFactory.SubTextColor;
            thumbnail.texture = layer.Texture;
            thumbnail.color = layer.Visible ? Color.white : new Color(1, 1, 1, 0.3f);
            UIFactory.SetSelected(selectButton, selected);
            nameLabel.color = selected ? UIFactory.AccentLightColor : layer.Visible ? UIFactory.TextColor : UIFactory.SubTextColor;
            selectButton.onClick.AddListener(() => onSelect());
            visibilityButton.onClick.AddListener(() => onToggleVisible());
        }
    }
}
