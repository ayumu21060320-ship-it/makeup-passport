using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Makeup.EditorTools
{
    /// <summary>
    /// メニュー「Tools/Setup Makeup Scene」で、メイク編集画面のシーンを一から作る。
    /// 作るもの: カメラ、Canvas（1920x1080 基準で拡大縮小）、EventSystem、画面の部品すべて、
    /// それらをつなぐ MakeupGameRoot。作ったシーンは Assets/Scenes/Makeup.unity に保存し、ビルド設定にも入れる。
    /// 部品の位置や色を変えたいときは、このファイルの数値を変えてメニューをもう一度実行する。
    /// </summary>
    public static class MakeupSceneSetup
    {
        const string ScenePath = "Assets/Scenes/Makeup.unity";

        // 画面の区切り（1920x1080 基準のピクセル）
        const float TopBarH = 70f;
        const float BottomBarH = 180f;
        const float ToolbarW = 140f;
        const float RightPanelW = 460f;
        const float FaceSize = 800f;

        [MenuItem("Tools/Setup Makeup Scene")]
        public static void Setup()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Setup Makeup Scene",
                    ScenePath + " はもうあります。作り直しますか？（このシーンで手で変えた所は消えます）", "作り直す", "やめる"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            CreateEventSystem();
            var canvas = CreateCanvas();
            var root = new GameObject("MakeupGame").AddComponent<MakeupGameRoot>();

            var bg = UIFactory.CreatePanel("Background", canvas, new Color(0.10f, 0.10f, 0.12f, 1f));
            UIFactory.Stretch(bg.rectTransform);
            bg.raycastTarget = false;

            root.canvasView = BuildFaceCanvas(canvas);
            root.topBar = BuildTopBar(canvas);
            root.toolbar = BuildToolbar(canvas);
            BuildRightPanel(canvas, out root.passportView, out root.layerPanel);
            BuildBottomBar(canvas, out root.palette, out root.colorPicker, out root.brushSettingsUI, out root.submitButton);
            root.judgeResult = BuildJudgeResult(canvas);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            Selection.activeGameObject = root.gameObject;
            Debug.Log("[Makeup] シーンを作りました: " + ScenePath + "  再生ボタンで動かせます。");
        }

        // ---------------- カメラ・EventSystem・Canvas ----------------

        static void CreateCamera()
        {
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.10f, 0.12f, 1f);
            cam.transform.position = new Vector3(0, 0, -10);
        }

        static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();

            // プロジェクトの入力の設定に合わせて、入力モジュールを選ぶ
#if ENABLE_LEGACY_INPUT_MANAGER
            go.AddComponent<StandaloneInputModule>();
#else
            // 新しい Input System だけが有効なプロジェクト用（パッケージが入っていれば使う）
            var type = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (type != null) go.AddComponent(type);
            else Debug.LogError("[Makeup] 入力モジュールが見つかりません。Project Settings > Player > Active Input Handling を確認してください。");
