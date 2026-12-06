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

        // 画面の配置（1920x1080 基準のピクセル）。3D の部屋が画面いっぱいに映り、文字はその上に浮かぶ
        const float Edge = 48f;        // 画面のふちとの間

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
            root.lighting = CreateLights();
            root.faceModel = CreateFaceModel();
            var viewCamera = CreateViewCamera();
            root.photoBooth = CreatePhotoBooth();
            root.photoBooth.lighting = root.lighting;

            // メイク画面の UI は EditUI にまとめる（審査の演出のあいだは丸ごと隠す）
            var editUI = UIFactory.Stretch(UIFactory.CreateRect("EditUI", canvas));

            root.paintView = BuildFaceView(editUI, viewCamera);
            root.topBar = BuildTopBar(editUI, root.paintView);
            root.toolbar = BuildToolbar(editUI);
            BuildRightPanel(editUI, out root.passportView, out root.passportCard, out root.layerPanel);
            BuildBottomBar(editUI, out root.shadePalette, out root.brushSettingsUI, out root.submitButton);
            root.requestUI = BuildRequestPanel(canvas);
            root.targetZoom = BuildTargetZoom(canvas);
            root.judgeResult = BuildJudgeResult(canvas);

            // 審査の場面（歩く・見比べる・スタンプ／水をかける）
            root.inspection = InspectionAreaBuilder.Build(canvas, editUI.gameObject, root.judgeResult);
            root.lighting.inspectionLights = root.inspection.areaLights;
            root.lighting.SetMode(LightingRig.Mode.Makeup); // 蛍光灯を消しておく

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
            cam.backgroundColor = UIFactory.BackgroundColor;
            cam.transform.position = new Vector3(0, 0, -10);
        }

        // ---------------- 3D の顔 ----------------

        const string FaceMaterialPath = "Assets/Materials/FaceSkin.mat";

        /// <summary>
        /// 明かりを作る。
        /// - メイク中：暗い裏部屋。顔の左斜め上・手前の電球 1 つ（暖かい色）と、右からのとても弱い青白い光だけ
        /// - 写真と審査の場面：斜め上・やや右からの明るい光（今までの光）
        /// どちらを点けるかは LightingRig が切り替える。強さは LightingRig と各 Light の Inspector で調整できる
        /// </summary>
        static LightingRig CreateLights()
        {
            var rig = new GameObject("Lighting").AddComponent<LightingRig>();

            // 写真と審査の場面の光
            var day = new GameObject("Daylight").AddComponent<Light>();
            day.transform.SetParent(rig.transform, false);
            day.type = LightType.Directional;
            day.intensity = 0.85f;
            day.shadows = LightShadows.None;
            day.transform.rotation = Quaternion.Euler(35f, -30f, 0f);

            // メイク中の電球：顔の少し手前の上から吊るした、狭い光（頭の真ん中が 0,0,0。頭の高さが 1.9 なので、1 ≒ 12cm）
            // 顔から膝のあたりまでだけを丸く照らし、光の輪の外は闇になる
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(rig.transform, false);
            lamp.type = LightType.Spot;
            lamp.transform.position = new Vector3(-1.5f, 7.5f, -6.5f);
            lamp.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -2.5f, 0f) - lamp.transform.position);
            lamp.spotAngle = 60f;
            lamp.range = 45f;
            lamp.intensity = 3.2f;
            lamp.color = new Color(1f, 0.88f, 0.70f);
            lamp.shadows = LightShadows.Soft;
            lamp.shadowStrength = 0.85f;

            // カメラの方からの補助の光。全体を映すときはごく弱く、顔に寄ったときは強める（LightingRig.SetCloseUp）
            var fill = new GameObject("Fill").AddComponent<Light>();
            fill.transform.SetParent(rig.transform, false);
            fill.type = LightType.Directional;
            fill.intensity = 0.10f;
            fill.color = new Color(0.70f, 0.80f, 1f);
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(15f, -12f, 0f);
            rig.fillLight = fill;

            rig.daylightLights = new[] { day };
            rig.makeupLights = new[] { lamp, fill };
            RenderSettings.skybox = null;
            rig.SetMode(LightingRig.Mode.Makeup);
            return rig;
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
            cam.fieldOfView = 9f; // 顔に寄ったときの画角。全体を映すときは ModelPaintView が広げる
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.01f, 0.01f, 1f); // 部屋の奥の闇
            cam.transform.position = new Vector3(0f, 0.05f, -14f); // 遠くから狭い画角で映す（ゆがみが少ない。座った全身も入る）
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

        // ---------------- 画面いっぱい：部屋と依頼人の表示 ----------------

        static ModelPaintView BuildFaceView(RectTransform canvas, Camera viewCamera)
        {
            var face = UIFactory.CreateRawImage("FaceView", canvas);
            UIFactory.Stretch(face.rectTransform);
            face.color = new Color(0.05f, 0.05f, 0.05f, 1f); // 再生するまでは暗い四角
            var view = face.gameObject.AddComponent<ModelPaintView>();
            view.viewCamera = viewCamera;

            // 画面のふちを黒く落とす（部屋の闇を深く見せる）
            var vignette = UIFactory.CreateRawImage("Vignette", face.transform);
            UIFactory.Stretch(vignette.rectTransform);
            vignette.raycastTarget = false;
            vignette.color = new Color(0, 0, 0, 0); // 再生するまでは見えない（ScreenVignette が絵を作る）
            vignette.gameObject.AddComponent<ScreenVignette>();

            view.brushCursor = UIFactory.CreateRawImage("BrushCursor", face.transform);
            view.brushCursor.raycastTarget = false;
            return view;
        }

        // ---------------- 上：残り時間・所持金（左上）と、操作のボタン（上の真ん中） ----------------

        static TopBarUI BuildTopBar(RectTransform canvas, ModelPaintView view)
        {
            var bar = UIFactory.CreateRect("TopBar", canvas);
            UIFactory.Stretch(bar);
            var ui = bar.gameObject.AddComponent<TopBarUI>();

            // 左上：残り時間（赤く光る数字）と所持金
            var timeLabel = UIFactory.CreateText("TimeLabel", bar, "残り時間", 16, TextAnchor.MiddleLeft);
            timeLabel.color = new Color(0.55f, 0.15f, 0.18f);
            UIFactory.PlaceTopLeft(timeLabel.rectTransform, Edge, 30, 200, 22);
            ui.timerText = UIFactory.CreateText("Timer", bar, "05:00", 76, TextAnchor.MiddleLeft);
            ui.timerText.color = UIFactory.AccentLightColor;
            var glow = ui.timerText.gameObject.AddComponent<Outline>(); // 光っているように、ふちをにじませる
            glow.effectColor = new Color(1f, 0.1f, 0.2f, 0.25f);
            glow.effectDistance = new Vector2(2, -2);
            UIFactory.PlaceTopLeft(ui.timerText.rectTransform, Edge - 4, 50, 320, 84);
            var moneyLabel = UIFactory.CreateText("MoneyLabel", bar, "所持金", 22, TextAnchor.MiddleLeft);
            moneyLabel.color = UIFactory.DimTextColor;
            UIFactory.PlaceTopLeft(moneyLabel.rectTransform, Edge, 142, 90, 32);
            ui.moneyText = UIFactory.CreateText("Money", bar, "¥0", 28, TextAnchor.MiddleLeft);
            ui.moneyText.font = UIFactory.NumberFont;
            UIFactory.PlaceTopLeft(ui.moneyText.rectTransform, Edge + 82, 142, 240, 32);

            // 上の真ん中：元に戻す・やり直し・この化粧を落とす ／ 顔を回す・全体
            // （右上のお手本の写真に重ならないよう、1500 より左に収める）
            float x = 470f;
            ui.undoButton = TopButton(bar, UIFactory.Icons.Undo, "元に戻す", ref x, 140);
            ui.redoButton = TopButton(bar, UIFactory.Icons.Redo, "やり直し", ref x, 140);
            ui.clearButton = TopButton(bar, UIFactory.Icons.Clean, "この化粧を落とす", ref x, 210);
            x += 30f;
            float turnX = x;
            view.turnLeftButton = TopButton(bar, UIFactory.Icons.TurnLeft, "左へ", ref x, 100);
            view.frontButton = TopButton(bar, UIFactory.Icons.Face, "正面", ref x, 100);
            view.turnRightButton = TopButton(bar, UIFactory.Icons.TurnRight, "右へ", ref x, 100);
            view.wholeBodyButton = TopButton(bar, UIFactory.Icons.Person, "全体", ref x, 100);
            var hint = UIFactory.CreateText("Hint", bar, "右ドラッグでも回せる", 14, TextAnchor.MiddleLeft);
            hint.color = UIFactory.SubTextColor;
            UIFactory.PlaceTopLeft(hint.rectTransform, turnX + 28, 76, 300, 20);
            return ui;
        }

        static Button TopButton(Transform parent, string icon, string label, ref float x, float width)
        {
            var b = UIFactory.CreateFloatingButton(label, parent, icon, label, 18);
            UIFactory.PlaceTopLeft((RectTransform)b.transform, x, 36, width, 36);
            x += width + 6f;
            return b;
        }

        // ---------------- 左：化粧品と道具の一覧 ----------------

        static ToolbarUI BuildToolbar(RectTransform canvas)
        {
            var bar = UIFactory.CreateRect("Toolbar", canvas);
            UIFactory.Stretch(bar);
            var ui = bar.gameObject.AddComponent<ToolbarUI>();

            const float step = 32f, height = 30f, width = 300f;
            float y = 214f;

            // 化粧品（塗る順番どおり）
            Caption(bar, "化粧品", Edge, y);
            y += 26f;
            var cosmetics = CosmeticCatalog.CreateDefault();
            ui.cosmeticButtons = new Button[cosmetics.Count];
            for (int i = 0; i < cosmetics.Count; i++)
            {
                string label = CosmeticCatalog.ShortName(cosmetics[i].name);
                var b = UIFactory.CreateFloatingButton(label, bar, UIFactory.CosmeticIcon(cosmetics[i].name), label, 21);
                UIFactory.PlaceTopLeft((RectTransform)b.transform, Edge - 4, y, width, height);
                ui.cosmeticButtons[i] = b;
                y += step;
            }

            // 道具（ぼかしはまだ作っていないので押せない）
            y += 12f;
            Caption(bar, "道具", Edge, y);
            y += 26f;
            var tools = new (ToolType type, string label)[]
            {
                (ToolType.Eraser, "メイク落とし"), (ToolType.Eyedropper, "スポイト"),
                (ToolType.LiftTape, "リフトテープ"), (ToolType.EyeTape, "アイテープ"), (ToolType.Blur, "ぼかし"),
            };
            var list = new List<ToolbarUI.ToolButton>();
            foreach (var t in tools)
            {
                var b = UIFactory.CreateFloatingButton(t.label, bar, UIFactory.ToolIcon(t.type), t.label, 21);
                UIFactory.PlaceTopLeft((RectTransform)b.transform, Edge - 4, y, width, height);
                list.Add(new ToolbarUI.ToolButton { tool = t.type, button = b });
                y += step;
            }
            ui.buttons = list.ToArray();
            return ui;
        }

        /// <summary>小さな見出し（字の間を空けた、薄い色の文字）</summary>
        static Text Caption(Transform parent, string text, float x, float y, float width = 300, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = UIFactory.CreateText("Caption_" + text, parent, text, 14, align);
            t.color = UIFactory.SubTextColor;
            UIFactory.PlaceTopLeft(t.rectTransform, x, y, width, 22);
            return t;
        }

        // ---------------- 右：お手本の写真（右上）と、塗った物の一覧 ----------------

        static void BuildRightPanel(RectTransform canvas, out PassportView passport, out PassportCardUI card, out LayerPanelUI layers)
        {
            var panel = UIFactory.CreateRect("RightPanel", canvas);
            UIFactory.Stretch(panel);

            // お手本：テープで留めた写真。少し傾け、下に赤く「CONFIDENTIAL」。上に「この顔にしろ」
            const float photoX = 1920f - Edge - 300f;
            var title = UIFactory.CreateText("Title", panel, "この顔にしろ", 18, TextAnchor.MiddleLeft);
            title.color = UIFactory.DimTextColor;
            UIFactory.PlaceTopLeft(title.rectTransform, photoX, 36, 300, 26);

            var paper = UIFactory.CreatePanel("PhotoPaper", panel, new Color(0.80f, 0.76f, 0.66f, 1f));
            UIFactory.PlaceTopLeft(paper.rectTransform, photoX, 74, 290, 330);
            paper.rectTransform.localRotation = Quaternion.Euler(0, 0, -3f);
            paper.raycastTarget = false;
            var shadow = paper.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.9f);
            shadow.effectDistance = new Vector2(8, -12);

            var photo = UIFactory.CreateRawImage("TargetPhoto", paper.transform);
            UIFactory.Place(photo.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 46), new Vector2(-12, -12));
            photo.color = new Color(0.3f, 0.3f, 0.3f, 1f);
            passport = photo.gameObject.AddComponent<PassportView>(); // 押すと拡大（スポイトのときは色を拾う）

            var stamp = UIFactory.CreateText("Confidential", paper.transform, "CONFIDENTIAL", 20);
            stamp.font = UIFactory.NumberFont;
            stamp.color = new Color(0.62f, 0.06f, 0.12f);
            UIFactory.Place(stamp.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 8), new Vector2(0, 42));

            var tape = UIFactory.CreatePanel("Tape", paper.transform, new Color(0.85f, 0.82f, 0.70f, 0.55f));
            tape.raycastTarget = false;
            tape.rectTransform.anchorMin = tape.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            tape.rectTransform.sizeDelta = new Vector2(110, 30);
            tape.rectTransform.anchoredPosition = new Vector2(-10, 0);
            tape.rectTransform.localRotation = Quaternion.Euler(0, 0, 5f);

            var hint = UIFactory.CreateText("Hint", panel, "押すと大きく見られる", 14, TextAnchor.MiddleLeft);
            hint.color = UIFactory.SubTextColor;
            UIFactory.PlaceTopLeft(hint.rectTransform, photoX, 420, 300, 20);
            card = null;

            // 塗った物（レイヤーは化粧品ごとに自動で分かれる）
            var box = UIFactory.CreateRect("LayerPanel", panel);
            UIFactory.PlaceTopLeft(box, 1920f - Edge - 320f, 470, 320, 400);
            layers = box.gameObject.AddComponent<LayerPanelUI>();

            Caption(box, "塗った物", 0, 0, 120);
            var opLabel = UIFactory.CreateText("OpacityLabel", box, "濃さ", 14, TextAnchor.MiddleLeft);
            opLabel.color = UIFactory.SubTextColor;
            UIFactory.PlaceTopLeft(opLabel.rectTransform, 110, 0, 40, 22);
            layers.opacitySlider = UIFactory.CreateSlider("OpacitySlider", box, 0, 100, 100);
            UIFactory.PlaceTopLeft((RectTransform)layers.opacitySlider.transform, 150, 0, 110, 22);
            layers.opacityValue = UIFactory.CreateText("OpacityValue", box, "100 %", 16, TextAnchor.MiddleRight);
            layers.opacityValue.font = UIFactory.NumberFont;
            UIFactory.PlaceTopLeft(layers.opacityValue.rectTransform, 262, 0, 58, 22);

            var list = UIFactory.CreateRect("Rows", box);
            UIFactory.Place(list, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -30));
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 1;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layers.rowContainer = list;
        }

        // ---------------- 下：色（トレイ）・混ぜる・ブラシ・審査へ送る ----------------

        static void BuildBottomBar(RectTransform canvas, out ShadePaletteUI palette, out BrushSettingsUI sliders, out Button submit)
        {
            var bar = UIFactory.CreateRect("BottomBar", canvas);
            UIFactory.Place(bar, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 210));

            // 今の化粧品の色番（実行中に化粧品に合わせてボタンが作られる）。色は暗くせず本当の色で出す
            const float px = 420f;
            palette = bar.gameObject.AddComponent<ShadePaletteUI>();
            palette.titleText = UIFactory.CreateText("Title", bar, "ファンデーションの色", 15, TextAnchor.MiddleLeft);
            palette.titleText.color = UIFactory.SubTextColor;
            UIFactory.PlaceTopLeft(palette.titleText.rectTransform, px, 8, 400, 22);
            palette.swatchContainer = UIFactory.CreateRect("Shades", bar);
            UIFactory.PlaceTopLeft(palette.swatchContainer, px, 36, 470, 140);
            var grid = palette.swatchContainer.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(52, 58);
            grid.spacing = new Vector2(8, 10);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 8;

            // 2色を混ぜる：1色目・2色目の枠と、割合のスライダー
            const float mx = 920f;
            var mixLabel = UIFactory.CreateText("MixLabel", bar, "混ぜる", 15, TextAnchor.MiddleLeft);
            mixLabel.color = UIFactory.SubTextColor;
            UIFactory.PlaceTopLeft(mixLabel.rectTransform, mx, 8, 100, 22);
            palette.firstSlot = UIFactory.CreateButton("FirstSlot", bar, "", 13);
            UIFactory.PlaceTopLeft((RectTransform)palette.firstSlot.transform, mx, 36, 56, 44);
            palette.secondSlot = UIFactory.CreateButton("SecondSlot", bar, "2色目", 13);
            UIFactory.PlaceTopLeft((RectTransform)palette.secondSlot.transform, mx + 64, 36, 56, 44);
            palette.clearMixButton = UIFactory.CreateButton("ClearMix", bar, "混ぜない", 13);
            UIFactory.PlaceTopLeft((RectTransform)palette.clearMixButton.transform, mx + 128, 36, 84, 44);
            palette.mixSlider = UIFactory.CreateSlider("MixSlider", bar, 0, 100, 50);
            UIFactory.PlaceTopLeft((RectTransform)palette.mixSlider.transform, mx, 88, 130, 28);
            palette.mixValue = UIFactory.CreateText("MixValue", bar, "", 13, TextAnchor.MiddleLeft);
            palette.mixValue.color = UIFactory.DimTextColor;
            UIFactory.PlaceTopLeft(palette.mixValue.rectTransform, mx + 138, 88, 90, 28);

            // 今の色と、その名前
            palette.currentColor = UIFactory.CreatePanel("CurrentColor", bar, Color.white);
            UIFactory.PlaceTopLeft(palette.currentColor.rectTransform, mx, 126, 44, 44);
            palette.currentColor.raycastTarget = false;
            palette.colorName = UIFactory.CreateText("ColorName", bar, "", 14, TextAnchor.MiddleLeft);
            UIFactory.PlaceTopLeft(palette.colorName.rectTransform, mx + 52, 126, 170, 44);
            palette.colorName.horizontalOverflow = HorizontalWrapMode.Wrap;

            // ブラシ（大きさ・濃さ・硬さ）
            sliders = bar.gameObject.AddComponent<BrushSettingsUI>();
            sliders.sizeSlider = SliderRow(bar, "大きさ", 0, out sliders.sizeValue);
            sliders.flowSlider = SliderRow(bar, "濃さ", 1, out sliders.flowValue);
            sliders.hardnessSlider = SliderRow(bar, "硬さ", 2, out sliders.hardnessValue);

            // 審査へ送る（押し込む機械のボタン）。上に「終わったら押せ」
            var cap = UIFactory.CreateText("SubmitCaption", bar, "終わったら押せ", 15, TextAnchor.MiddleLeft);
            cap.color = UIFactory.SubTextColor;
            UIFactory.PlaceTopLeft(cap.rectTransform, 1920f - Edge - 300f, 30, 300, 22);
            submit = UIFactory.CreatePushButton("SubmitButton", bar, "審査へ送る", 36);
            UIFactory.PlaceTopLeft((RectTransform)submit.transform, 1920f - Edge - 300f, 58, 300, 110);
        }

        static Slider SliderRow(Transform parent, string label, int row, out Text value)
        {
            const float x = 1170f;
            float y = 30 + row * 48;
            var t = UIFactory.CreateText(label, parent, label, 17, TextAnchor.MiddleLeft);
            t.color = UIFactory.DimTextColor;
            UIFactory.PlaceTopLeft(t.rectTransform, x, y, 80, 36);
            var s = UIFactory.CreateSlider(label + "Slider", parent, 0, 1, 0.5f);
            UIFactory.PlaceTopLeft((RectTransform)s.transform, x + 80, y, 220, 36);
            value = UIFactory.CreateText(label + "Value", parent, "", 20, TextAnchor.MiddleRight);
            value.font = UIFactory.NumberFont;
            UIFactory.PlaceTopLeft(value.rectTransform, x + 300, y, 80, 36);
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

            var title = UIFactory.CreateHeading("Title", dim.transform, "お手本（この顔に似せる）", 30);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchoredPosition = new Vector2(0, 450);
            title.rectTransform.sizeDelta = new Vector2(800, 40);

            ui.image = UIFactory.CreateRawImage("BigPhoto", dim.transform);
            ui.image.rectTransform.anchorMin = ui.image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            ui.image.rectTransform.anchoredPosition = new Vector2(0, 10);
            ui.image.rectTransform.sizeDelta = new Vector2(840, 840);
            ui.view = ui.image.gameObject.AddComponent<PassportView>(); // 大きいほうでもスポイトで色を拾える
            var frame = ui.image.gameObject.AddComponent<Outline>(); // 紙のふち
            frame.effectColor = UIFactory.PaperColor;
            frame.effectDistance = new Vector2(10, -10);

            ui.closeButton = UIFactory.CreateIconButton("Close", dim.transform, UIFactory.Icons.Close, "閉じる", 22);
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

            var box = UIFactory.CreateFrame("Box", dim.transform);
            box.rectTransform.anchorMin = box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            box.rectTransform.sizeDelta = new Vector2(1240, 680);
            var redLine = UIFactory.CreatePanel("RedLine", box.transform, UIFactory.AccentColor);
            UIFactory.PlaceTopLeft(redLine.rectTransform, 0, 0, 1240, 4);

            var title = UIFactory.CreateHeading("Title", box.transform, "依頼が来た", 44);
            UIFactory.PlaceTopLeft(title.rectTransform, 0, 20, 1240, 60);
            var sub = UIFactory.CreateCaption("Sub", box.transform, "この偽造パスポートの写真に似せてほしい、という依頼だ", 20, TextAnchor.MiddleCenter);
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
            ui.progressText = UIFactory.CreateCaption("Progress", box.transform, "", 18);
            UIFactory.PlaceTopLeft(ui.progressText.rectTransform, 30, 610, 700, 40);

            ui.acceptButton = UIFactory.CreateAccentButton("Accept", box.transform, "引き受ける", 30);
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

            var box = UIFactory.CreateFrame("Box", dim.transform);
            box.rectTransform.anchorMin = box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            box.rectTransform.sizeDelta = new Vector2(820, 640);
            var redLine = UIFactory.CreatePanel("RedLine", box.transform, UIFactory.AccentColor);
            UIFactory.PlaceTopLeft(redLine.rectTransform, 0, 0, 820, 4);

            ui.verdictText = UIFactory.CreateHeading("Verdict", box.transform, "合格", 48);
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
