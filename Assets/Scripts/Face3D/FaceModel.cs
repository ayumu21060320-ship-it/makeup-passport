using System;
using System.Collections.Generic;
using UnityEngine;

namespace Makeup
{
    /// <summary>化粧品を塗れる場所1つ分の設定（本物のモデルで、自動の場所を上書きしたいとき用）</summary>
    [Serializable]
    public class FaceAreaSetup
    {
        public PaintArea area;

        [Tooltip("塗れる場所の印（白 = 塗れる。顔のテクスチャと同じ UV の画像）。空なら自動の場所")]
        public Texture2D mask;

        [Tooltip("この化粧品を選んだときにカメラが寄る先（顔の表面に置いた空の GameObject）。空なら自動")]
        public Transform focusPoint;

        [Tooltip("寄る強さ（何倍に大きく見せるか）")]
        public float zoom = 2f;
    }

    /// <summary>
    /// 化粧をする顔のモデル。2 つの形がある。
    /// - 仮の頭：faceTexture が空のとき。UV 付きの球に仮の顔を描く（PlaceholderHead・PlaceholderImages）
    /// - 本物のモデル（MakeHuman）：faceTexture に肌のテクスチャ、faceRenderer に体の Renderer を入れる。
    ///   肌テクスチャのうち頭の部分だけを塗る（MakeHumanFaceLayout）。顔の位置・向き・大きさはメッシュから自動で求め、
    ///   メイク画面のカメラに顔が正面から映るように、モデルの向き・大きさ・位置を合わせる。
    ///
    /// 塗る画像（Document）の大きさは CropTexels の大きさ。テクスチャの中でのその位置が CropTexels。
    /// </summary>
    public class FaceModel : MonoBehaviour
    {
        [Tooltip("化粧を塗る面（顔・体の Renderer）。空ならこの GameObject の子から探す")]
        public Renderer faceRenderer;

        [Tooltip("Renderer に材質が複数あるとき、顔の材質の番号")]
        public int materialIndex = 0;

        [Tooltip("素顔のテクスチャ（肌の画像）。空なら仮の頭と仮の顔を使う")]
        public Texture2D faceTexture;

        [Tooltip("お手本の顔のテクスチャ（仮の頭用）。空なら仮の顔を描く")]
        public Texture2D passportFaceTexture;

        [Tooltip("化粧が乗らない所の印（白い所 = 塗れない所。同じ UV の画像）。空なら自動")]
        public Texture2D noPaintMask;

        [Tooltip("化粧品ごとの塗れる場所と、カメラが寄る先の上書き（ふつうは空のままでよい）")]
        public FaceAreaSetup[] areas = new FaceAreaSetup[0];

        [Tooltip("仮の頭のテクスチャの大きさ（縦横のピクセル数）。本物のモデルでは肌テクスチャの大きさを使う")]
        public int textureSize = 1024;

        [Tooltip("パスポートの性別（F / M）")]
        public string sex = "F";

        [Tooltip("メイク画面での頭の高さ（あご〜頭のてっぺん）。カメラの構図はこの大きさに合わせてある")]
        public float editHeadHeight = 1.9f;

        [Tooltip("服の色のくすませ方（0 = 元の色のまま、1 = 灰色）。暗い裏部屋の汚れた感じを出す。肌・髪・目は変えない")]
        [Range(0f, 1f)] public float clothesDullness = 0.65f;
        [Tooltip("服の明るさ（1 = 元のまま）")]
        [Range(0f, 1f)] public float clothesBrightness = 0.7f;

        public MeshCollider Collider { get; private set; }
        public Material PaintMaterial { get; private set; }
        public Quaternion FrontRotation { get; private set; } // 正面を向いているときの回転

        // マウスが当たった三角形を調べるための、メッシュのデータの控え（Vertices はテープで動いたあとの位置）
        public Vector3[] Vertices => Deformer != null ? Deformer.Vertices : baseVertices;
        public Vector2[] UVs { get; private set; }
        public int[] Triangles { get; private set; }
        Vector3[] baseVertices;

        /// <summary>テープで顔の形を変える部品</summary>
        public FaceDeformer Deformer { get; private set; }

