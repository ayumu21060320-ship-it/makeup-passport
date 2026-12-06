using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Makeup.EditorTools
{
    /// <summary>
    /// 審査の場面（床・ブース・審査官・客の体・ゲート・水しぶき・演出用カメラ・セリフの帯）を組み立てる。
    /// MakeupSceneSetup から呼ばれる。今は仮の形（箱・カプセル・球）で、本物のモデルが来たら差し替える。
    /// 場所はメイク用の頭やカメラから離れた所（Origin）に作る。
    /// </summary>
    public static class InspectionAreaBuilder
    {
        static readonly Vector3 Origin = new Vector3(40f, 0f, 0f);
        const string MaterialFolder = "Assets/Materials/Inspection";

        public static InspectionSequence Build(RectTransform canvas, GameObject editUI, JudgeResultUI judgeResult)
        {
            var root = new GameObject("InspectionArea");
            root.transform.position = Origin;
            var seq = root.AddComponent<InspectionSequence>();
            seq.editUI = editUI;
            seq.judgeResult = judgeResult;
            var models = LoadModelSettings(); // 審査官・警備員のモデル（無ければ仮の形）

            // ---- 床・待ち線・ゲート ----
            Box("Floor", root.transform, new Vector3(0f, -0.05f, 1f), new Vector3(10f, 0.1f, 18f), Mat("Floor", new Color(0.22f, 0.22f, 0.21f)));
            Box("WaitLine", root.transform, new Vector3(0f, 0.005f, -1.2f), new Vector3(1.6f, 0.01f, 0.08f), Mat("WaitLine", new Color(0.55f, 0.45f, 0.08f)));
            var gateMat = Mat("Gate", new Color(0.38f, 0.38f, 0.40f));
            Box("GatePostL", root.transform, new Vector3(1.6f, 0.6f, 4.8f), new Vector3(0.25f, 1.2f, 0.6f), gateMat);
            Box("GatePostR", root.transform, new Vector3(3.2f, 0.6f, 4.8f), new Vector3(0.25f, 1.2f, 0.6f), gateMat);
            Box("BackWall", root.transform, new Vector3(-1.5f, 1.6f, 6.5f), new Vector3(7f, 3.2f, 0.2f), Mat("Wall", new Color(0.30f, 0.31f, 0.28f)));
            Sign3D("HallSign", root.transform, new Vector3(-1.5f, 2.75f, 6.38f), "入国審査  IMMIGRATION", 0.09f, new Color(0.1f, 0.15f, 0.3f));

            // ---- 審査ブース（レーン 4）：カウンター・ガラスの仕切り・機械 ----
            Booth(root.transform, 0f, "4", true);
            // 隣のブース（レーン 3。飾り）
            Booth(root.transform, -3.3f, "3", false);

            // ---- 別室の扉（左の壁）と警備員（失敗のときだけ出てくる） ----
            Box("SideWall", root.transform, new Vector3(-5.0f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f), Mat("Wall", new Color(0.30f, 0.31f, 0.28f)));
            Box("DetentionDoor", root.transform, new Vector3(-4.88f, 1.05f, -0.5f), new Vector3(0.06f, 2.1f, 1.2f), Mat("Door", new Color(0.28f, 0.06f, 0.06f)));
            Box("DoorSign", root.transform, new Vector3(-4.86f, 2.35f, -0.5f), new Vector3(0.04f, 0.3f, 1.0f), Mat("DoorSign", new Color(0.55f, 0.50f, 0.15f)));
            seq.detentionDoor = Point("DoorPoint", root.transform, new Vector3(-4.6f, 0f, -0.5f));
            if (models.guardModel != null)
            {
                var guardMat = Mat("GuardModelUniform", models.guardColor);
                seq.guardLeft = SpawnModel("GuardLeft", root.transform, models.guardModel, guardMat, models.height, Vector3.zero, 0f).transform;
                seq.guardRight = SpawnModel("GuardRight", root.transform, models.guardModel, guardMat, models.height, Vector3.zero, 0f).transform;
                seq.guardLeft.gameObject.SetActive(false);
                seq.guardRight.gameObject.SetActive(false);
            }
            else
            {
                var guardMat = Mat("GuardUniform", new Color(0.10f, 0.10f, 0.12f));
                seq.guardLeft = Guard("GuardLeft", root.transform, guardMat);
                seq.guardRight = Guard("GuardRight", root.transform, guardMat);
            }

            // ---- 審査官（ブースの中。客の方 = -Z を向く） ----
            if (models.inspectorModel != null)
            {
                var model = SpawnModel("Inspector", root.transform, models.inspectorModel, Mat("InspectorModelUniform", models.inspectorColor),
                                       models.height, new Vector3(0f, 0f, 3.0f), 180f);
                seq.inspectorPoser = model.GetComponent<HumanoidPoser>();
                Transform head = HumanoidPoser.FindHead(model) ?? FindChildContaining(model.transform, "head");
                if (head == null)
                {
                    head = Point("HeadPoint", model.transform, Vector3.zero);
                    head.position = model.transform.position + Vector3.up * (models.height - 0.12f);
                }
                seq.inspectorHead = head;
            }
            else
            {
                BuildPlaceholderInspector(root.transform, seq);
            }

            BuildCustomer(root.transform, seq);
            return FinishBuild(canvas, root, seq);
        }

        static void BuildPlaceholderInspector(Transform root, InspectionSequence seq)
        {
            var uniform = Mat("InspectorUniform", new Color(0.12f, 0.16f, 0.28f));
            var inspector = new GameObject("Inspector").transform;
            inspector.SetParent(root, false);
            inspector.localPosition = new Vector3(0f, 0f, 3.0f);
            Prim(PrimitiveType.Capsule, "Body", inspector, new Vector3(0f, 0.85f, 0f), new Vector3(0.75f, 0.85f, 0.55f), uniform);
            var iHead = Prim(PrimitiveType.Sphere, "Head", inspector, new Vector3(0f, 1.95f, 0f), new Vector3(0.36f, 0.42f, 0.38f), Mat("InspectorSkin", new Color(0.86f, 0.70f, 0.58f)));
            Prim(PrimitiveType.Cube, "Badge", inspector, new Vector3(-0.17f, 1.38f, -0.26f), new Vector3(0.08f, 0.1f, 0.02f), Mat("Badge", new Color(0.85f, 0.7f, 0.25f)));
            Prim(PrimitiveType.Cube, "Patch", inspector, new Vector3(0.38f, 1.45f, 0f), new Vector3(0.02f, 0.12f, 0.1f), Mat("Badge", new Color(0.85f, 0.7f, 0.25f)));
            Prim(PrimitiveType.Cube, "Cap", inspector, new Vector3(0f, 2.18f, -0.03f), new Vector3(0.42f, 0.1f, 0.46f), uniform);
            Prim(PrimitiveType.Cube, "CapBrim", inspector, new Vector3(0f, 2.14f, -0.24f), new Vector3(0.36f, 0.03f, 0.18f), uniform);
            seq.inspectorHead = iHead.transform;
        }

        static void BuildCustomer(Transform root, InspectionSequence seq)
        {
            // ---- 客の体（頭は演出の始めに、化粧した頭をここに付ける） ----
            var customer = new GameObject("Customer").transform;
            customer.SetParent(root, false);
            customer.localPosition = new Vector3(0f, 0f, -7f);
            Prim(PrimitiveType.Capsule, "Body", customer, new Vector3(0f, 0.78f, 0f), new Vector3(0.6f, 0.78f, 0.42f), Mat("CustomerClothes", new Color(0.55f, 0.25f, 0.22f)));
            var neck = new GameObject("HeadAnchor").transform;
            neck.SetParent(customer, false);
            neck.localPosition = new Vector3(0f, 1.72f, 0f);
            seq.customer = customer;
            seq.headAnchor = neck;

            seq.startPoint = Point("StartPoint", root, new Vector3(0f, 0f, -7f));
            seq.boothPoint = Point("BoothPoint", root, new Vector3(0f, 0f, 1.05f));
            seq.exitPoint = Point("ExitPoint", root, new Vector3(2.4f, 0f, 9f));
        }

        static InspectionSequence FinishBuild(RectTransform canvas, GameObject root, InspectionSequence seq)
        {
            // ---- 審査官が掲げるパスポート（机の上 → 顔の横に持ち上げて、写真と客の顔を見比べる） ----
            seq.passportProp = PassportProp(root.transform, new Vector3(0.3f, 1.13f, 2.3f));
            // 掲げる位置は、審査官の顔の右前（客の側）
            var hold = Point("PassportHoldPoint", root.transform, Vector3.zero);
            hold.position = seq.inspectorHead.position + new Vector3(0.35f, 0.02f, -0.45f);
            seq.passportHoldPoint = hold;

            // ---- 水しぶき（ガラスの仕切りの上を越えて、客の顔へ） ----
            seq.waterSplash = CreateWater(root.transform, new Vector3(0.25f, 2.25f, 2.35f), new Vector3(0f, 1.72f, 1.05f));

            // ---- 天井の冷たい蛍光灯（審査の場面だけ点く。まわりは闇） ----
            seq.areaLights = CreateAreaLights(root.transform);

            // ---- 演出用のカメラ（ふだんは止めておく） ----
            var cam = new GameObject("CutsceneCamera").AddComponent<Camera>();
            cam.transform.SetParent(root.transform, false);
            cam.transform.localPosition = new Vector3(2.4f, 1.9f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.005f, 0.005f, 0.005f); // 霧と同じ闇
            cam.nearClipPlane = 0.05f;
            cam.depth = 10; // 画面全体のカメラより手前に描く
            cam.enabled = false;
            seq.cutsceneCamera = cam;

            // ---- 演出の UI（セリフ・パスポート・スタンプ） ----
            BuildCutsceneUI(canvas, seq);
            return seq;
        }

        static void BuildCutsceneUI(RectTransform canvas, InspectionSequence seq)
        {
            var holder = UIFactory.CreateRect("CutsceneUI", canvas);
            UIFactory.Stretch(holder);
            holder.SetSiblingIndex(canvas.childCount - 2); // 結果の窓より後ろに置く

            // セリフの帯（画面の下）
            var band = UIFactory.CreatePanel("CaptionPanel", holder, new Color(0, 0, 0, 0.65f));
            UIFactory.Place(band.rectTransform, new Vector2(0.1f, 0f), new Vector2(0.9f, 0f), new Vector2(0, 40), new Vector2(0, 140));
            seq.captionPanel = band.gameObject;
            seq.captionText = UIFactory.CreateText("Caption", band.transform, "", 36);
            UIFactory.Stretch(seq.captionText.rectTransform);

            // 審査官が見ているパスポート（右上。顔写真のページ）
            var pass = UIFactory.CreateRect("PassportPanel", holder);
            UIFactory.Place(pass, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-660, -470), new Vector2(-40, -40));
            seq.passportCard = PassportCardUI.Create(pass, 600, 423);
            seq.passportPanel = pass.gameObject;

            // 「入国許可」のスタンプ（画面の真ん中、少し傾ける）
            var stamp = UIFactory.CreatePanel("StampPanel", holder, new Color(1f, 1f, 1f, 0.85f));
            stamp.rectTransform.anchorMin = stamp.rectTransform.anchorMax = new Vector2(0.5f, 0.55f);
            stamp.rectTransform.sizeDelta = new Vector2(520, 200);
            stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, 12f);
            var frame = stamp.gameObject.AddComponent<Outline>();
            frame.effectColor = new Color(0.8f, 0.1f, 0.1f);
            frame.effectDistance = new Vector2(8, -8);
            var stampText = UIFactory.CreateText("Text", stamp.transform, "入国許可", 96);
            stampText.color = new Color(0.8f, 0.1f, 0.1f);
            stampText.font = UIFactory.HeadingFont;
            UIFactory.Stretch(stampText.rectTransform);
            seq.stampPanel = stamp.gameObject;

            // 画面を暗くする黒い板（連れて行かれたあと。セリフの帯より後ろ）
            var fade = UIFactory.CreatePanel("FadePanel", holder, new Color(0, 0, 0, 0));
            UIFactory.Stretch(fade.rectTransform);
            fade.transform.SetAsFirstSibling();
            fade.raycastTarget = false;
            seq.fadePanel = fade;
        }

        /// <summary>
        /// 審査ブース1つ。カウンター・ガラスの仕切り（下にパスポートを渡す隙間）・左右の仕切り・後ろの壁、
        /// レーン番号の札、指紋を読む台・顔を撮るカメラ・マイク・審査官の画面。x はブースの真ん中の位置
        /// </summary>
        static void Booth(Transform parent, float x, string lane, bool withEquipment)
        {
            var booth = new GameObject("Booth" + lane).transform;
            booth.SetParent(parent, false);
            booth.localPosition = new Vector3(x, 0f, 0f);

            var body = Mat("BoothPanel", new Color(0.42f, 0.43f, 0.40f));       // くすんだ灰色の板
            var trim = Mat("BoothTrim", new Color(0.30f, 0.32f, 0.36f));   // 縁・柱
            var top = Mat("CounterTop", new Color(0.30f, 0.28f, 0.25f));   // カウンターの天板

            Box("Counter", booth, new Vector3(0f, 0.55f, 2.1f), new Vector3(2.6f, 1.1f, 0.7f), body);
            Box("CounterTop", booth, new Vector3(0f, 1.12f, 2.05f), new Vector3(2.7f, 0.04f, 0.85f), top);
            Box("SideL", booth, new Vector3(-1.4f, 1.3f, 3.0f), new Vector3(0.1f, 2.6f, 2.0f), body);
            Box("SideR", booth, new Vector3(1.4f, 1.3f, 3.0f), new Vector3(0.1f, 2.6f, 2.0f), body);
            Box("Back", booth, new Vector3(0f, 1.3f, 3.95f), new Vector3(2.9f, 2.6f, 0.1f), body);
            Box("Roof", booth, new Vector3(0f, 2.62f, 3.0f), new Vector3(2.9f, 0.06f, 2.0f), trim);

            // ガラスの仕切り（カウンターとの間に、パスポートを渡す隙間を空ける）と枠
            Box("Glass", booth, new Vector3(0f, 1.68f, 2.0f), new Vector3(2.6f, 0.75f, 0.02f), GlassMaterial());
            Box("GlassFrameTop", booth, new Vector3(0f, 2.06f, 2.0f), new Vector3(2.7f, 0.04f, 0.05f), trim);
            Box("GlassPostL", booth, new Vector3(-1.33f, 1.68f, 2.0f), new Vector3(0.05f, 0.8f, 0.05f), trim);
            Box("GlassPostR", booth, new Vector3(1.33f, 1.68f, 2.0f), new Vector3(0.05f, 0.8f, 0.05f), trim);

            // レーン番号の札（黄色い丸に黒い数字）
            var plate = Prim(PrimitiveType.Cylinder, "LanePlate", booth, new Vector3(-0.9f, 2.4f, 1.98f), new Vector3(0.36f, 0.01f, 0.36f), Mat("LanePlate", new Color(0.98f, 0.82f, 0.1f)));
            plate.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Sign3D("LaneNumber", booth, new Vector3(-0.9f, 2.4f, 1.96f), lane, 0.2f, Color.black);

            if (!withEquipment) return;

            // 指紋を読む台（客の側。上が緑に光る）
            Box("FingerprintScanner", booth, new Vector3(0.55f, 1.2f, 1.82f), new Vector3(0.22f, 0.1f, 0.18f), Mat("Device", new Color(0.85f, 0.85f, 0.83f)));
            Box("ScannerGlass", booth, new Vector3(0.55f, 1.255f, 1.82f), new Vector3(0.14f, 0.01f, 0.1f), Mat("ScannerLight", new Color(0.2f, 0.9f, 0.4f)));
            // 顔を撮るカメラ（スタンドの上で、客の方を向く）
            var dark = Mat("DeviceDark", new Color(0.12f, 0.12f, 0.14f));
            Prim(PrimitiveType.Cylinder, "CameraPole", booth, new Vector3(-0.55f, 1.6f, 2.15f), new Vector3(0.03f, 0.45f, 0.03f), dark);
            Box("FaceCamera", booth, new Vector3(-0.55f, 2.1f, 2.1f), new Vector3(0.22f, 0.12f, 0.12f), dark);
            var lens = Prim(PrimitiveType.Cylinder, "Lens", booth, new Vector3(-0.55f, 2.1f, 2.02f), new Vector3(0.07f, 0.02f, 0.07f), Mat("Lens", new Color(0.05f, 0.05f, 0.08f)));
            lens.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // マイク（細い首の先に赤い頭）
            var mic = Prim(PrimitiveType.Cylinder, "MicNeck", booth, new Vector3(0.15f, 1.3f, 2.2f), new Vector3(0.015f, 0.18f, 0.015f), dark);
            mic.transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);
            Prim(PrimitiveType.Sphere, "MicHead", booth, new Vector3(0.15f, 1.47f, 2.12f), new Vector3(0.06f, 0.06f, 0.06f), Mat("MicRed", new Color(0.8f, 0.15f, 0.12f)));
            // 審査官の画面（内側。少し傾ける）
            var monitor = Box("Monitor", booth, new Vector3(-0.15f, 1.35f, 2.55f), new Vector3(0.5f, 0.32f, 0.04f), dark);
            monitor.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
        }

        /// <summary>ガラス（半透明。Unity に最初から入っている Standard の「Fade」の設定）</summary>
        static Material GlassMaterial()
        {
            string path = MaterialFolder + "/Glass.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            bool urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
            mat = new Material(Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard")) { name = "Glass" };
            mat.color = new Color(0.8f, 0.9f, 0.95f, 0.18f);
            if (urp)
            {
                mat.SetFloat("_Surface", 1f); // 半透明
                mat.SetOverrideTag("RenderType", "Transparent");
            }
            else
            {
                mat.SetFloat("_Mode", 2f); // Fade
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.EnableKeyword("_ALPHABLEND_ON");
            }
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.SetFloat("_Glossiness", 0.9f);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>
        /// 審査官が持つパスポート（紺色の表紙＋中の顔写真のページ）。
        /// 写真の面（Photo）は客の側（-Z）を向き、演出の始めにお手本の写真を貼る
        /// </summary>
        static Transform PassportProp(Transform parent, Vector3 pos)
        {
            var prop = new GameObject("PassportProp").transform;
            prop.SetParent(parent, false);
            prop.localPosition = pos;
            Box("Cover", prop, new Vector3(0f, 0f, 0.004f), new Vector3(0.2f, 0.14f, 0.008f), Mat("PassportCover", new Color(0.12f, 0.14f, 0.32f)));
            var page = GameObject.CreatePrimitive(PrimitiveType.Quad);
            page.name = "Page";
            Object.DestroyImmediate(page.GetComponent<Collider>());
            page.transform.SetParent(prop, false);
            page.transform.localScale = new Vector3(0.19f, 0.13f, 1f);
            page.GetComponent<Renderer>().sharedMaterial = Mat("PassportPage", new Color(0.95f, 0.91f, 0.89f));
            var photo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            photo.name = "Photo";
            Object.DestroyImmediate(photo.GetComponent<Collider>());
            photo.transform.SetParent(prop, false);
            photo.transform.localPosition = new Vector3(-0.055f, -0.005f, -0.001f);
            photo.transform.localScale = new Vector3(0.05f, 0.067f, 1f);
            photo.GetComponent<Renderer>().sharedMaterial = PhotoMaterial();
            prop.localRotation = Quaternion.Euler(80f, 0f, 0f); // 最初は机の上に寝かせておく
            return prop;
        }

        static Material PhotoMaterial()
        {
            string path = MaterialFolder + "/PassportPhoto.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            bool urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
            mat = new Material(Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Texture")) { name = "PassportPhoto" };
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        /// <summary>立体の文字（看板・レーン番号）。Unity に入っている標準の書体を使う</summary>
        static void Sign3D(string name, Transform parent, Vector3 pos, string text, float size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var tm = go.AddComponent<TextMesh>();
            var font = UIFactory.PrintFont;
            tm.font = font;
            tm.text = text;
            tm.fontSize = 64;
            tm.characterSize = size * 0.15f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        // ---------------- 人のモデル（Human Character Dummy など） ----------------

        const string ModelSettingsPath = "Assets/Settings/InspectionModels.asset";

        /// <summary>モデルの設定を読む（無ければ作る）。空の欄は、名前に Dummy が付く人型のモデルを探して入れる</summary>
        static InspectionModelSettings LoadModelSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<InspectionModelSettings>(ModelSettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<InspectionModelSettings>();
                Directory.CreateDirectory(Path.GetDirectoryName(ModelSettingsPath));
                AssetDatabase.CreateAsset(settings, ModelSettingsPath);
            }
            if (settings.inspectorModel == null || settings.guardModel == null)
            {
                var found = FindDummyModel();
                if (found != null)
                {
                    if (settings.inspectorModel == null) settings.inspectorModel = found;
                    if (settings.guardModel == null) settings.guardModel = found;
                    EditorUtility.SetDirty(settings);
                    AssetDatabase.SaveAssets();
                    Debug.Log("[Makeup] 審査官・警備員のモデルに " + AssetDatabase.GetAssetPath(found) + " を使います（変えるときは " + ModelSettingsPath + "）");
                }
                else
                {
                    Debug.Log("[Makeup] 名前に Dummy が付く人のモデルが見つからないので、審査官・警備員は仮の形で作ります");
                }
            }
            return settings;
        }

        /// <summary>名前に Dummy が付くモデルを探す。プレハブ・人型（Humanoid）を優先する</summary>
        static GameObject FindDummyModel()
        {
            GameObject best = null;
            int bestScore = -1;
            foreach (string filter in new[] { "Dummy t:Prefab", "Dummy t:Model" })
            {
                foreach (string guid in AssetDatabase.FindAssets(filter))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (go == null || go.GetComponentInChildren<Renderer>(true) == null) continue;
                    var anim = go.GetComponentInChildren<Animator>(true);
                    int score = (filter.EndsWith("Prefab") ? 1 : 0) + (anim != null && anim.avatar != null && anim.avatar.isHuman ? 2 : 0);
                    if (score > bestScore) { best = go; bestScore = score; }
                }
            }
            return best;
        }

        /// <summary>人のモデルを置く：背の高さを合わせ、制服の色にし、当たり判定を外し、姿勢を付ける部品を足す</summary>
        static GameObject SpawnModel(string name, Transform parent, GameObject prefab, Material uniform, float height, Vector3 localPos, float yaw)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            // 背の高さを合わせる（足元を床に）
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                if (b.size.y > 0.01f) go.transform.localScale *= height / b.size.y;
                b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                go.transform.position += Vector3.up * (parent.position.y + localPos.y - b.min.y);
            }

            // 全部の材質を制服の色にする
            foreach (var r in renderers)
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = uniform;
                r.sharedMaterials = mats;
            }

            foreach (var col in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            go.AddComponent<HumanoidPoser>();
            return go;
        }

        static Transform FindChildContaining(Transform root, string part)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.ToLowerInvariant().Contains(part)) return t;
            return null;
        }

        /// <summary>警備員（黒い制服・帽子）。最初は隠しておく</summary>
        static Transform Guard(string name, Transform parent, Material uniform)
        {
            var g = new GameObject(name).transform;
            g.SetParent(parent, false);
            Prim(PrimitiveType.Capsule, "Body", g, new Vector3(0f, 0.9f, 0f), new Vector3(0.8f, 0.9f, 0.55f), uniform);
            Prim(PrimitiveType.Sphere, "Head", g, new Vector3(0f, 2.0f, 0f), new Vector3(0.36f, 0.42f, 0.38f), Mat("GuardSkin", new Color(0.78f, 0.62f, 0.50f)));
            Prim(PrimitiveType.Cube, "Cap", g, new Vector3(0f, 2.23f, 0f), new Vector3(0.42f, 0.1f, 0.46f), uniform);
            g.gameObject.SetActive(false);
            return g;
        }

        // ---------------- 水しぶき ----------------

        static ParticleSystem CreateWater(Transform parent, Vector3 from, Vector3 target)
        {
            var go = new GameObject("WaterSplash");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = from;
            go.transform.localRotation = Quaternion.LookRotation(target - from);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.5f;
            main.startLifetime = 1.0f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 6.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
            main.startColor = new Color(0.75f, 0.88f, 1f, 0.85f);
            main.gravityModifier = 0.9f;
            main.maxParticles = 800;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 900f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 9f;
            shape.radius = 0.04f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = WaterMaterial();
            return ps;
        }

        static Material WaterMaterial()
        {
            string path = MaterialFolder + "/Water.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            bool urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
            mat = new Material(Shader.Find(urp ? "Universal Render Pipeline/Particles/Unlit" : "Particles/Standard Unlit")) { name = "Water" };
            mat.color = new Color(0.75f, 0.88f, 1f, 0.85f);
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        // ---------------- 部品を作る小さな関数 ----------------

        /// <summary>単色の材質（無ければ作って保存する）</summary>
        /// <summary>
        /// 天井の蛍光灯。ブースの前（客の立つ所）・ブースの中（審査官）・待ち線・ゲート・別室の扉の上だけを照らす。
        /// 見える蛍光灯の管（光る白い棒）も付ける
        /// </summary>
        static Light[] CreateAreaLights(Transform root)
        {
            var cold = new Color(0.82f, 0.93f, 1f);
            var lights = new[]
            {
                AreaLight("BoothFrontLight", root, new Vector3(0f, 3.0f, 0.9f), 95f, 7f, 2.0f, cold),                        // 客の立つ所：一番明るい
                AreaLight("BoothInsideLight", root, new Vector3(0f, 2.55f, 2.9f), 110f, 5f, 1.2f, new Color(0.80f, 1f, 0.86f)), // 審査官：少し緑がかった光
                AreaLight("QueueLight", root, new Vector3(0f, 3.2f, -3.5f), 90f, 7f, 0.9f, cold),                           // 歩いてくる所：暗め
                AreaLight("GateLight", root, new Vector3(2.4f, 3.2f, 5.5f), 90f, 7f, 0.8f, cold),                           // ゲート：暗め
                AreaLight("DoorLight", root, new Vector3(-4.2f, 2.9f, -0.5f), 80f, 5f, 0.9f, new Color(1f, 0.35f, 0.30f)),   // 別室の扉：赤っぽく
            };
            // 見える蛍光灯の管
            var tube = Mat("FluorescentTube", new Color(0.9f, 0.95f, 1f));
            tube.EnableKeyword("_EMISSION");
            tube.SetColor("_EmissionColor", new Color(0.9f, 0.95f, 1f) * 1.5f);
            Box("TubeBoothFront", root, new Vector3(0f, 3.05f, 0.9f), new Vector3(1.2f, 0.04f, 0.08f), tube);
            Box("TubeQueue", root, new Vector3(0f, 3.25f, -3.5f), new Vector3(1.2f, 0.04f, 0.08f), tube);
            Box("TubeGate", root, new Vector3(2.4f, 3.25f, 5.5f), new Vector3(1.2f, 0.04f, 0.08f), tube);
            foreach (var l in lights) l.enabled = false; // メイク中は消しておく（LightingRig が点ける）
            return lights;
        }

        static Light AreaLight(string name, Transform root, Vector3 localPos, float angle, float range, float intensity, Color color)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.localPosition = localPos;
            l.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // 真下へ
            l.type = LightType.Spot;
            l.spotAngle = angle;
            l.range = range;
            l.intensity = intensity;
            l.color = color;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.8f;
            return l;
        }

        static Material Mat(string name, Color color)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null)
            {
                if (mat.color != color) { mat.color = color; EditorUtility.SetDirty(mat); } // 色を変えたときは、作り直すと合わせる
                return mat;
            }
            bool urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null;
            mat = new Material(Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard")) { name = name };
            mat.color = color;
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
            => Prim(PrimitiveType.Cube, name, parent, pos, size, mat);

        static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>()); // 当たり判定は要らない（顔の塗りの邪魔をしないように）
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static Transform Point(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }
    }
}
