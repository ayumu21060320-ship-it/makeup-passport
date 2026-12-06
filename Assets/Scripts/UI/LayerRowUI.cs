using System;
using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// 「塗った物」の一覧の1行（▶・塗った見本・名前・目のアイコン）。LayerPanelUI が実行中に作る。
    /// 枠で囲まない文字だけの行。選んでいる行は白く、左に赤い ▶ が付く。目のアイコンで見え隠れを切り替える。
    /// </summary>
    public class LayerRowUI : MonoBehaviour
    {
        public Button selectButton;     // 行全体（押すとそのレイヤーを選ぶ）
        public Button visibilityButton; // 表示／非表示（目のアイコン）
        public Text visibilityLabel;
        public RawImage thumbnail;
        public Text nameLabel;

        public const float Height = 25f;

        public static LayerRowUI Create(Transform parent)
        {
            var bg = UIFactory.CreateFloatingButton("LayerRow", parent, null, "", 16);
            var row = bg.gameObject.AddComponent<LayerRowUI>();
            row.selectButton = bg;
            var le = bg.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = Height;

            // 塗った見本（小さい四角）
            var thumbBg = UIFactory.CreatePanel("ThumbBg", bg.transform, new Color(0.25f, 0.25f, 0.25f, 1f));
            UIFactory.Place(thumbBg.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(22, 4), new Vector2(40, -4));
            thumbBg.raycastTarget = false;
            row.thumbnail = UIFactory.CreateRawImage("Thumbnail", thumbBg.transform);
            UIFactory.Stretch(row.thumbnail.rectTransform);
            row.thumbnail.raycastTarget = false;

            row.nameLabel = bg.transform.Find("Label").GetComponent<Text>();
            UIFactory.Place(row.nameLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(48, 0), new Vector2(-34, 0));

            // 目のアイコン（右の端。押すと見え隠れを切り替える）
            row.visibilityButton = UIFactory.CreateButton("Visibility", bg.transform, "", 18);
            ((Image)row.visibilityButton.targetGraphic).color = new Color(0, 0, 0, 0); // 地は透明
            UIFactory.Place((RectTransform)row.visibilityButton.transform, new Vector2(1, 0), Vector2.one, new Vector2(-30, 0), Vector2.zero);
            row.visibilityLabel = row.visibilityButton.GetComponentInChildren<Text>();
            row.visibilityLabel.font = UIFactory.IconFont;
            return row;
        }

        public void Setup(PaintLayer layer, bool selected, Action onSelect, Action onToggleVisible)
        {
            nameLabel.text = layer.Name;
            UIFactory.SetSelected(selectButton, selected);
            if (!layer.Visible && !selected) nameLabel.color = UIFactory.SubTextColor;
            visibilityLabel.text = layer.Visible ? UIFactory.Icons.Visible : UIFactory.Icons.Hidden;
            visibilityLabel.color = layer.Visible ? UIFactory.DimTextColor : UIFactory.SubTextColor;
            thumbnail.texture = layer.Texture;
            thumbnail.color = layer.Visible ? Color.white : new Color(1, 1, 1, 0.3f);
            selectButton.onClick.AddListener(() => onSelect());
            visibilityButton.onClick.AddListener(() => onToggleVisible());
        }
    }
}