        /// <summary>顔のメッシュの Transform（テープの位置はこの座標で持つ）</summary>
        public Transform MeshTransform => faceRenderer.transform;

        /// <summary>顔の真ん中の表面にある点（前 = 顔の正面）。審査の演出のカメラに使う</summary>
        public Transform FacePoint { get; private set; }

        /// <summary>仮の頭を使っているか（素顔のテクスチャが空なら仮の頭）</summary>
        public bool IsPlaceholder => faceTexture == null;

        /// <summary>仮の頭で描く素顔の見た目（依頼人ごとに変える。null なら決まった見本の顔）</summary>
        [NonSerialized] public PlaceholderImages.FaceLook? placeholderCustomer;
        /// <summary>仮の頭で描くお手本の顔の見た目（null なら決まった見本の顔）</summary>
        [NonSerialized] public PlaceholderImages.FaceLook? placeholderTarget;

        /// <summary>素顔の肌のテカり（光り方）。テクスチャの a（透明度の場所）に入れて、材質の光り方に使う</summary>
        public const float SkinGloss = 0.15f; // 高いと光が白く反射して見づらい

        /// <summary>テクスチャ全体の大きさ</summary>
        public int FullTextureSize => IsPlaceholder ? textureSize : faceTexture.width;

        /// <summary>テクスチャの中で塗る範囲（テクセル。左下が 0,0）。仮の頭は全体</summary>
        public RectInt CropTexels => IsPlaceholder ? new RectInt(0, 0, textureSize, textureSize) : MakeHumanFaceLayout.CropTexels(FullTextureSize);

        /// <summary>顔の下（あご側）の向き（塗る画像の中の向き。y は上向き）。水で化粧が流れる向き</summary>
        public Vector2 DownInDocument => IsPlaceholder ? new Vector2(0f, -1f) : MakeHumanFaceLayout.DownDirection;

        /// <summary>本物のモデル：椅子に座らせる仕組み（骨の名前が合わないモデルでは null。そのときは立ったまま）</summary>
        public SeatedPose Seat { get; private set; }

        /// <summary>本物のモデル：座っている椅子（顔を回すと一緒に回る）と、まわりの部屋</summary>
        public GameObject Chair { get; private set; }
        public GameObject Room { get; private set; }

        Vector3[] standingVertices; // 座らせる前（立った姿）の体の頂点。審査の場面で歩くときに使う
        Vector3[] standingNormals;

        // 本物のモデル：演出で全身を使うときの、元の大きさと向き
        Vector3 originalScale;
        Quaternion cutsceneRotation;
        readonly Dictionary<PaintArea, Vector3> focusLocal = new Dictionary<PaintArea, Vector3>();

        // ---------------- 準備 ----------------

        /// <summary>使う前に1回呼ぶ</summary>
        public void Setup()
        {
            if (faceRenderer == null) faceRenderer = GetComponentInChildren<Renderer>();

            Mesh mesh;
            // 本物のモデルは、メイクのあいだ椅子に座らせる（脚と腕の骨を曲げてから、体の形を写し取る）
            if (!IsPlaceholder) Seat = SeatedPose.TryCreate(transform);

            if (faceRenderer is SkinnedMeshRenderer skinned)
            {
                // 骨で動くモデルは、今のポーズの形を写し取り、骨で動かない普通のメッシュに置き換える。
                // テープで頂点を動かすため（骨で動くメッシュのままだと、動かした頂点が骨の計算で上書きされる）。
                // 顔のモデルは歩くときも腕や足を動かさない（全身ごと動かす）ので、これで困らない
                mesh = new Mesh { name = "FaceMesh" };
                if (Seat != null)
                {
                    // 立った姿の形も控えておく（審査の場面で歩くときに戻すため）。背骨と頭は動かさないので、頭の形は同じ
                    var standing = new Mesh();
                    skinned.BakeMesh(standing);
                    standingVertices = standing.vertices;
                    standingNormals = standing.normals;
                    Destroy(standing);
                    Seat.Apply(transform.up);
                }
                skinned.BakeMesh(mesh);
                var materials = skinned.sharedMaterials;
                var go = skinned.gameObject;
                DestroyImmediate(skinned);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = materials;
                faceRenderer = mr;
            }
            else
            {
                var filter = faceRenderer.GetComponent<MeshFilter>();
                if (filter.sharedMesh == null) filter.sharedMesh = PlaceholderHead.CreateMesh();
                else filter.sharedMesh = Instantiate(filter.sharedMesh); // 元のメッシュのファイルを書き換えないように複製する
                mesh = filter.sharedMesh;
            }

            Collider = faceRenderer.GetComponent<MeshCollider>();
            if (Collider == null) Collider = faceRenderer.gameObject.AddComponent<MeshCollider>();
            Collider.sharedMesh = mesh;

            baseVertices = mesh.vertices;
            UVs = mesh.uv;
            Triangles = mesh.triangles;
            Deformer = new FaceDeformer(mesh);

            // 材質は、このモデル専用の複製を使う（元の材質のファイルを書き換えないように）
            PaintMaterial = faceRenderer.materials[materialIndex];
            UseAlphaAsGloss(PaintMaterial);

            if (!IsPlaceholder)
            {
                FixCutoutMaterials();
                DullClothes();
                PlaceFaceForEditing();
                if (Seat != null)
                {
                    Chair = BarberChair.BuildChair(this);
                    Room = BarberChair.BuildRoom(this);
                }
            }
            FrontRotation = transform.localRotation;
        }