#endif
        }

        static RectTransform CreateCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform));
            go.layer = 5;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return (RectTransform)go.transform;
        }

        // ---------------- 中央：顔キャンバス ----------------

        static MakeupCanvasView BuildFaceCanvas(RectTransform canvas)
        {
            var area = UIFactory.CreateRect("FaceArea", canvas);
            UIFactory.Place(area, Vector2.zero, Vector2.one, new Vector2(ToolbarW, BottomBarH), new Vector2(-RightPanelW, -TopBarH));

            var face = UIFactory.CreateRawImage("FaceCanvas", area);
            face.rectTransform.anchorMin = face.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            face.rectTransform.sizeDelta = new Vector2(FaceSize, FaceSize);
            face.color = new Color(0.3f, 0.3f, 0.3f, 1f); // 再生するまでは灰色の四角
            var view = face.gameObject.AddComponent<MakeupCanvasView>();

            view.brushCursor = UIFactory.CreateRawImage("BrushCursor", face.transform);
            view.brushCursor.raycastTarget = false;
            return view;
        }

        // ---------------- 上：元に戻す・やり直し・全消去・残り時間 ----------------

        static TopBarUI BuildTopBar(RectTransform canvas)
        {
            var bar = UIFactory.CreatePanel("TopBar", canvas, UIFactory.PanelColor);
            UIFactory.Place(bar.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -TopBarH), Vector2.zero);
            var ui = bar.gameObject.AddComponent<TopBarUI>();

            ui.undoButton = TopButton(bar.transform, "元に戻す", 20);
            ui.redoButton = TopButton(bar.transform, "やり直し", 180);
            ui.clearButton = TopButton(bar.transform, "全消去", 340);

            var title = UIFactory.CreateText("Title", bar.transform, "メイク編集", 26);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(-200, 0), new Vector2(200, 0));

            ui.timerText = UIFactory.CreateText("Timer", bar.transform, "残り 05:00", 30, TextAnchor.MiddleRight);
            UIFactory.Place(ui.timerText.rectTransform, new Vector2(1, 0), Vector2.one, new Vector2(-300, 0), new Vector2(-24, 0));
            return ui;
        }

        static Button TopButton(Transform parent, string label, float x)
        {
            var b = UIFactory.CreateButton(label, parent, label);
            UIFactory.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(x, 10), new Vector2(x + 150, -10));
            return b;
        }

        // ---------------- 左：ツールバー ----------------

        static ToolbarUI BuildToolbar(RectTransform canvas)
        {
            var bar = UIFactory.CreatePanel("Toolbar", canvas, UIFactory.PanelColor);
            UIFactory.Place(bar.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(0, BottomBarH), new Vector2(ToolbarW, -TopBarH));
            var ui = bar.gameObject.AddComponent<ToolbarUI>();

            var tools = new (ToolType type, string label)[]
            {
                (ToolType.Brush, "ブラシ"), (ToolType.Eraser, "消しゴム"), (ToolType.Eyedropper, "スポイト"),
                (ToolType.Blur, "ぼかし"), (ToolType.Liquify, "ゆがみ"), (ToolType.Stamp, "スタンプ"),
            };
            var list = new List<ToolbarUI.ToolButton>();
            for (int i = 0; i < tools.Length; i++)
            {
                var b = UIFactory.CreateButton(tools[i].label, bar.transform, tools[i].label, 20);
                UIFactory.PlaceTopLeft((RectTransform)b.transform, 10, 12 + i * 78, ToolbarW - 20, 66);
                list.Add(new ToolbarUI.ToolButton { tool = tools[i].type, button = b });
            }
            ui.buttons = list.ToArray();
            return ui;
        }

        // ---------------- 右：パスポート写真（上）とレイヤーパネル（下） ----------------

        static void BuildRightPanel(RectTransform canvas, out PassportView passport, out LayerPanelUI layers)
        {
            var panel = UIFactory.CreatePanel("RightPanel", canvas, UIFactory.PanelColor);
            UIFactory.Place(panel.rectTransform, new Vector2(1, 0), Vector2.one, new Vector2(-RightPanelW, BottomBarH), new Vector2(0, -TopBarH));

            // 上半分：パスポート写真
            var top = UIFactory.CreateRect("PassportArea", panel.transform);
            UIFactory.Place(top, new Vector2(0, 0.5f), Vector2.one, Vector2.zero, Vector2.zero);
            var title = UIFactory.CreateText("Title", top, "パスポート写真（お手本）", 22);
            UIFactory.PlaceTopLeft(title.rectTransform, 0, 6, RightPanelW, 30);
            var photo = UIFactory.CreateRawImage("PassportPhoto", top);
            photo.rectTransform.anchorMin = photo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            photo.rectTransform.anchoredPosition = new Vector2(0, -16);
            photo.rectTransform.sizeDelta = new Vector2(350, 350);
            photo.color = new Color(0.3f, 0.3f, 0.3f, 1f);
            passport = photo.gameObject.AddComponent<PassportView>();

            // 下半分：レイヤーパネル
            var bottom = UIFactory.CreatePanel("LayerPanel", panel.transform, new Color(0.13f, 0.14f, 0.16f, 1f));
            UIFactory.Place(bottom.rectTransform, Vector2.zero, new Vector2(1, 0.5f), new Vector2(6, 6), new Vector2(-6, -4));
            layers = bottom.gameObject.AddComponent<LayerPanelUI>();

            float w = (RightPanelW - 12 - 10) / 4f;
            layers.addButton = SmallButton(bottom.transform, "追加", 5 + 0 * w, 6, w - 4, 38);
            layers.deleteButton = SmallButton(bottom.transform, "削除", 5 + 1 * w, 6, w - 4, 38);
            layers.upButton = SmallButton(bottom.transform, "上へ", 5 + 2 * w, 6, w - 4, 38);
            layers.downButton = SmallButton(bottom.transform, "下へ", 5 + 3 * w, 6, w - 4, 38);

            var opLabel = UIFactory.CreateText("OpacityLabel", bottom.transform, "不透明度", 18, TextAnchor.MiddleLeft);
            UIFactory.PlaceTopLeft(opLabel.rectTransform, 10, 50, 90, 34);
            layers.opacitySlider = UIFactory.CreateSlider("OpacitySlider", bottom.transform, 0, 100, 100);
            UIFactory.PlaceTopLeft((RectTransform)layers.opacitySlider.transform, 100, 50, 250, 34);
            layers.opacityValue = UIFactory.CreateText("OpacityValue", bottom.transform, "100 %", 18, TextAnchor.MiddleRight);
            UIFactory.PlaceTopLeft(layers.opacityValue.rectTransform, 350, 50, 85, 34);

            var list = UIFactory.CreateRect("Rows", bottom.transform);
            UIFactory.Place(list, Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -92));
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 3;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layers.rowContainer = list;
        }

        static Button SmallButton(Transform parent, string label, float x, float y, float w, float h, int fontSize = 18)
        {
            var b = UIFactory.CreateButton(label, parent, label, fontSize);
            UIFactory.PlaceTopLeft((RectTransform)b.transform, x, y, w, h);
            return b;
        }

        // ---------------- 下：色パレット・スライダー・審査へ送る ----------------

        static void BuildBottomBar(RectTransform canvas, out ColorPaletteUI palette, out ColorPickerUI picker, out BrushSettingsUI sliders, out Button submit)
        {
            var bar = UIFactory.CreatePanel("BottomBar", canvas, UIFactory.PanelColor);
            UIFactory.Place(bar.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, BottomBarH));

            var colorLabel = UIFactory.CreateText("ColorLabel", bar.transform, "色", 18, TextAnchor.MiddleLeft);
            UIFactory.PlaceTopLeft(colorLabel.rectTransform, 24, 2, 100, 26);

            // カラーピッカー（四角＝鮮やかさ×明るさ、縦の帯＝色合い）
            picker = bar.gameObject.AddComponent<ColorPickerUI>();
            picker.svSquare = UIFactory.CreateRawImage("ColorSquare", bar.transform);
            UIFactory.PlaceTopLeft(picker.svSquare.rectTransform, 24, 30, 140, 140);
            picker.svMarker = CreateMarker("ColorSquareMarker", picker.svSquare.transform, new Vector2(14, 14));
            picker.hueBar = UIFactory.CreateRawImage("HueBar", bar.transform);
            UIFactory.PlaceTopLeft(picker.hueBar.rectTransform, 172, 30, 28, 140);
            picker.hueMarker = CreateMarker("HueBarMarker", picker.hueBar.transform, new Vector2(0, 6));

            // よく使う色（2段 × 10色）
            palette = bar.gameObject.AddComponent<ColorPaletteUI>();
            var colors = ColorPaletteUI.DefaultColors;
            var swatches = new Button[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                var b = UIFactory.CreateButton("Swatch" + i, bar.transform, "");
                ((Image)b.targetGraphic).color = colors[i];
                var cb = b.colors; cb.highlightedColor = Color.white; cb.normalColor = Color.white; b.colors = cb;
                UIFactory.PlaceTopLeft((RectTransform)b.transform, 214 + (i % 10) * 29, 30 + (i / 10) * 72, 26, 68);
                swatches[i] = b;
            }
            palette.swatches = swatches;

            var prevLabel = UIFactory.CreateText("CurrentLabel", bar.transform, "今の色", 18);
            UIFactory.PlaceTopLeft(prevLabel.rectTransform, 520, 2, 100, 26);
            palette.currentColor = UIFactory.CreatePanel("CurrentColor", bar.transform, Color.white);
            UIFactory.PlaceTopLeft(palette.currentColor.rectTransform, 520, 30, 100, 140);
            palette.currentColor.raycastTarget = false;

            // スライダー
            sliders = bar.gameObject.AddComponent<BrushSettingsUI>();
            sliders.sizeSlider = SliderRow(bar.transform, "ブラシサイズ", 0, out sliders.sizeValue);
            sliders.flowSlider = SliderRow(bar.transform, "不透明度（フロー）", 1, out sliders.flowValue);
            sliders.hardnessSlider = SliderRow(bar.transform, "硬さ", 2, out sliders.hardnessValue);

            // 審査へ送る
            submit = UIFactory.CreateButton("SubmitButton", bar.transform, "審査へ送る", 32);
            ((Image)submit.targetGraphic).color = new Color(0.25f, 0.55f, 0.35f, 1f);
            UIFactory.Place((RectTransform)submit.transform, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-330, 30), new Vector2(-30, -30));
        }

        /// <summary>カラーピッカーの今の位置を示す印（白い枠の四角）。size の 0 は親いっぱい</summary>
        static RectTransform CreateMarker(string name, Transform parent, Vector2 size)
        {
            var outer = UIFactory.CreatePanel(name, parent, Color.white);
            outer.raycastTarget = false;
            var rt = outer.rectTransform;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            var inner = UIFactory.CreatePanel("Inner", rt, Color.black);
            inner.raycastTarget = false;
            UIFactory.Place(inner.rectTransform, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2));
            inner.color = new Color(0, 0, 0, 0.6f);
            return rt;
        }

        static Slider SliderRow(Transform parent, string label, int row, out Text value)
        {
            float y = 16 + row * 52;
            var t = UIFactory.CreateText(label, parent, label, 20, TextAnchor.MiddleLeft);
            UIFactory.PlaceTopLeft(t.rectTransform, 660, y, 200, 40);
            var s = UIFactory.CreateSlider(label + "Slider", parent, 0, 1, 0.5f);
            UIFactory.PlaceTopLeft((RectTransform)s.transform, 860, y, 520, 40);
            value = UIFactory.CreateText(label + "Value", parent, "", 20, TextAnchor.MiddleRight);
            UIFactory.PlaceTopLeft(value.rectTransform, 1390, y, 100, 40);
            return s;
        }

        // ---------------- 判定結果の窓 ----------------

        static JudgeResultUI BuildJudgeResult(RectTransform canvas)
        {
            var holder = UIFactory.CreateRect("JudgeResult", canvas);
            UIFactory.Stretch(holder);
            var ui = holder.gameObject.AddComponent<JudgeResultUI>();

            // 後ろを暗くして、ほかのボタンを押せなくする
            var dim = UIFactory.CreatePanel("Panel", holder, new Color(0, 0, 0, 0.6f));
            UIFactory.Stretch(dim.rectTransform);
            ui.panel = dim.gameObject;

            var box = UIFactory.CreatePanel("Box", dim.transform, UIFactory.PanelColor);
            box.rectTransform.anchorMin = box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            box.rectTransform.sizeDelta = new Vector2(820, 640);

            ui.verdictText = UIFactory.CreateText("Verdict", box.transform, "合格", 48);
            UIFactory.PlaceTopLeft(ui.verdictText.rectTransform, 0, 24, 820, 70);

            ui.detailText = UIFactory.CreateText("Detail", box.transform, "", 24, TextAnchor.UpperLeft);
            UIFactory.PlaceTopLeft(ui.detailText.rectTransform, 50, 110, 720, 400);

            ui.closeButton = UIFactory.CreateButton("CloseButton", box.transform, "メイクに戻る", 24);
            UIFactory.Place((RectTransform)ui.closeButton.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-130, 24), new Vector2(130, 84));

            dim.gameObject.SetActive(false);
            return ui;
        }

        static void AddSceneToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
