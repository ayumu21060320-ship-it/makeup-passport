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

            // 3D の顔・光・顔を映すカメラ・審査の写真を撮るカメラ
            CreateLight();
            root.faceModel = CreateFaceModel();
            var viewCamera = CreateViewCamera();
            root.photoBooth = CreatePhotoBooth();

            // メイク画面の UI は EditUI にまとめる（審査の演出のあいだは丸ごと隠す）
            var editUI = UIFactory.Stretch(UIFactory.CreateRect("EditUI", canvas));
            var bg = UIFactory.CreatePanel("Background", editUI, new Color(0.10f, 0.10f, 0.12f, 1f));
            UIFactory.Stretch(bg.rectTransform);
            bg.raycastTarget = false;

            root.paintView = BuildFaceView(editUI, viewCamera);
            root.topBar = BuildTopBar(editUI);
            root.toolbar = BuildToolbar(editUI);
            BuildRightPanel(editUI, out root.passportView, out root.passportCard, out root.layerPanel);
            BuildBottomBar(editUI, out root.shadePalette, out root.brushSettingsUI, out root.submitButton);
            root.requestUI = BuildRequestPanel(canvas);
            root.targetZoom = BuildTargetZoom(canvas);
            root.judgeResult = BuildJudgeResult(canvas);

            // 審査の場面（歩く・見比べる・スタンプ／水をかける）
            root.inspection = InspectionAreaBuilder.Build(canvas, editUI.gameObject, root.judgeResult);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            Selection.activeGameObject = root.gameObject;
            Debug.Log("[Makeup] シーンを作りました: " + ScenePath + "  再生ボタンで動かせます。");
        }

        // ---------------- カメラ・EventSystem・Canvas ----------------

        /// <summary>画面全体のカメラ。UI の後ろを塗りつぶすだけで、3D の物は映さない（顔は FaceViewCamera が映す）</summary>
        static void CreateCamera()
        {
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.cullingMask = 0;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.10f, 0.12f, 1f);
            cam.transform.position = new Vector3(0, 0, -10);
        }

        // ---------------- 3D の顔 ----------------

        const string FaceMaterialPath = "Assets/Materials/FaceSkin.mat";

        static void CreateLight()
        {
            // 斜め上・やや右から当てる光（審査の写真も同じ光で撮る）。
            // 真正面から強く当てると顔が白く飛び、テカりも目立って見づらいので、角度をつけて弱めにする
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.85f;
            light.shadows = LightShadows.None;
            light.transform.rotation = Quaternion.Euler(35f, -30f, 0f);

            // まわりからの弱い光（影の側が真っ黒にならないように）
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.38f, 0.38f, 0.38f, 1f);
            RenderSettings.skybox = null;
        }

        static FaceModel CreateFaceModel()
        {
            // Assets/Models に MakeHuman のモデルがあればそれを使う。無ければ仮の頭
            var real = CreateMakeHumanFaceModel();
            if (real != null) return real;

            var go = new GameObject("FaceModel");
            go.transform.localScale = PlaceholderHead.DefaultScale; // 仮の頭の形（縦長・奥行き少なめ）
            go.AddComponent<MeshFilter>(); // メッシュは再生したときに仮の頭を作って入れる
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = GetOrCreateFaceMaterial();
            var model = go.AddComponent<FaceModel>();
            model.faceRenderer = renderer;
            return model;
        }

        /// <summary>
        /// Assets/Models の中の MakeHuman のモデル（FBX）を置いて、化粧をする顔にする。
        /// 体のメッシュは「ファイル名 + Mesh」という名前（MakeHuman の書き出しの決まり）。肌の画像はその材質の画像。
        /// 見つからなければ null（仮の頭を使う）
        /// </summary>
        static FaceModel CreateMakeHumanFaceModel()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null) continue;
                string bodyName = asset.name + "Mesh";
                SkinnedMeshRenderer body = null;
                foreach (var r in asset.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (r.name == bodyName) body = r;
                if (body == null || !(body.sharedMaterial != null && body.sharedMaterial.mainTexture is Texture2D)) continue;

                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                go.name = "FaceModel";
                var model = go.AddComponent<FaceModel>();
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (r.name == bodyName) model.faceRenderer = r;
                model.faceTexture = (Texture2D)model.faceRenderer.sharedMaterial.mainTexture;
                // 肌の画像の名前から性別を決める（MakeHuman の肌は male / female が名前に入っている）
                string tex = model.faceTexture.name.ToLowerInvariant();
                model.sex = tex.Contains("female") ? "F" : tex.Contains("male") ? "M" : "F";
                Debug.Log($"[Makeup] 顔のモデルに {path} を使います（肌の画像 {model.faceTexture.name}、性別 {model.sex}）");
                return model;
            }
            return null;
        }

        /// <summary>顔の材質（Unity に最初から入っているシェーダーを使う。テカりは控えめ）</summary>
        static Material GetOrCreateFaceMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(FaceMaterialPath);
            if (mat != null) return mat;

            bool urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
            var shader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            mat = new Material(shader) { name = "FaceSkin" };
            mat.SetFloat(urp ? "_Smoothness" : "_Glossiness", 0.15f);
            Directory.CreateDirectory(Path.GetDirectoryName(FaceMaterialPath));
            AssetDatabase.CreateAsset(mat, FaceMaterialPath);
            AssetDatabase.SaveAssets();
            return mat;
        }

        /// <summary>中央に出す顔を映すカメラ（少し遠くから狭い画角で、ゆがみの少ない見た目にする）</summary>
        static Camera CreateViewCamera()
        {
            var cam = new GameObject("FaceViewCamera").AddComponent<Camera>();
            cam.fieldOfView = 25f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.20f, 0.21f, 0.24f, 1f);
            cam.transform.position = new Vector3(0f, 0.05f, -5f);
            cam.depth = -10; // 画面全体のカメラより先に描く
            return cam;
        }

        /// <summary>
        /// 審査の写真を撮るカメラ。真正面から、遠近感なし（Orthographic）で撮る。
        /// 構図は、仮の頭の写真の中で、目・眉・口などが部位マスクの仮の矩形の位置に来るように合わせてある。
        /// </summary>
        static PhotoBooth CreatePhotoBooth()
        {
            var cam = new GameObject("PhotoCamera").AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 1.25f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.80f, 0.84f, 0.88f, 1f); // パスポート写真の背景の色
            cam.transform.position = new Vector3(0f, 0.125f, -5f);
            cam.enabled = false; // 撮るときだけ PhotoBooth が動かす
            var booth = cam.gameObject.AddComponent<PhotoBooth>();
            booth.photoCamera = cam;
            return booth;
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

        // ---------------- 中央：顔の表示 ----------------

        static ModelPaintView BuildFaceView(RectTransform canvas, Camera viewCamera)
        {
            var area = UIFactory.CreateRect("FaceArea", canvas);
            UIFactory.Place(area, Vector2.zero, Vector2.one, new Vector2(ToolbarW, BottomBarH), new Vector2(-RightPanelW, -TopBarH));

            var face = UIFactory.CreateRawImage("FaceView", area);
            face.rectTransform.anchorMin = face.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            face.rectTransform.sizeDelta = new Vector2(FaceSize, FaceSize);
            face.color = new Color(0.3f, 0.3f, 0.3f, 1f); // 再生するまでは灰色の四角
            var view = face.gameObject.AddComponent<ModelPaintView>();
            view.viewCamera = viewCamera;

            view.brushCursor = UIFactory.CreateRawImage("BrushCursor", face.transform);
            view.brushCursor.raycastTarget = false;

            // 顔を回すボタン（顔の左上に縦に並べる）
            view.turnLeftButton = TurnButton(area, "左へ", 0);
            view.frontButton = TurnButton(area, "正面", 1);
            view.turnRightButton = TurnButton(area, "右へ", 2);

            var hint = UIFactory.CreateText("Hint", area, "右ドラッグでも回せます", 16, TextAnchor.MiddleLeft);
            UIFactory.PlaceTopLeft(hint.rectTransform, 12, 12 + 3 * 48, 220, 24);
            return view;
        }

        static Button TurnButton(Transform parent, string label, int index)
        {
            var b = UIFactory.CreateButton(label, parent, label, 18);
            UIFactory.PlaceTopLeft((RectTransform)b.transform, 12, 12 + index * 48, 90, 40);
            return b;
        }

        // ---------------- 上：元に戻す・やり直し・全消去・残り時間 ----------------

        static TopBarUI BuildTopBar(RectTransform canvas)
        {
            var bar = UIFactory.CreatePanel("TopBar", canvas, UIFactory.PanelColor);
            UIFactory.Place(bar.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -TopBarH), Vector2.zero);
            var ui = bar.gameObject.AddComponent<TopBarUI>();

            ui.undoButton = TopButton(bar.transform, "元に戻す", 20);
            ui.redoButton = TopButton(bar.transform, "やり直し", 180);
            ui.clearButton = TopButton(bar.transform, "この化粧を落とす", 340, 200);

            var title = UIFactory.CreateText("Title", bar.transform, "メイク編集", 26);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(-200, 0), new Vector2(200, 0));

            ui.timerText = UIFactory.CreateText("Timer", bar.transform, "残り 05:00", 30, TextAnchor.MiddleRight);
            UIFactory.Place(ui.timerText.rectTransform, new Vector2(1, 0), Vector2.one, new Vector2(-300, 0), new Vector2(-24, 0));
            ui.moneyText = UIFactory.CreateText("Money", bar.transform, "所持金 ¥0", 26, TextAnchor.MiddleRight);
            UIFactory.Place(ui.moneyText.rectTransform, new Vector2(1, 0), Vector2.one, new Vector2(-640, 0), new Vector2(-320, 0));
            return ui;
        }

        static Button TopButton(Transform parent, string label, float x, float width = 150)
        {
            var b = UIFactory.CreateButton(label, parent, label);
            UIFactory.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(x, 10), new Vector2(x + width, -10));
            return b;
        }

        // ---------------- 左：ツールバー ----------------

        static ToolbarUI BuildToolbar(RectTransform canvas)
        {
            var bar = UIFactory.CreatePanel("Toolbar", canvas, UIFactory.PanelColor);
            UIFactory.Place(bar.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(0, BottomBarH), new Vector2(ToolbarW, -TopBarH));
            var ui = bar.gameObject.AddComponent<ToolbarUI>();

            const float step = 45f, height = 40f; // 化粧品 13 個＋道具 5 個が入るように詰める
            float y = 8f;

            // 上：化粧品（塗る順番どおり）
            var cosmetics = CosmeticCatalog.CreateDefault();
            ui.cosmeticButtons = new Button[cosmetics.Count];
            for (int i = 0; i < cosmetics.Count; i++)
            {
                string label = CosmeticCatalog.ShortName(cosmetics[i].name);
                var b = UIFactory.CreateButton(label, bar.transform, label, 15);
                UIFactory.PlaceTopLeft((RectTransform)b.transform, 8, y, ToolbarW - 16, height);
                ui.cosmeticButtons[i] = b;
                y += step;
            }

            // 区切り
            var line = UIFactory.CreatePanel("Separator", bar.transform, new Color(1, 1, 1, 0.2f));
            UIFactory.PlaceTopLeft(line.rectTransform, 12, y - 3, ToolbarW - 24, 2);
            y += 4f;

            // 下：道具（ぼかしはフェーズ2なので押せない）
            var tools = new (ToolType type, string label)[]
            {
                (ToolType.Eraser, "メイク落とし"), (ToolType.Eyedropper, "スポイト"),
                (ToolType.LiftTape, "リフトテープ"), (ToolType.EyeTape, "アイテープ"), (ToolType.Blur, "ぼかし"),
            };
            var list = new List<ToolbarUI.ToolButton>();
            foreach (var t in tools)
            {
                var b = UIFactory.CreateButton(t.label, bar.transform, t.label, 15);
                UIFactory.PlaceTopLeft((RectTransform)b.transform, 8, y, ToolbarW - 16, height);
                list.Add(new ToolbarUI.ToolButton { tool = t.type, button = b });
                y += step;
            }
            ui.buttons = list.ToArray();
            return ui;
        }

        // ---------------- 右：パスポート写真（上）とレイヤーパネル（下） ----------------

        static void BuildRightPanel(RectTransform canvas, out PassportView passport, out PassportCardUI card, out LayerPanelUI layers)
        {
            var panel = UIFactory.CreatePanel("RightPanel", canvas, UIFactory.PanelColor);
            UIFactory.Place(panel.rectTransform, new Vector2(1, 0), Vector2.one, new Vector2(-RightPanelW, BottomBarH), new Vector2(0, -TopBarH));

            // 上半分：お手本（似せる顔の写真だけ。名前などの欄は依頼の画面と審査の場面に出す）
            var top = UIFactory.CreateRect("TargetArea", panel.transform);
            UIFactory.Place(top, new Vector2(0, 0.5f), Vector2.one, Vector2.zero, Vector2.zero);
            var title = UIFactory.CreateText("Title", top, "お手本（この顔に似せる）", 22);
            UIFactory.PlaceTopLeft(title.rectTransform, 0, 6, RightPanelW, 30);
            var photo = UIFactory.CreateRawImage("TargetPhoto", top);
            photo.rectTransform.anchorMin = photo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            photo.rectTransform.anchoredPosition = new Vector2(0, -4);
            photo.rectTransform.sizeDelta = new Vector2(330, 330);
            photo.color = new Color(0.3f, 0.3f, 0.3f, 1f);
            passport = photo.gameObject.AddComponent<PassportView>(); // 押すと拡大（スポイトのときは色を拾う）
            var hint = UIFactory.CreateText("Hint", top, "押すと大きく表示（スポイトのときは色を拾う）", 15);
            hint.color = new Color(0.75f, 0.75f, 0.8f);
            UIFactory.Place(hint.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 2), new Vector2(0, 26));
            card = null;

            // 下半分：化粧ごとの表示（レイヤーは化粧品ごとに自動で分かれる）
            var bottom = UIFactory.CreatePanel("LayerPanel", panel.transform, new Color(0.13f, 0.14f, 0.16f, 1f));
            UIFactory.Place(bottom.rectTransform, Vector2.zero, new Vector2(1, 0.5f), new Vector2(6, 6), new Vector2(-6, -4));
            layers = bottom.gameObject.AddComponent<LayerPanelUI>();

            var header = UIFactory.CreateText("Header", bottom.transform, "化粧ごとの表示", 20, TextAnchor.MiddleLeft);
            UIFactory.PlaceTopLeft(header.rectTransform, 10, 4, 300, 30);

            var opLabel = UIFactory.CreateText("OpacityLabel", bottom.transform, "濃さ", 18, TextAnchor.MiddleLeft);
            UIFactory.PlaceTopLeft(opLabel.rectTransform, 10, 38, 90, 30);
            layers.opacitySlider = UIFactory.CreateSlider("OpacitySlider", bottom.transform, 0, 100, 100);
            UIFactory.PlaceTopLeft((RectTransform)layers.opacitySlider.transform, 100, 38, 250, 30);
            layers.opacityValue = UIFactory.CreateText("OpacityValue", bottom.transform, "100 %", 18, TextAnchor.MiddleRight);
            UIFactory.PlaceTopLeft(layers.opacityValue.rectTransform, 350, 38, 85, 30);

            var list = UIFactory.CreateRect("Rows", bottom.transform);
            UIFactory.Place(list, Vector2.zero, Vector2.one, new Vector2(6, 4), new Vector2(-6, -74));
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 3;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layers.rowContainer = list;
        }

        // ---------------- 下：色パレット・スライダー・審査へ送る ----------------

        static void BuildBottomBar(RectTransform canvas, out ShadePaletteUI palette, out BrushSettingsUI sliders, out Button submit)
        {
            var bar = UIFactory.CreatePanel("BottomBar", canvas, UIFactory.PanelColor);
            UIFactory.Place(bar.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, BottomBarH));

            // 今の化粧品の色番（実行中に化粧品に合わせてボタンが作られる）
            palette = bar.gameObject.AddComponent<ShadePaletteUI>();
            palette.titleText = UIFactory.CreateText("Title", bar.transform, "ファンデーションの色", 18, TextAnchor.MiddleLeft);
            UIFactory.PlaceTopLeft(palette.titleText.rectTransform, 24, 2, 400, 26);
            palette.swatchContainer = UIFactory.CreateRect("Shades", bar.transform);
            UIFactory.PlaceTopLeft(palette.swatchContainer, 24, 30, 400, 140);
            var grid = palette.swatchContainer.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(44, 64);
            grid.spacing = new Vector2(6, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 8;

            // 2色を混ぜる：1色目・2色目の枠と、割合のスライダー
            var mixLabel = UIFactory.CreateText("MixLabel", bar.transform, "混ぜる", 18, TextAnchor.MiddleLeft);
            UIFactory.PlaceTopLeft(mixLabel.rectTransform, 440, 2, 100, 26);
            palette.firstSlot = UIFactory.CreateButton("FirstSlot", bar.transform, "", 14);
            UIFactory.PlaceTopLeft((RectTransform)palette.firstSlot.transform, 440, 30, 56, 44);
            palette.secondSlot = UIFactory.CreateButton("SecondSlot", bar.transform, "2色目", 14);
            UIFactory.PlaceTopLeft((RectTransform)palette.secondSlot.transform, 504, 30, 56, 44);
            palette.clearMixButton = UIFactory.CreateButton("ClearMix", bar.transform, "混ぜない", 14);
            UIFactory.PlaceTopLeft((RectTransform)palette.clearMixButton.transform, 568, 30, 80, 44);
            palette.mixSlider = UIFactory.CreateSlider("MixSlider", bar.transform, 0, 100, 50);
            UIFactory.PlaceTopLeft((RectTransform)palette.mixSlider.transform, 440, 80, 140, 28);
            palette.mixValue = UIFactory.CreateText("MixValue", bar.transform, "", 14, TextAnchor.MiddleLeft);
            UIFactory.PlaceTopLeft(palette.mixValue.rectTransform, 584, 80, 70, 28);

            // 今の色と、その名前
            palette.currentColor = UIFactory.CreatePanel("CurrentColor", bar.transform, Color.white);
            UIFactory.PlaceTopLeft(palette.currentColor.rectTransform, 440, 114, 40, 56);
            palette.currentColor.raycastTarget = false;
            palette.colorName = UIFactory.CreateText("ColorName", bar.transform, "", 14, TextAnchor.MiddleLeft);
            UIFactory.PlaceTopLeft(palette.colorName.rectTransform, 486, 114, 170, 56);
            palette.colorName.horizontalOverflow = HorizontalWrapMode.Wrap;

            // スライダー
            sliders = bar.gameObject.AddComponent<BrushSettingsUI>();
            sliders.sizeSlider = SliderRow(bar.transform, "ブラシサイズ", 0, out sliders.sizeValue);
            sliders.flowSlider = SliderRow(bar.transform, "濃さ（フロー）", 1, out sliders.flowValue);
            sliders.hardnessSlider = SliderRow(bar.transform, "硬さ", 2, out sliders.hardnessValue);

            // 審査へ送る
            submit = UIFactory.CreateButton("SubmitButton", bar.transform, "審査へ送る", 32);
            ((Image)submit.targetGraphic).color = new Color(0.25f, 0.55f, 0.35f, 1f);
            UIFactory.Place((RectTransform)submit.transform, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-330, 30), new Vector2(-30, -30));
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

        // ---------------- お手本を大きく見る窓 ----------------

        static TargetZoomUI BuildTargetZoom(RectTransform canvas)
        {
            var holder = UIFactory.CreateRect("TargetZoom", canvas);
            UIFactory.Stretch(holder);
            var ui = holder.gameObject.AddComponent<TargetZoomUI>();

            // 後ろを暗くする。暗い所を押しても閉じる
            var dim = UIFactory.CreatePanel("Panel", holder, new Color(0, 0, 0, 0.75f));
            UIFactory.Stretch(dim.rectTransform);
            ui.panel = dim.gameObject;
            ui.backgroundButton = dim.gameObject.AddComponent<Button>();
            ui.backgroundButton.transition = Selectable.Transition.None;

            var title = UIFactory.CreateText("Title", dim.transform, "お手本（この顔に似せる）", 28);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchoredPosition = new Vector2(0, 450);
            title.rectTransform.sizeDelta = new Vector2(800, 40);

            ui.image = UIFactory.CreateRawImage("BigPhoto", dim.transform);
            ui.image.rectTransform.anchorMin = ui.image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            ui.image.rectTransform.anchoredPosition = new Vector2(0, 10);
            ui.image.rectTransform.sizeDelta = new Vector2(840, 840);
            ui.view = ui.image.gameObject.AddComponent<PassportView>(); // 大きいほうでもスポイトで色を拾える

            ui.closeButton = UIFactory.CreateButton("Close", dim.transform, "閉じる", 24);
            var cr = (RectTransform)ui.closeButton.transform;
            cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.anchoredPosition = new Vector2(560, 400);
            cr.sizeDelta = new Vector2(160, 60);

            dim.gameObject.SetActive(false);
            return ui;
        }

        // ---------------- 依頼が来たときの画面 ----------------

        static RequestUI BuildRequestPanel(RectTransform canvas)
        {
            var holder = UIFactory.CreateRect("Request", canvas);
            UIFactory.Stretch(holder);
            var ui = holder.gameObject.AddComponent<RequestUI>();

            // 後ろを暗くして、メイク画面を押せなくする
            var dim = UIFactory.CreatePanel("Panel", holder, new Color(0, 0, 0, 0.75f));
            UIFactory.Stretch(dim.rectTransform);
            ui.panel = dim.gameObject;

            var box = UIFactory.CreatePanel("Box", dim.transform, UIFactory.PanelColor);
            box.rectTransform.anchorMin = box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            box.rectTransform.sizeDelta = new Vector2(1240, 680);

            var title = UIFactory.CreateText("Title", box.transform, "依頼が来た", 44);
            UIFactory.PlaceTopLeft(title.rectTransform, 0, 20, 1240, 60);
            var sub = UIFactory.CreateText("Sub", box.transform, "この偽造パスポートの写真に似せてほしい、という依頼だ", 22);
            sub.color = new Color(0.8f, 0.8f, 0.85f);
            UIFactory.PlaceTopLeft(sub.rectTransform, 0, 82, 1240, 30);

            // 左：依頼人が持ってきたパスポート
            var cardArea = UIFactory.CreateRect("CardArea", box.transform);
            UIFactory.PlaceTopLeft(cardArea, 30, 130, 620, 440);
            ui.passportCard = PassportCardUI.Create(cardArea, 600, 423);

            // 右：ひとこと・報酬・時間・難しさ
            ui.messageText = UIFactory.CreateText("Message", box.transform, "", 28, TextAnchor.UpperLeft);
            UIFactory.PlaceTopLeft(ui.messageText.rectTransform, 690, 140, 520, 120);
            ui.messageText.horizontalOverflow = HorizontalWrapMode.Wrap;
            ui.detailText = UIFactory.CreateText("Detail", box.transform, "", 30, TextAnchor.UpperLeft);
            UIFactory.PlaceTopLeft(ui.detailText.rectTransform, 690, 280, 520, 160);
            ui.progressText = UIFactory.CreateText("Progress", box.transform, "", 20, TextAnchor.MiddleLeft);
            ui.progressText.color = new Color(0.8f, 0.8f, 0.85f);
            UIFactory.PlaceTopLeft(ui.progressText.rectTransform, 30, 610, 700, 40);

            ui.acceptButton = UIFactory.CreateButton("Accept", box.transform, "引き受ける", 30);
            ((Image)ui.acceptButton.targetGraphic).color = new Color(0.25f, 0.55f, 0.35f, 1f);
            UIFactory.PlaceTopLeft((RectTransform)ui.acceptButton.transform, 690, 470, 300, 90);
            ui.refuseButton = UIFactory.CreateButton("Refuse", box.transform, "断る", 26);
            UIFactory.PlaceTopLeft((RectTransform)ui.refuseButton.transform, 1010, 470, 200, 90);

            dim.gameObject.SetActive(false);
            return ui;
        }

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