        /// <summary>
        /// 本物のモデル：メッシュから顔の位置・向き・大きさを求め、メイク画面のカメラに合うように置く
        /// （顔の中心を原点に、顔の正面を -Z（カメラの方）に、頭の高さを editHeadHeight に）
        /// </summary>
        void PlaceFaceForEditing()
        {
            Transform rt = faceRenderer.transform;
            Vector3 eyeL = Centroid(rt, new[] { MakeHumanFaceLayout.AreaShapes(PaintArea.Eyelids)[0] });
            Vector3 eyeR = Centroid(rt, new[] { MakeHumanFaceLayout.AreaShapes(PaintArea.Eyelids)[1] });
            Vector3 lips = Centroid(rt, MakeHumanFaceLayout.AreaShapes(PaintArea.Lips));
            Vector3 nose = Centroid(rt, new[] { new MakeHumanFaceLayout.Ellipse(1786f, 1058f, 20f, 20f) });
            Vector3 eyes = (eyeL + eyeR) * 0.5f;

            Vector3 up = transform.up;
            Vector3 right = Vector3.ProjectOnPlane(eyeL - eyeR, up).normalized;
            Vector3 forward = Vector3.Cross(right, up).normalized;
            if (Vector3.Dot(forward, nose - eyes) < 0f) forward = -forward; // 鼻のある方が前

            float eyesToLips = Vector3.Distance(eyes, lips);
            float headHeight = eyesToLips * 3.17f;                     // MakeHuman の顔の比率（目〜口の 3.17 倍が頭の高さ）
            Vector3 headCenter = eyes - forward * (eyesToLips * 1.1f); // 目の表面から少し奥が頭の中心

            // 演出（全身で歩く）のときの向きと大きさを覚えておく
            originalScale = transform.localScale;
            Vector3 fwdLocal = transform.InverseTransformDirection(forward);
            fwdLocal.y = 0f;
            cutsceneRotation = Quaternion.FromToRotation(fwdLocal.normalized, Vector3.forward);

            // 顔の中心と、化粧品ごとの寄る先を、モデルから見た位置で覚えておく
            Vector3 headLocal = transform.InverseTransformPoint(headCenter);
            foreach (PaintArea area in Enum.GetValues(typeof(PaintArea)))
            {
                if (MakeHumanFaceLayout.TryGetFocusImage(area, out Vector2 p, out _))
                {
                    var shapes = new[] { new MakeHumanFaceLayout.Ellipse(p.x, p.y, 22f, 22f) };
                    focusLocal[area] = transform.InverseTransformPoint(Centroid(rt, shapes));
                }
            }

            // 顔の真ん中の表面の点（目と口の間）。前 = 顔の正面
            var fp = new GameObject("FacePoint").transform;
            fp.SetParent(transform, false);
            fp.position = (eyes + lips) * 0.5f;
            fp.rotation = Quaternion.LookRotation(forward, up);
            FacePoint = fp;

            // 置き直す：顔の正面を -Z に向け、頭の高さをそろえ、頭の中心を原点へ
            float yaw = Vector3.SignedAngle(Vector3.ProjectOnPlane(forward, Vector3.up), Vector3.back, Vector3.up);
            transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up) * transform.rotation;
            transform.localScale = originalScale * (editHeadHeight / Mathf.Max(0.0001f, headHeight));
            transform.position += -transform.TransformPoint(headLocal);
        }

