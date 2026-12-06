using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// uGUI の部品（ボタン・文字・スライダーなど）をコードで作る関数。
    /// シーン自動作成（Editor）と、実行中に作る部品（レイヤーの行）の両方で使う。
    /// 見た目は「暗い裏部屋」：画面いっぱいに 3D の部屋が映り、その上に文字が闇に浮かぶ。
    /// 枠で囲まない文字のボタン（CreateFloatingButton）が基本。選んでいる物だけ白く、左に赤い ▶ が付く。
    /// 依頼・結果などの窓だけは、黒い枠の中に出す。
    /// 画像素材は使わず、色の付いた四角と文字（フォント）だけで作る。
    /// </summary>
    public static class UIFactory
    {
        // ---------------- 色 ----------------
        public static readonly Color BackgroundColor = new Color(0.043f, 0.043f, 0.043f, 1f); // 画面の一番後ろ
        public static readonly Color PanelColor = new Color(0.071f, 0.071f, 0.071f, 1f);      // 枠の中
        public static readonly Color PanelInnerColor = new Color(0.10f, 0.10f, 0.10f, 1f);    // 枠の中の一段明るい所
        // ボタンの地の色。画面ではこれに NormalTint を掛けた色で出る（マウスを乗せるとこの色そのまま）
        public const float NormalTint = 0.75f;
        public static readonly Color ButtonColor = new Color(0.125f, 0.125f, 0.125f, 1f);
        public static readonly Color SelectedColor = new Color(0.20f, 0.05f, 0.07f, 1f);      // 選んでいるボタンの地（暗い赤）
        public static readonly Color AccentColor = new Color(0.78f, 0.06f, 0.18f, 1f);        // 赤
        public static readonly Color AccentLightColor = new Color(1f, 0.13f, 0.22f, 1f);      // 光る赤（残り時間・選んでいる印）
        public static readonly Color AccentDarkColor = new Color(0.48f, 0.05f, 0.09f, 1f);    // 暗い赤（審査へ送るボタン）
        public static readonly Color LineColor = new Color(0.17f, 0.17f, 0.17f, 1f);          // 枠線・区切り
        public static readonly Color TextColor = new Color(0.91f, 0.89f, 0.85f, 1f);          // 少し黄みのある白
        public static readonly Color DimTextColor = new Color(0.50f, 0.48f, 0.42f, 1f);       // 選んでいないボタンの文字
        public static readonly Color SubTextColor = new Color(0.42f, 0.40f, 0.35f, 1f);       // 見出し・説明などの薄い文字
        public static readonly Color PaperColor = new Color(0.91f, 0.88f, 0.80f, 1f);         // 写真のふちの紙

        // ---------------- フォント（Assets/Resources/Fonts） ----------------
        static Font bodyFont, printFont, headingFont, numberFont, iconFont, builtinFont;

        static Font Load(ref Font cache, string name)
        {
            if (cache == null) cache = Resources.Load<Font>("Fonts/" + name);
            if (cache == null)
            {
                // フォントが無いときは Unity の標準フォントで代わりに表示する
                if (builtinFont == null) builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return builtinFont;
            }
            return cache;
        }

        /// <summary>画面のふつうの文字（DotGothic16。少し荒いドットの字で、古い機械の画面のような雰囲気）</summary>
        public static Font DefaultFont => Load(ref bodyFont, "DotGothic16-Regular");
        /// <summary>印刷された文字（Zen Kaku Gothic New）。パスポート・看板など</summary>
        public static Font PrintFont => Load(ref printFont, "ZenKakuGothicNew-Regular");
        /// <summary>見出し・決定ボタンの太い文字（Zen Kaku Gothic New Black）</summary>
        public static Font HeadingFont => Load(ref headingFont, "ZenKakuGothicNew-Black");
        /// <summary>お金・時間・数値のタイプライター風の文字（Special Elite。英数字だけ。日本語は Zen Kaku で出る）</summary>
        public static Font NumberFont => Load(ref numberFont, "SpecialElite-Regular");
        /// <summary>アイコンの文字（Material Icons）。Icons の文字を入れて使う</summary>
        public static Font IconFont => Load(ref iconFont, "MaterialIcons-Regular");

        /// <summary>Material Icons の文字（アイコン1つ＝1文字）</summary>
        public static class Icons
        {
            public const string Undo = "\ue166", Redo = "\ue15a", Clean = "\uf0ff";
            public const string Visible = "\ue8f4", Hidden = "\ue8f5";
            public const string TurnLeft = "\ue419", TurnRight = "\ue41a", Face = "\ue87c";
            public const string Drop = "\ue798", Circle = "\uef4a", Edit = "\ue3c9", Grain = "\ue3ea", Brush = "\ue3ae";
            public const string Contrast = "\ueb37", Sparkle = "\ue65f", Gesture = "\ue155", Eye = "\ue417", Pen = "\ue150";
            public const string Lashes = "\ue3a3", Heart = "\ue87d", Flower = "\ue545", Eyedropper = "\ue3b8";
            public const string Tape = "\ue41c", EyeTape = "\ue260", Blur = "\ue3a5", Eraser = "\ue3f3";
            public const string Person = "\ue7fd";
            public const string Close = "\ue5cd", Check = "\ue5ca", Send = "\ue163";
        }

        /// <summary>化粧品の名前に合うアイコン（CosmeticCatalog の名前で探す）</summary>
        public static string CosmeticIcon(string name)
        {
            switch (name)
            {
                case "化粧下地": return Icons.Drop;
                case "ファンデーション": return Icons.Circle;
                case "コンシーラー": return Icons.Edit;
                case "フェイスパウダー": return Icons.Grain;
                case "フリーペイント": return Icons.Brush;
                case "シェーディング": return Icons.Contrast;
                case "ハイライト": return Icons.Sparkle;
                case "アイブロウ": return Icons.Gesture;
                case "アイシャドウ": return Icons.Eye;
                case "アイライナー": return Icons.Pen;
                case "マスカラ": return Icons.Lashes;
                case "チーク": return Icons.Flower;
                case "口紅": return Icons.Heart;
                default: return Icons.Brush;
            }
        }

        /// <summary>道具に合うアイコン</summary>
        public static string ToolIcon(ToolType tool)
        {
            switch (tool)
            {
                case ToolType.Eraser: return Icons.Eraser;
                case ToolType.Eyedropper: return Icons.Eyedropper;
                case ToolType.LiftTape: return Icons.Tape;
                case ToolType.EyeTape: return Icons.EyeTape;
                case ToolType.Blur: return Icons.Blur;
                default: return Icons.Brush;
            }
        }

        // ---------------- 置き方 ----------------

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

        // ---------------- 部品 ----------------

        public static Image CreatePanel(string name, Transform parent, Color color)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        /// <summary>枠（地の色＋細いふち線）。ふち線は Outline で描く</summary>
        public static Image CreateFrame(string name, Transform parent)
        {
            var img = CreatePanel(name, parent, PanelColor);
            var line = img.gameObject.AddComponent<Outline>();
            line.effectColor = LineColor;
            line.effectDistance = new Vector2(1, -1);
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

        /// <summary>見出しの文字（太い字）</summary>
        public static Text CreateHeading(string name, Transform parent, string text, int fontSize, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = CreateText(name, parent, text, fontSize, align);
            t.font = HeadingFont;
            return t;
        }

        /// <summary>小さな説明の文字（薄い色）</summary>
        public static Text CreateCaption(string name, Transform parent, string text, int fontSize = 14, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = CreateText(name, parent, text, fontSize, align);
            t.color = SubTextColor;
            return t;
        }

        /// <summary>アイコン1つ（Icons の文字）</summary>
        public static Text CreateIcon(string name, Transform parent, string icon, int size)
        {
            var t = CreateText(name, parent, icon, size);
            t.font = IconFont;
            return t;
        }

        public static Button CreateButton(string name, Transform parent, string label, int fontSize = 22)
        {
            var img = CreatePanel(name, parent, ButtonColor);
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            // ボタンの色は「地の色 × この色」で出る。ふだんは少し暗くして、マウスを乗せたら元の明るさにする
            colors.normalColor = new Color(NormalTint, NormalTint, NormalTint, 1f);
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.55f, 0.55f, 0.55f, 1f);
            colors.selectedColor = colors.normalColor; // 押したあとも明るいままにならないように
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            button.colors = colors;

            var text = CreateText("Label", img.transform, label, fontSize);
            Stretch(text.rectTransform);
            return button;
        }

        /// <summary>
        /// 左にアイコン、その右に名前が並ぶボタン。左のふちに選択の印（赤い縦線）が付く。
        /// 選んでいるかどうかは SetSelected で切り替える
        /// </summary>
        public static Button CreateIconButton(string name, Transform parent, string icon, string label, int fontSize = 16)
        {
            var b = CreateButton(name, parent, label, fontSize);
            var text = b.transform.Find("Label").GetComponent<Text>();
            text.alignment = TextAnchor.MiddleLeft;
            Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(42, 0), new Vector2(-4, 0));

            var ic = CreateIcon("Icon", b.transform, icon, fontSize + 6);
            ic.color = AccentLightColor;
            Place(ic.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(10, 0), new Vector2(38, 0));

            AddSelectionBar(b);
            return b;
        }

        /// <summary>
        /// 枠で囲まない、文字だけのボタン（闇に浮かぶ文字）。左から「▶（選んでいるときだけ）・アイコン・名前」。
        /// icon が null ならアイコンなし。選んでいるかどうかは SetSelected で切り替える
        /// </summary>
        public static Button CreateFloatingButton(string name, Transform parent, string icon, string label, int fontSize = 20)
        {
            var b = CreateButton(name, parent, label, fontSize);
            ((Image)b.targetGraphic).color = new Color(0, 0, 0, 0); // 地は透明（押せる範囲としてだけ使う）
            b.transition = Selectable.Transition.None;
            b.gameObject.AddComponent<FloatingHover>();

            var marker = CreateText("Marker", b.transform, "▶", fontSize - 4, TextAnchor.MiddleLeft);
            marker.color = AccentLightColor;
            Place(marker.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(0, 0), new Vector2(20, 0));
            marker.enabled = false;

            float x = 22f;
            if (icon != null)
            {
                var ic = CreateIcon("Icon", b.transform, icon, fontSize + 2);
                ic.color = SubTextColor;
                Place(ic.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(x, 0), new Vector2(x + fontSize + 6, 0));
                x += fontSize + 10;
            }

            var text = b.transform.Find("Label").GetComponent<Text>();
            text.alignment = TextAnchor.MiddleLeft;
            text.color = DimTextColor;
            Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(x, 0), Vector2.zero);
            return b;
        }

        /// <summary>ボタンの左ふちに、選んでいるときに赤くなる縦線を付ける</summary>
        public static void AddSelectionBar(Button b)
        {
            var bar = CreatePanel("SelectBar", b.transform, LineColor);
            bar.raycastTarget = false;
            Place(bar.rectTransform, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(3, 0));
        }

        /// <summary>
        /// ボタンの選択の見た目を変える。strong＝選んでいる（赤）、weak＝うっすら（メイク落とし中の化粧品など）
        /// </summary>
        public static void SetSelected(Button b, bool strong, bool weak = false)
        {
            // 文字だけのボタン：選んでいる物は白く光り、▶ と赤いアイコン。うっすらは少し明るい文字
            var marker = b.transform.Find("Marker");
            if (marker != null)
            {
                marker.GetComponent<Text>().enabled = strong;
                var lab = b.transform.Find("Label");
                if (lab != null) lab.GetComponent<Text>().color = strong ? Color.white : weak ? TextColor : DimTextColor;
                var ic = b.transform.Find("Icon");
                if (ic != null) ic.GetComponent<Text>().color = strong ? AccentLightColor : weak ? DimTextColor : SubTextColor;
                var hover = b.GetComponent<FloatingHover>();
                if (hover != null) hover.Selected = strong;
                return;
            }
            if (b.targetGraphic is Image img)
                img.color = strong ? SelectedColor : weak ? Color.Lerp(ButtonColor, SelectedColor, 0.5f) : ButtonColor;
            var bar = b.transform.Find("SelectBar");
            if (bar != null) bar.GetComponent<Image>().color = strong ? AccentColor : weak ? Color.Lerp(LineColor, AccentColor, 0.5f) : LineColor;
            var label = b.transform.Find("Label");
            if (label != null) label.GetComponent<Text>().color = strong ? Color.white : TextColor;
        }

        /// <summary>
        /// 押し込む機械のボタンのような、暗い赤のボタン（審査へ送る）。下のふちを暗くして厚みを出す
        /// </summary>
        public static Button CreatePushButton(string name, Transform parent, string label, int fontSize = 32)
        {
            var b = CreateButton(name, parent, label, fontSize);
            ((Image)b.targetGraphic).color = new Color(0.62f, 0.07f, 0.12f, 1f); // ふだんは NormalTint で暗い赤に見える
            var text = b.transform.Find("Label").GetComponent<Text>();
            text.font = HeadingFont;
            text.color = new Color(0.96f, 0.90f, 0.88f, 1f);
            var edge = CreatePanel("Edge", b.transform, new Color(0.22f, 0.02f, 0.04f, 1f));
            edge.raycastTarget = false;
            Place(edge.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 8));
            var shadow = b.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.9f);
            shadow.effectDistance = new Vector2(0, -10);
            return b;
        }

        /// <summary>赤く目立つボタン（審査へ送る・引き受けるなど）。文字は見出しの太い字</summary>
        public static Button CreateAccentButton(string name, Transform parent, string label, int fontSize = 30)
        {
            var b = CreateButton(name, parent, label, fontSize);
            ((Image)b.targetGraphic).color = new Color(0.95f, 0.08f, 0.22f, 1f); // ふだんは NormalTint で AccentColor くらいの赤に見える
            var text = b.transform.Find("Label").GetComponent<Text>();
            text.font = HeadingFont;
            text.color = Color.white;
            return b;
        }

        public static RawImage CreateRawImage(string name, Transform parent)
        {
            var rt = CreateRect(name, parent);
            return rt.gameObject.AddComponent<RawImage>();
        }

        /// <summary>横長のスライダー（細い溝・赤い塗り・赤いつまみ）</summary>
        public static Slider CreateSlider(string name, Transform parent, float min, float max, float value)
        {
            var root = CreateRect(name, parent);
            var slider = root.gameObject.AddComponent<Slider>();

            var bg = CreatePanel("Background", root, LineColor);
            Place(bg.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -3), new Vector2(0, 3));

            var fillArea = CreateRect("Fill Area", root);
            Place(fillArea, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -3), new Vector2(-8, 3));
            var fill = CreatePanel("Fill", fillArea, AccentColor);
            Place(fill.rectTransform, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(8, 0));

            var handleArea = CreateRect("Handle Slide Area", root);
            Place(handleArea, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));
            var handle = CreatePanel("Handle", handleArea, AccentLightColor);
            Place(handle.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(-8, -11), new Vector2(8, 11));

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
