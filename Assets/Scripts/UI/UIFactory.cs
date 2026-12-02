using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// uGUI の部品（ボタン・文字・スライダーなど）をコードで作る関数。
    /// シーン自動作成（Editor）と、実行中に作る部品（レイヤーの行）の両方で使う。
    /// 画像素材なしで作るので、見た目は単色の四角。
    /// </summary>
    public static class UIFactory
    {
        public static readonly Color PanelColor = new Color(0.16f, 0.17f, 0.20f, 1f);
        public static readonly Color ButtonColor = new Color(0.28f, 0.30f, 0.35f, 1f);
        public static readonly Color AccentColor = new Color(0.95f, 0.55f, 0.35f, 1f);
        public static readonly Color TextColor = new Color(0.95f, 0.95f, 0.95f, 1f);

        static Font font;

        /// <summary>Unity に入っている標準フォント（日本語は PC のフォントで表示される）</summary>
        public static Font DefaultFont
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        /// <summary>RectTransform 付きの空の GameObject を parent の子として作る</summary>
        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI レイヤー
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>
        /// 親に対する位置を決める。anchorMin/Max は親の中の割合（0〜1）、
        /// offsetMin/Max はそこからのずれ（ピクセル。左下・右上の角）。
        /// </summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        /// <summary>親の左下を基準に、(x, y) から幅 w・高さ h の位置に置く</summary>
        public static RectTransform PlaceBottomLeft(RectTransform rt, float x, float y, float w, float h)
            => Place(rt, Vector2.zero, Vector2.zero, new Vector2(x, y), new Vector2(x + w, y + h));

        /// <summary>親の左上を基準に、(x, 上から y) に幅 w・高さ h で置く</summary>
        public static RectTransform PlaceTopLeft(RectTransform rt, float x, float y, float w, float h)
            => Place(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y - h), new Vector2(x + w, -y));

        /// <summary>親いっぱいに広げる</summary>
        public static RectTransform Stretch(RectTransform rt)
            => Place(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        public static Image CreatePanel(string name, Transform parent, Color color)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Text CreateText(string name, Transform parent, string text, int fontSize, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = CreateRect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = TextColor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Button CreateButton(string name, Transform parent, string label, int fontSize = 22)
        {
            var img = CreatePanel(name, parent, ButtonColor);
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            button.colors = colors;

            var text = CreateText("Label", img.transform, label, fontSize);
            Stretch(text.rectTransform);
            return button;
        }

        public static RawImage CreateRawImage(string name, Transform parent)
        {
            var rt = CreateRect(name, parent);
            return rt.gameObject.AddComponent<RawImage>();
        }

        /// <summary>横長のスライダー（背景・塗り・つまみ）</summary>
        public static Slider CreateSlider(string name, Transform parent, float min, float max, float value)
        {
            var root = CreateRect(name, parent);
            var slider = root.gameObject.AddComponent<Slider>();

            var bg = CreatePanel("Background", root, new Color(0.10f, 0.10f, 0.12f, 1f));
            Place(bg.rectTransform, new Vector2(0, 0.35f), new Vector2(1, 0.65f), Vector2.zero, Vector2.zero);

            var fillArea = CreateRect("Fill Area", root);
            Place(fillArea, new Vector2(0, 0.35f), new Vector2(1, 0.65f), new Vector2(0, 0), new Vector2(-10, 0));
            var fill = CreatePanel("Fill", fillArea, AccentColor);
            Place(fill.rectTransform, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(10, 0));

            var handleArea = CreateRect("Handle Slide Area", root);
            Place(handleArea, Vector2.zero, Vector2.one, new Vector2(10, 0), new Vector2(-10, 0));
            var handle = CreatePanel("Handle", handleArea, Color.white);
            Place(handle.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(-10, 0), new Vector2(10, 0));

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            return slider;
        }
    }
}