        /// <summary>
        /// 材質の光り方（Standard の Smoothness）を、テクスチャの a から取るようにする。
        /// 場所ごとにテカりを変えられる（テープはテカり、フェイスパウダーを塗った所はつやなし）
        /// </summary>
        static void UseAlphaAsGloss(Material m)
        {
            if (!m.HasProperty("_SmoothnessTextureChannel")) return;
            m.SetFloat("_SmoothnessTextureChannel", 1f); // 1 = Albedo Alpha
            m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            m.SetFloat("_GlossMapScale", 1f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f); // 金属のような強い反射をなくす（読み込んだモデルの材質に残っていることがある）
            if (m.HasProperty("_Color")) { var c = m.color; c.a = 1f; m.color = c; }
        }

        /// <summary>素顔の画像の a に、肌のテカりを入れる</summary>
        static Color[] WithGloss(Color[] px)
        {
            for (int i = 0; i < px.Length; i++) px[i].a = SkinGloss;
            return px;
        }

        /// <summary>テープで形が変わったあと、マウスの当たり判定の形を作り直す</summary>
        public void RefreshCollider()
        {
            if (Collider == null || Deformer == null) return;
            Collider.sharedMesh = null;
            Collider.sharedMesh = Deformer.Mesh;
        }

        /// <summary>UV が楕円の中にある頂点の、ワールド座標での平均</summary>
        Vector3 Centroid(Transform meshTransform, MakeHumanFaceLayout.Ellipse[] shapes)
        {
            float L = MakeHumanFaceLayout.LayoutSize;
            Vector3 sum = Vector3.zero;
            int n = 0;
            for (int i = 0; i < Vertices.Length && i < UVs.Length; i++)
            {
                float ix = UVs[i].x * L, iy = (1f - UVs[i].y) * L;
                foreach (var e in shapes)
                {
                    float ex = (ix - e.cx) / e.rx, ey = (iy - e.cy) / e.ry;
                    if (ex * ex + ey * ey <= 1f)
                    {
                        sum += meshTransform.TransformPoint(Vertices[i]);
                        n++;
                        break;
                    }
                }
            }
            return n > 0 ? sum / n : meshTransform.position;
        }

