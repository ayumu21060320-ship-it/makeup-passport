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
        const float Margin = 16f;      // 画面のふちとの間
        const float Gap = 14f;         // 枠どうしの間
        const float TopBarH = 72f;
        const float BottomBarH = 180f;
        const float ToolbarW = 210f;
        const float RightPanelW = 480f;
        const float FaceSize = 760f;
        // 上のバーの下からの、枠の並ぶ範囲
        const float ContentTop = TopBarH + Gap;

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
            var bg = UIFactory.CreatePanel("Background", editUI, UIFactory.BackgroundColor);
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
            cam.backgroundColor = UIFactory.BackgroundColor;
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
            cam.backgroundColor = UIFactory.PanelColor; // まわりの枠と同じ色にして、顔だけが浮いて見えるように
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
            var area = UIFactory.CreateFrame("FaceArea", canvas);
            UIFactory.Place(area.rectTransform, Vector2.zero, Vector2.one,
                new Vector2(Margin + ToolbarW + Gap, Margin + BottomBarH + Gap), new Vector2(-(Margin + RightPanelW + Gap), -ContentTop));
            area.raycastTarget = false;

            var face = UIFactory.CreateRawImage("FaceView", area.transform);
            face.rectTransform.anchorMin = face.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            face.rectTransform.sizeDelta = new Vector2(FaceSize, FaceSize);
            face.color = new Color(0.3f, 0.3f, 0.3f, 1f); // 再生するまでは灰色の四角
            var view = face.gameObject.AddComponent<ModelPaintView>();
            view.viewCamera = viewCamera;

            view.brushCursor = UIFactory.CreateRawImage("BrushCursor", face.transform);
            view.brushCursor.raycastTarget = false;

            // 顔を回すボタン（顔の左上に横に並べる）
            view.turnLeftButton = TurnButton(area.transform, UIFactory.Icons.TurnLeft, "左へ", 0);
            view.frontButton = TurnButton(area.transform, UIFactory.Icons.Face, "正面", 1);
            view.turnRightButton = TurnButton(area.transform, UIFactory.Icons.TurnRight, "右へ", 2);

            var hint = UIFactory.CreateCaption("Hint", area.transform, "右ドラッグでも回せます", 14);
            UIFactory.PlaceTopLeft(hint.rectTransform, 16, 62, 260, 20);
            return view;
        }

        static Button TurnButton(Transform parent, string icon, string label, int index)
        {
            var b = UIFactory.CreateIconButton(label, parent, icon, label, 15);
            UIFactory.PlaceTopLeft((RectTransform)b.transform, 16 + index * 108, 16, 100, 38);
            UnityEngine.Object.DestroyImmediate(b.transform.Find("SelectBar").gameObject); // 回すボタンには選択の印はいらない
            return b;
        }

        // ---------------- 上：元に戻す・やり直し・全消去・所持金・残り時間 ----------------

        static TopBarUI BuildTopBar(RectTransform canvas)
        {
            var bar = UIFactory.CreateRect("TopBar", canvas);
            UIFactory.Place(bar, new Vector2(0, 1), Vector2.one, new Vector2(Margin, -TopBarH), new Vector2(-Margin, 0));
            var ui = bar.gameObject.AddComponent<TopBarUI>();

            // 下のふちの赤い線
            var line = UIFactory.CreatePanel("RedLine", bar, UIFactory.AccentColor);
            UIFactory.Place(line.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 3));
            line.raycastTarget = false;

            ui.undoButton = TopButton(bar, UIFactory.Icons.Undo, "元に戻す", 0, 150);
            ui.redoButton = TopButton(bar, UIFactory.Icons.Redo, "やり直し", 160, 150);
            ui.clearButton = TopButton(bar, UIFactory.Icons.Clean, "この化粧を落とす", 320, 210);

            var title = UIFactory.CreateHeading("Title", bar, "メイク編集", 30);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(-200, 6), new Vector2(200, 0));

            // 右：「所持金 ¥12,000」「残り 04:13」。数字はタイプライター風の字で赤く
            ui.timerText = NumberText(bar, "Timer", "05:00", -10, 110);
            var timeLabel = UIFactory.CreateCaption("TimeLabel", bar, "残り", 16, TextAnchor.MiddleRight);
            UIFactory.Place(timeLabel.rectTransform, new Vector2(1, 0), Vector2.one, new Vector2(-170, 6), new Vector2(-124, 0));
            ui.moneyText = NumberText(bar, "Money", "¥0", -200, 190);
            var moneyLabel = UIFactory.CreateCaption("MoneyLabel", bar, "所持金", 16, TextAnchor.MiddleRight);
            UIFactory.Place(moneyLabel.rectTransform, new Vector2(1, 0), Vector2.one, new Vector2(-470, 6), new Vector2(-396, 0));
            return ui;
        }

        static Text NumberText(Transform parent, string name, string text, float right, float width)
        {
            var t = UIFactory.CreateText(name, parent, text, 30, TextAnchor.MiddleRight);
            t.font = UIFactory.NumberFont;
            t.color = UIFactory.AccentLightColor;
            UIFactory.Place(t.rectTransform, new Vector2(1, 0), Vector2.one, new Vector2(right - width, 6), new Vector2(right, 0));
            return t;
        }

        static Button TopButton(Transform parent, string icon, string label, float x, float width)
        {
            var b = UIFactory.CreateIconButton(label, parent, icon, label, 17);
            UIFactory.Place((RectTransform)b.transform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(x, 14), new Vector2(x + width, -8));
            UnityEngine.Object.DestroyImmediate(b.transform.Find("SelectBar").gameObject);
            return b;
        }

        // ---------------- 左：ツールバー ----------------

        static ToolbarUI BuildToolbar(RectTransform canvas)
        {
            var bar = UIFactory.CreateFrame("Toolbar", canvas);
            UIFactory.Place(bar.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(Margin, Margin), new Vector2(Margin + ToolbarW, -ContentTop));
            var ui = bar.gameObject.AddComponent<ToolbarUI>();

            const float step = 49f, height = 44f; // 化粧品 13 個＋道具 5 個が入るように詰める
            const float pad = 10f;
            float y = 8f;

            // 上：化粧品（塗る順番どおり）
            var cap = UIFactory.CreateCaption("CosmeticsCaption", bar.transform, "化粧品", 13);
            UIFactory.PlaceTopLeft(cap.rectTransform, pad + 4, y, 120, 20);
            y += 22f;
            var cosmetics = CosmeticCatalog.CreateDefault();
            ui.cosmeticButtons = new Button[cosmetics.Count];
            for (int i = 0; i < cosmetics.Count; i++)
            {
                string label = CosmeticCatalog.ShortName(cosmetics[i].name);
                var b = UIFactory.CreateIconButton(label, bar.transform, UIFactory.CosmeticIcon(cosmetics[i].name), label, 16);
                UIFactory.PlaceTopLeft((RectTransform)b.transform, pad, y, ToolbarW - pad * 2, height);
                ui.cosmeticButtons[i] = b;
                y += step;
            }

            // 下：道具（ぼかしはまだ作っていないので押せない）
            y += 4f;
            cap = UIFactory.CreateCaption("ToolsCaption", bar.transform, "道具", 13);
            UIFactory.PlaceTopLeft(cap.rectTransform, pad + 4, y, 120, 20);
            y += 22f;
            var tools = new (ToolType type, string label)[]
            {
                (ToolType.Eraser, "メイク落とし"), (ToolType.Eyedropper, "スポイト"),
                (ToolType.LiftTape, "リフトテープ"), (ToolType.EyeTape, "アイテープ"), (ToolType.Blur, "ぼかし"),
            };
            var list = new List<ToolbarUI.ToolButton>();
            foreach (var t in tools)
            {
                var b = UIFactory.CreateIconButton(t.label, bar.transform, UIFactory.ToolIcon(t.type), t.label, 16);
                UIFactory.PlaceTopLeft((RectTransform)b.transform, pad, y, ToolbarW - pad * 2, height);
                list.Add(new ToolbarUI.ToolButton { tool = t.type, button = b });
                y += step;
            }
            ui.buttons = list.ToArray();
            return ui;
        }

        // ---------------- 右：お手本の写真（上）とレイヤーパネル（下） ----------------

        static void BuildRightPanel(RectTransform canvas, out PassportView passport, out PassportCardUI card, out LayerPanelUI layers)
        {
            var panel = UIFactory.CreateFrame("RightPanel", canvas);
            UIFactory.Place(panel.rectTransform, new Vector2(1, 0), Vector2.one,
                new Vector2(-(Margin + RightPanelW), Margin + BottomBarH + Gap), new Vector2(-Margin, -ContentTop));
            const float W = RightPanelW;

            // 上：お手本（似せる顔の写真だけ。名前などの欄は依頼の画面と審査の場面に出す）。
            // 机に置いた書類の写真のように、紙のふちを付けて少し傾け、下に赤く「CONFIDENTIAL（機密）」
            var title = UIFactory.CreateCaption("Title", panel.transform, "お手本（この顔に似せる）", 14);
            UIFactory.PlaceTopLeft(title.rectTransform, 18, 12, 300, 22);

            var paper = UIFactory.CreatePanel("PhotoPaper", panel.transform, UIFactory.PaperColor);
            paper.rectTransform.anchorMin = paper.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            paper.rectTransform.sizeDelta = new Vector2(284, 324);
            paper.rectTransform.anchoredPosition = new Vector2(0, -44 - 162);
            paper.rectTransform.localRotation = Quaternion.Euler(0, 0, 1.5f);
            paper.raycastTarget = false;
            var shadow = paper.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.8f);
            shadow.effectDistance = new Vector2(6, -8);

            var photo = UIFactory.CreateRawImage("TargetPhoto", paper.transform);
            UIFactory.Place(photo.rectTransform, Vector2.zero, Vector2.one, new Vector2(12, 44), new Vector2(-12, -12));
            photo.color = new Color(0.3f, 0.3f, 0.3f, 1f);
            passport = photo.gameObject.AddComponent<PassportView>(); // 押すと拡大（スポイトのときは色を拾う）

            var stamp = UIFactory.CreateText("Confidential", paper.transform, "CONFIDENTIAL", 20);
            stamp.font = UIFactory.NumberFont;
            stamp.color = UIFactory.AccentColor;
            UIFactory.Place(stamp.rectTransform, Vector2.zero, new Vector2(1, 0), new Vector2(0, 6), new Vector2(0, 40));

            var hint = UIFactory.CreateCaption("Hint", panel.transform, "押すと大きく表示（スポイトのときは色を拾う）", 13, TextAnchor.MiddleCenter);
            UIFactory.PlaceTopLeft(hint.rectTransform, 0, 382, W, 20);
            card = null;

            // 下：化粧ごとの表示（レイヤーは化粧品ごとに自動で分かれる）。2列に並べる
            var bottom = UIFactory.CreateRect("LayerPanel", panel.transform);
            UIFactory.Place(bottom, Vector2.zero, Vector2.one, new Vector2(14, 12), new Vector2(-14, -412));
            layers = bottom.gameObject.AddComponent<LayerPanelUI>();

            var sep = UIFactory.CreatePanel("Separator", bottom, UIFactory.LineColor);
            UIFactory.Place(sep.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -1), Vector2.zero);
            sep.raycastTarget = false;

            var header = UIFactory.CreateCaption("Header", bottom, "化粧ごとの表示", 14);
            UIFactory.PlaceTopLeft(header.rectTransform, 4, 8, 200, 22);

            var opLabel = UIFactory.CreateCaption("OpacityLabel", bottom, "濃さ", 14);
            UIFactory.PlaceTopLeft(opLabel.rectTransform, 190, 8, 50, 22);
            layers.opacitySlider = UIFactory.CreateSlider("OpacitySlider", bottom, 0, 100, 100);
            UIFactory.PlaceTopLeft((RectTransform)layers.opacitySlider.transform, 236, 8, 150, 22);
            layers.opacityValue = UIFactory.CreateText("OpacityValue", bottom, "100 %", 16, TextAnchor.MiddleRight);
            layers.opacityValue.font = UIFactory.NumberFont;
            UIFactory.PlaceTopLeft(layers.opacityValue.rectTransform, 386, 8, 64, 22);

            var list = UIFactory.CreateRect("Rows", bottom);
            UIFactory.Place(list, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -38));
            var grid = list.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2((W - 28 - 6) / 2f, 33);
            grid.spacing = new Vector2(6, 4);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            layers.rowContainer = list;
        }

        // ---------------- 下：色パレット・スライダー・審査へ送る ----------------

        static void BuildBottomBar(RectTransform canvas, out ShadePaletteUI palette, out BrushSettingsUI sliders, out Button submit)
        {
            var bar = UIFactory.CreateFrame("BottomBar", canvas);
            UIFactory.Place(bar.rectTransform, Vector2.zero, new Vector2(1, 0),
                new Vector2(Margin + ToolbarW + Gap, Margin), new Vector2(-Margin, Margin + BottomBarH));

            // 今の化粧品の色番（実行中に化粧品に合わせてボタンが作られる）
            palette = bar.gameObject.AddComponent<ShadePaletteUI>();
            palette.titleText = UIFactory.CreateCaption("Title", bar.transform, "ファンデーションの色", 14);
            UIFactory.PlaceTopLeft(palette.titleText.rectTransform, 20, 10, 400, 22);
            palette.swatchContainer = UIFactory.CreateRect("Shades", bar.transform);
            UIFactory.PlaceTopLeft(palette.swatchContainer, 20, 38, 420, 130);
            var grid = palette.swatchContainer.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(46, 58);
            grid.spacing = new Vector2(6, 8);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 8;

            // 2色を混ぜる：1色目・2色目の枠と、割合のスライダー
            const float mx = 470;
            var mixLabel = UIFactory.CreateCaption("MixLabel", bar.transform, "混ぜる", 14);
            UIFactory.PlaceTopLeft(mixLabel.rectTransform, mx, 10, 100, 22);
            palette.firstSlot = UIFactory.CreateButton("FirstSlot", bar.transform, "", 13);
            UIFactory.PlaceTopLeft((RectTransform)palette.firstSlot.transform, mx, 38, 56, 44);
            palette.secondSlot = UIFactory.CreateButton("SecondSlot", bar.transform, "2色目", 13);
            UIFactory.PlaceTopLeft((RectTransform)palette.secondSlot.transform, mx + 64, 38, 56, 44);
            palette.clearMixButton = UIFactory.CreateButton("ClearMix", bar.transform, "混ぜない", 13);
            UIFactory.PlaceTopLeft((RectTransform)palette.clearMixButton.transform, mx + 128, 38, 80, 44);
            palette.mixSlider = UIFactory.CreateSlider("MixSlider", bar.transform, 0, 100, 50);
            UIFactory.PlaceTopLeft((RectTransform)palette.mixSlider.transform, mx, 88, 130, 28);
            palette.mixValue = UIFactory.CreateCaption("MixValue", bar.transform, "", 13);
            UIFactory.PlaceTopLeft(palette.mixValue.rectTransform, mx + 138, 88, 80, 28);

            // 今の色と、その名前
            palette.currentColor = UIFactory.CreatePanel("CurrentColor", bar.transform, Color.white);
            UIFactory.PlaceTopLeft(palette.currentColor.rectTransform, mx, 124, 40, 44);
            palette.currentColor.raycastTarget = false;
            palette.colorName = UIFactory.CreateText("ColorName", bar.transform, "", 14, TextAnchor.MiddleLeft);
            UIFactory.PlaceTopLeft(palette.colorName.rectTransform, mx + 48, 124, 170, 44);
            palette.colorName.horizontalOverflow = HorizontalWrapMode.Wrap;

            // 縦の区切り線
            var sep = UIFactory.CreatePanel("Separator", bar.transform, UIFactory.LineColor);
            UIFactory.PlaceTopLeft(sep.rectTransform, 710, 16, 1, BottomBarH - 32);
            sep.raycastTarget = false;

            // スライダー
            sliders = bar.gameObject.AddComponent<BrushSettingsUI>();
            sliders.sizeSlider = SliderRow(bar.transform, "ブラシサイズ", 0, out sliders.sizeValue);
            sliders.flowSlider = SliderRow(bar.transform, "濃さ（フロー）", 1, out sliders.flowValue);
            sliders.hardnessSlider = SliderRow(bar.transform, "硬さ", 2, out sliders.hardnessValue);

            // 審査へ送る（赤く目立たせる）
            submit = UIFactory.CreateAccentButton("SubmitButton", bar.transform, "審査へ送る", 34);
            UIFactory.Place((RectTransform)submit.transform, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-330, 24), new Vector2(-24, -24));
        }

        static Slider SliderRow(Transform parent, string label, int row, out Text value)
        {
            float y = 24 + row * 46;
            var t = UIFactory.CreateText(label, parent, label, 16, TextAnchor.MiddleLeft);
            t.color = UIFactory.SubTextColor;
            UIFactory.PlaceTopLeft(t.rectTransform, 740, y, 150, 36);
            var s = UIFactory.CreateSlider(label + "Slider", parent, 0, 1, 0.5f);
            UIFactory.PlaceTopLeft((RectTransform)s.transform, 890, y, 340, 36);
            value = UIFactory.CreateText(label + "Value", parent, "", 20, TextAnchor.MiddleRight);
            value.font = UIFactory.NumberFont;
            UIFactory.PlaceTopLeft(value.rectTransform, 1236, y, 90, 36);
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
