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

            // ---- 床・ブース・ゲート ----
            Box("Floor", root.transform, new Vector3(0f, -0.05f, 1f), new Vector3(10f, 0.1f, 18f), Mat("Floor", new Color(0.55f, 0.56f, 0.58f)));
            var boothMat = Mat("Booth", new Color(0.20f, 0.28f, 0.42f));
            Box("Desk", root.transform, new Vector3(0f, 0.55f, 2.1f), new Vector3(2.6f, 1.1f, 0.7f), boothMat);
            Box("BoothBack", root.transform, new Vector3(0f, 1.3f, 3.9f), new Vector3(3.2f, 2.6f, 0.2f), boothMat);
            Box("BoothSideL", root.transform, new Vector3(-1.5f, 1.3f, 3.0f), new Vector3(0.2f, 2.6f, 1.8f), boothMat);
            var gateMat = Mat("Gate", new Color(0.75f, 0.75f, 0.78f));
            Box("GatePostL", root.transform, new Vector3(1.6f, 0.6f, 4.8f), new Vector3(0.25f, 1.2f, 0.6f), gateMat);
            Box("GatePostR", root.transform, new Vector3(3.2f, 0.6f, 4.8f), new Vector3(0.25f, 1.2f, 0.6f), gateMat);
            Box("Sign", root.transform, new Vector3(0f, 2.9f, 3.75f), new Vector3(2.4f, 0.45f, 0.05f), Mat("Sign", new Color(0.85f, 0.7f, 0.2f)));

            // ---- 別室の扉（左の壁）と警備員（失敗のときだけ出てくる） ----
            Box("SideWall", root.transform, new Vector3(-5.0f, 1.5f, 0f), new Vector3(0.2f, 3f, 10f), Mat("Wall", new Color(0.70f, 0.70f, 0.66f)));
            Box("DetentionDoor", root.transform, new Vector3(-4.88f, 1.05f, -0.5f), new Vector3(0.06f, 2.1f, 1.2f), Mat("Door", new Color(0.45f, 0.12f, 0.12f)));
            Box("DoorSign", root.transform, new Vector3(-4.86f, 2.35f, -0.5f), new Vector3(0.04f, 0.3f, 1.0f), Mat("DoorSign", new Color(0.9f, 0.85f, 0.2f)));
            seq.detentionDoor = Point("DoorPoint", root.transform, new Vector3(-4.6f, 0f, -0.5f));
            var guardMat = Mat("GuardUniform", new Color(0.10f, 0.10f, 0.12f));
            seq.guardLeft = Guard("GuardLeft", root.transform, guardMat);
            seq.guardRight = Guard("GuardRight", root.transform, guardMat);

            // ---- 審査官（ブースの中。客の方 = -Z を向く） ----
            var uniform = Mat("InspectorUniform", new Color(0.12f, 0.16f, 0.28f));
            var inspector = new GameObject("Inspector").transform;
            inspector.SetParent(root.transform, false);
            inspector.localPosition = new Vector3(0f, 0f, 3.0f);
            Prim(PrimitiveType.Capsule, "Body", inspector, new Vector3(0f, 0.85f, 0f), new Vector3(0.75f, 0.85f, 0.55f), uniform);
            var iHead = Prim(PrimitiveType.Sphere, "Head", inspector, new Vector3(0f, 1.95f, 0f), new Vector3(0.36f, 0.42f, 0.38f), Mat("InspectorSkin", new Color(0.86f, 0.70f, 0.58f)));
            Prim(PrimitiveType.Cube, "Cap", inspector, new Vector3(0f, 2.18f, -0.03f), new Vector3(0.42f, 0.1f, 0.46f), uniform);
            Prim(PrimitiveType.Cube, "CapBrim", inspector, new Vector3(0f, 2.14f, -0.24f), new Vector3(0.36f, 0.03f, 0.18f), uniform);
            seq.inspectorHead = iHead.transform;

            // ---- 客の体（頭は演出の始めに、化粧した頭をここに付ける） ----
            var customer = new GameObject("Customer").transform;
            customer.SetParent(root.transform, false);
            customer.localPosition = new Vector3(0f, 0f, -7f);
            Prim(PrimitiveType.Capsule, "Body", customer, new Vector3(0f, 0.78f, 0f), new Vector3(0.6f, 0.78f, 0.42f), Mat("CustomerClothes", new Color(0.55f, 0.25f, 0.22f)));
            var neck = new GameObject("HeadAnchor").transform;
            neck.SetParent(customer, false);
            neck.localPosition = new Vector3(0f, 1.72f, 0f);
            seq.customer = customer;
            seq.headAnchor = neck;

            seq.startPoint = Point("StartPoint", root.transform, new Vector3(0f, 0f, -7f));
            seq.boothPoint = Point("BoothPoint", root.transform, new Vector3(0f, 0f, 1.05f));
            seq.exitPoint = Point("ExitPoint", root.transform, new Vector3(2.4f, 0f, 9f));

            // ---- 水しぶき（審査官の手元から客の顔へ） ----
            seq.waterSplash = CreateWater(root.transform, new Vector3(0.25f, 1.55f, 2.4f), new Vector3(0f, 1.72f, 1.05f));

            // ---- 演出用のカメラ（ふだんは止めておく） ----
            var cam = new GameObject("CutsceneCamera").AddComponent<Camera>();
            cam.transform.SetParent(root.transform, false);
            cam.transform.localPosition = new Vector3(2.4f, 1.9f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.32f, 0.36f, 0.42f);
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

            // 審査官が見ているパスポート（右上）
            var pass = UIFactory.CreatePanel("PassportPanel", holder, new Color(0.18f, 0.22f, 0.35f, 1f));
            UIFactory.Place(pass.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-380, -420), new Vector2(-40, -40));
            var passTitle = UIFactory.CreateText("Title", pass.transform, "PASSPORT", 24);
            UIFactory.PlaceTopLeft(passTitle.rectTransform, 0, 8, 340, 30);
            seq.passportImage = UIFactory.CreateRawImage("Photo", pass.transform);
            UIFactory.PlaceTopLeft(seq.passportImage.rectTransform, 30, 46, 280, 280);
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
            UIFactory.Stretch(stampText.rectTransform);
            seq.stampPanel = stamp.gameObject;

            // 画面を暗くする黒い板（連れて行かれたあと。セリフの帯より後ろ）
            var fade = UIFactory.CreatePanel("FadePanel", holder, new Color(0, 0, 0, 0));
            UIFactory.Stretch(fade.rectTransform);
            fade.transform.SetAsFirstSibling();
            fade.raycastTarget = false;
            seq.fadePanel = fade;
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
        static Material Mat(string name, Color color)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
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