        /// <summary>
        /// 眉・髪などの透明な部分がある材質を「切り抜き」にする（FBX から入れると、透明な所が黒い四角になることがあるため）
        /// </summary>
        void FixCutoutMaterials()
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == faceRenderer) continue;
                string n = r.name.ToLowerInvariant();
                bool cutout = n.Contains("brow") || n.Contains("lash") || n.Contains("hair") || n.Contains("short") || n.Contains("long") || n.Contains("bob") || n.Contains("ponytail");
                if (!cutout) continue;
                foreach (var m in r.materials)
                {
                    m.SetFloat("_Mode", 1f); // Standard の Cutout
                    m.SetOverrideTag("RenderType", "TransparentCutout");
                    m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
                    m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
                    m.SetInt("_ZWrite", 1);
                    m.EnableKeyword("_ALPHATEST_ON");
                    m.DisableKeyword("_ALPHABLEND_ON");
                    m.SetFloat("_Cutoff", 0.4f);
                    m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                }
            }
        }

        /// <summary>
        /// 服の色をくすませる（色を薄く・少し暗く・少し黄ばませる）。肌（塗る面）・髪・眉・目はそのまま。
        /// テクスチャは読み取りできない設定のこともあるので、いったん RenderTexture に写してから読む
        /// </summary>
        void DullClothes()
        {
            if (clothesDullness <= 0f && clothesBrightness >= 1f) return;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r == faceRenderer) continue;
                string n = r.name.ToLowerInvariant();
                bool notClothes = n.Contains("brow") || n.Contains("lash") || n.Contains("hair") || n.Contains("short") || n.Contains("long")
                               || n.Contains("bob") || n.Contains("ponytail") || n.Contains("eye") || n.Contains("low-poly")
                               || n.Contains("teeth") || n.Contains("tongue");
                if (notClothes || r.GetComponentInParent<FaceModel>() != this) continue;
                foreach (var m in r.materials)
                {
                    if (m.mainTexture is Texture2D tex) m.mainTexture = DullCopy(tex);
                    else m.color = Dull(m.color);
                }
            }
        }

        Color Dull(Color c)
        {
            float gray = c.r * 0.30f + c.g * 0.59f + c.b * 0.11f;
            var d = Color.Lerp(c, new Color(gray, gray, gray, c.a), clothesDullness) * clothesBrightness;
            return new Color(d.r, d.g * 0.98f, d.b * 0.85f, c.a); // 少し黄ばませる
        }

        Texture2D DullCopy(Texture2D source)
        {
            var rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(source, rt);
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var copy = new Texture2D(source.width, source.height, TextureFormat.RGBA32, true) { name = source.name + "_dull" };
            copy.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            var pixels = copy.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                var c = pixels[i];
                float gray = c.r * 0.30f + c.g * 0.59f + c.b * 0.11f;
                float k = clothesDullness, b = clothesBrightness;
                pixels[i] = new Color32(
                    (byte)Mathf.Clamp((c.r + (gray - c.r) * k) * b, 0f, 255f),
                    (byte)Mathf.Clamp((c.g + (gray - c.g) * k) * b * 0.98f, 0f, 255f),
                    (byte)Mathf.Clamp((c.b + (gray - c.b) * k) * b * 0.85f, 0f, 255f),
                    c.a);
            }
            copy.SetPixels32(pixels);
            copy.Apply(true);
            return copy;
        }

        // ---------------- 審査の演出（全身） ----------------

        /// <summary>
        /// 本物のモデルを、演出の客として parent の下に置く（元の大きさで、顔が parent の前 = +Z を向く）。
        /// 顔の真ん中の点（カメラ用）を返す
        /// </summary>
        public Transform AttachForCutscene(Transform parent)
        {
            SetEnvironmentVisible(false);
            StandUp();
            transform.SetParent(parent, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = cutsceneRotation;
            transform.localScale = originalScale;
            return FacePoint;
        }

        /// <summary>椅子と部屋を見せるか（パスポートの写真を撮るとき・審査の場面では隠す）</summary>
        public void SetEnvironmentVisible(bool visible)
        {
            if (Chair != null) Chair.SetActive(visible);
            if (Room != null) Room.SetActive(visible);
        }

        /// <summary>
        /// 座った姿から立った姿に戻す（審査の場面で歩くため）。
        /// 体の形は、立った姿の形に「テープで動かした分」を足したものにする（頭の形は座っていても同じなので、そのまま移せる）
        /// </summary>
        void StandUp()
        {
            if (Seat == null || standingVertices == null || Deformer == null) return;
            Seat.Restore();
            var now = Deformer.Vertices;
            var v = new Vector3[standingVertices.Length];
            for (int i = 0; i < v.Length; i++) v[i] = standingVertices[i] + (now[i] - baseVertices[i]);
            var mesh = Deformer.Mesh;
            mesh.vertices = v;
            if (standingNormals != null && standingNormals.Length == v.Length) mesh.normals = standingNormals;
            mesh.RecalculateBounds();
        }

        // ---------------- 塗る画像 ----------------

        /// <summary>素顔（化粧の前）の、塗る範囲の Color[]（CropTexels の大きさ）</summary>
        public Color[] GetBasePixels()
        {
            if (IsPlaceholder) return WithGloss(PlaceholderImages.DrawHeadTexture(textureSize, placeholderCustomer ?? PlaceholderImages.Customer));
            return Crop(GetFullBasePixels(), FullTextureSize, CropTexels);
        }

        /// <summary>素顔のテクスチャ全体の Color[]（FullTextureSize の大きさ）</summary>
        public Color[] GetFullBasePixels()
        {
            if (IsPlaceholder) return GetBasePixels();
            int s = FullTextureSize;
            return WithGloss(TextureUtil.ReadPixels(faceTexture, s, s));
        }

        /// <summary>お手本の顔のテクスチャ（仮の頭用。全体）</summary>
        public Color[] GetPassportPixels()
        {
            return WithGloss(passportFaceTexture != null
                ? TextureUtil.ReadPixels(passportFaceTexture, textureSize, textureSize)
                : PlaceholderImages.DrawHeadTexture(textureSize, placeholderTarget ?? PlaceholderImages.Passport));
        }

        public static Color[] Crop(Color[] full, int fullSize, RectInt r)
        {
            var dst = new Color[r.width * r.height];
            for (int y = 0; y < r.height; y++)
                Array.Copy(full, (r.y + y) * fullSize + r.x, dst, y * r.width, r.width);
            return dst;
        }

        // ---------------- 塗れる場所・塗れない所・審査の部位 ----------------

        FaceAreaSetup FindArea(PaintArea area)
        {
            foreach (var a in areas)
                if (a != null && a.area == area) return a;
            return null;
        }

        /// <summary>化粧が乗らない所の印（1 = 塗れない。塗る範囲の大きさ）。無ければ null</summary>
        public float[] GetNoPaintMask()
        {
            if (noPaintMask != null) return ReadMask(noPaintMask);
            // 本物のモデルは目玉が別の部品で、目の所に塗っても見えないので印は要らない
            return IsPlaceholder ? PlaceholderImages.DrawHeadNoPaintMask(textureSize) : null;
        }

        /// <summary>その場所に塗れるかの印（1 = 塗れる。塗る範囲の大きさ）。null なら全部塗れる</summary>
        public float[] GetAreaMask(PaintArea area)
        {
            var setup = FindArea(area);
            if (setup != null && setup.mask != null) return ReadMask(setup.mask);
            if (IsPlaceholder) return PlaceholderFaceAreas.DrawAreaMask(area, textureSize);
            var shapes = MakeHumanFaceLayout.AreaShapes(area);
            return shapes == null ? null : MakeHumanFaceLayout.Rasterize(shapes, CropTexels, FullTextureSize);
        }

        /// <summary>
        /// 本物のモデル用：審査で比べる部位の印（塗る範囲の大きさ）と重み。
        /// 仮の頭は写真で比べるので使わない
        /// </summary>
        public List<MatchJudge.RegionMask> GetJudgeRegions()
        {
            var list = new List<MatchJudge.RegionMask>();
            foreach (var (region, weight, shapes) in MakeHumanFaceLayout.JudgeRegions())
                list.Add(new MatchJudge.RegionMask { region = region, weight = weight, mask = MakeHumanFaceLayout.Rasterize(shapes, CropTexels, FullTextureSize) });
            return list;
        }

        /// <summary>画像の印（白 = 1）を、塗る範囲の大きさの float[] にする</summary>
        float[] ReadMask(Texture2D tex)
        {
            int s = FullTextureSize;
            Color[] px = TextureUtil.ReadPixels(tex, s, s);
            if (!IsPlaceholder) px = Crop(px, s, CropTexels);
            var mask = new float[px.Length];
            for (int i = 0; i < px.Length; i++) mask[i] = Mathf.Max(px[i].r, Mathf.Max(px[i].g, px[i].b)) * px[i].a;
            return mask;
        }

        /// <summary>その場所を選んだときにカメラが寄る先（ワールド座標）と寄る強さ。寄らないなら false</summary>
        public bool TryGetFocus(PaintArea area, out Vector3 worldPoint, out float zoom)
        {
            var setup = FindArea(area);
            if (setup != null && setup.focusPoint != null)
            {
                worldPoint = setup.focusPoint.position;
                zoom = Mathf.Max(1f, setup.zoom);
                return true;
            }
            if (IsPlaceholder)
            {
                if (PlaceholderFaceAreas.TryGetFocus(area, out Vector3 local, out zoom))
                {
                    worldPoint = transform.TransformPoint(local);
                    return true;
                }
            }
            else if (focusLocal.TryGetValue(area, out Vector3 local) && MakeHumanFaceLayout.TryGetFocusImage(area, out _, out zoom))
            {
                worldPoint = transform.TransformPoint(local);
                return true;
            }
            worldPoint = Vector3.zero;
            zoom = 1f;
            return false;
        }
    }
}
