using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// 中央の顔の表示と操作（3D）。
    /// - 顔を映すカメラの絵を RawImage に出す
    /// - 左ボタン（指）で塗る：押した所から顔に向けて線を飛ばし、当たった所のテクスチャに塗る（ISurfaceMapper）
    /// - 右ボタンのドラッグ、または「左へ」「正面」「右へ」のボタンで顔を左右に回す
    /// - 最初は座っている依頼人の上半身が映る（全体）。化粧品を押すと、その場所（口紅なら唇）にカメラがなめらかに寄る（FocusOn）。
    ///   「全体」のボタンで、また上半身が映るように戻る
    /// - LateUpdate で、変わった範囲だけ合成し直して顔のテクスチャに反映する
    ///
    /// 道具に渡す座標（viewPos）は、顔を映している画像（viewTexture）のピクセル座標。
    /// この部品は、顔を表示する RawImage と同じ GameObject に付ける。
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class ModelPaintView : MonoBehaviour, ISurfaceMapper, ISurfaceRaycaster,
        IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerMoveHandler, IPointerExitHandler
    {
        [Tooltip("顔を映すカメラ")]
        public Camera viewCamera;

        [Tooltip("ブラシの大きさを示す輪（無くても動く）")]
        public RawImage brushCursor;

        [Tooltip("顔を回すボタン（無くても動く）")]
        public Button turnLeftButton, frontButton, turnRightButton;

        [Tooltip("上半身の全体を映すボタン（無くても動く）")]
        public Button wholeBodyButton;

        [Tooltip("全体を映すとき、カメラが向く先（頭の真ん中が 0,0,0。下がマイナス）")]
        public Vector3 overviewLookAt = new Vector3(0f, -2.6f, 0f);
        [Tooltip("全体を映すときの画角（度）。大きいほど広く映る")]
        public float overviewFieldOfView = 32f;

        [Tooltip("右ドラッグ 1 ピクセルで回る角度")]
        public float rotateSpeed = 0.4f;
        [Tooltip("左右に回せる最大の角度")]
        public float maxYaw = 80f;
        [Tooltip("顔を映す画像の横の解像度（縦は表示する枠の形に合わせる）")]
        public int viewResolution = 1920;

        RawImage image;
        RenderTexture viewTexture;
        MakeupDocument document;
        ToolController tools;
        BrushSettings brush;
        FaceModel model;

        Texture2D compositeTexture; // 顔に貼る、素顔＋化粧を合成したテクスチャ（テクスチャ全体の大きさ）
        Color[] compositeBuffer;    // 塗る範囲（頭の部分）の合成結果
        RectInt crop;               // テクスチャの中で塗る範囲
        int fullSize;               // テクスチャ全体の大きさ

        int paintPointer = int.MinValue; // 塗っている指（2本目の指は無視する）
        bool rotating;
        float yaw;                       // 今の左右の向き（度）
        bool needPhysicsSync = true;     // 顔を回したあと、当たり判定の位置を合わせ直す

        // カメラが寄る先
        Quaternion baseCameraRotation;   // 顔全体を映すときの向き
        float baseFieldOfView;           // 顔全体を映すときの画角
        PaintArea focusArea = PaintArea.Skin;
        [Tooltip("顔に寄ったときに明るくする明かり（MakeupGameRoot が入れる）")]
        public LightingRig lighting;
        ScreenVignette vignette;
        float closeUp;                   // 0 = 全体、1 = 顔に寄っている（なめらかに変わる）

        bool overview = true;            // 上半身の全体を映しているか（化粧品を押すと顔に寄る）

        /// <summary>今の顔のテクスチャ（審査の写真を撮るときに使う）</summary>
        public Texture2D CompositeTexture => compositeTexture;

        public void Bind(MakeupDocument document, ToolController tools, BrushSettings brush, FaceModel model)
        {
            this.document = document;
            this.tools = tools;
            this.brush = brush;
            this.model = model;

            image = GetComponent<RawImage>();
            // 映す画像は、表示する枠と同じ縦横の比にする（画面いっぱいに出すため）
            Rect frame = image.rectTransform.rect;
            int viewHeight = frame.width > 1f ? Mathf.Max(16, Mathf.RoundToInt(viewResolution * frame.height / frame.width)) : viewResolution;
            viewTexture = new RenderTexture(viewResolution, viewHeight, 24) { name = "FaceView" };
            viewCamera.targetTexture = viewTexture;
            baseCameraRotation = viewCamera.transform.rotation;
            baseFieldOfView = viewCamera.fieldOfView;
            image.texture = viewTexture;
            image.color = Color.white;

            // 顔に貼るテクスチャは全体の大きさで作り、素顔を書いておく。化粧は塗る範囲（crop）の所だけ書き換える
            crop = model.CropTexels;
            fullSize = model.FullTextureSize;
            compositeBuffer = new Color[document.Width * document.Height];
            Color[] full = model.GetFullBasePixels();
            compositeTexture = TextureUtil.CreateTexture(fullSize, fullSize, full, "FaceComposite");
            model.PaintMaterial.mainTexture = compositeTexture;
            document.Stack.MarkAllDirty();
            FlushComposite();

            if (brushCursor != null)
            {
                brushCursor.texture = CreateRingTexture(128);
                brushCursor.raycastTarget = false;
                var rt = brushCursor.rectTransform;
                rt.SetParent(image.rectTransform, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                brushCursor.gameObject.SetActive(false);
            }

            if (turnLeftButton != null) turnLeftButton.onClick.AddListener(() => SetYaw(yaw + 30f));
            if (frontButton != null) frontButton.onClick.AddListener(() => SetYaw(0f));
            if (turnRightButton != null) turnRightButton.onClick.AddListener(() => SetYaw(yaw - 30f));
            if (wholeBodyButton != null) wholeBodyButton.onClick.AddListener(ShowWholeBody);
            if (model.Seat == null) overview = false; // 座らせられないモデル（仮の頭など）は、ずっと顔を映す
        }

        void OnDestroy()
        {
            if (viewTexture != null) viewTexture.Release();
        }

        // ---------------- 入力 ----------------

        public void OnPointerDown(PointerEventData e)
        {
            if (document == null) return;
            if (e.button == PointerEventData.InputButton.Right) { rotating = true; return; }
            if (e.button != PointerEventData.InputButton.Left || paintPointer != int.MinValue) return;
            paintPointer = e.pointerId;
            tools.PointerDown(ToView(e));
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right && rotating)
            {
                SetYaw(yaw - e.delta.x * rotateSpeed);
                return;
            }
            if (e.pointerId != paintPointer) return;
            Vector2 v = ToView(e);
            tools.PointerDrag(v);
            MoveCursor(e, v);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right) { rotating = false; return; }
            if (e.pointerId != paintPointer) return;
            paintPointer = int.MinValue;
            tools.PointerUp(ToView(e));
        }

        public void OnPointerMove(PointerEventData e) => MoveCursor(e, ToView(e));

        public void OnPointerExit(PointerEventData e)
        {
            if (paintPointer == int.MinValue && brushCursor != null) brushCursor.gameObject.SetActive(false);
        }

        void SetYaw(float value)
        {
            yaw = Mathf.Clamp(value, -maxYaw, maxYaw);
            model.transform.localRotation = Quaternion.AngleAxis(yaw, Vector3.up) * model.FrontRotation;
            needPhysicsSync = true;
        }

        /// <summary>画面上の位置 → 顔を映した画像（viewTexture）のピクセル座標</summary>
        Vector2 ToView(PointerEventData e)
        {
            var rt = image.rectTransform;
            var cam = e.pressEventCamera != null ? e.pressEventCamera : e.enterEventCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, cam, out Vector2 local);
            Rect r = rt.rect;
            return new Vector2((local.x - r.xMin) / r.width * viewTexture.width,
                               (local.y - r.yMin) / r.height * viewTexture.height);
        }

        // ---------------- 画面の位置 → テクスチャの位置 ----------------

        public Ray ViewRay(Vector2 viewPos)
            => viewCamera.ViewportPointToRay(new Vector3(viewPos.x / viewTexture.width, viewPos.y / viewTexture.height, 0f));

        public Vector3 CameraForward => viewCamera.transform.forward;

        public bool TryRaycast(Vector2 viewPos, out RaycastHit hit)
        {
            if (needPhysicsSync)
            {
                Physics.SyncTransforms();
                needPhysicsSync = false;
            }
            return model.Collider.Raycast(ViewRay(viewPos), out hit, 100f);
        }

        public bool TryMap(Vector2 viewPos, out SurfaceHit hit)
        {
            hit = default;
            if (needPhysicsSync)
            {
                Physics.SyncTransforms();
                needPhysicsSync = false;
            }

            Ray ray = viewCamera.ViewportPointToRay(new Vector3(viewPos.x / viewTexture.width, viewPos.y / viewTexture.height, 0f));
            if (!model.Collider.Raycast(ray, out RaycastHit rh, 100f)) return false;

            // テクスチャ全体の位置 → 塗る範囲（crop）の中の位置。範囲の外（頭以外）は塗らない
            Vector2 uv = rh.textureCoord;
            hit.texel = new Vector2(uv.x * fullSize - crop.x, uv.y * fullSize - crop.y);
            if (hit.texel.x < 0f || hit.texel.y < 0f || hit.texel.x >= document.Width || hit.texel.y >= document.Height) return false;
            hit.texelsPerViewPixel = EstimateTexelsPerViewPixel(rh.triangleIndex);
            return true;
        }

        /// <summary>
        /// 当たった三角形の「テクスチャ上の面積」と「画面上の面積」を比べて、
        /// 画面の1ピクセルがテクスチャの何ピクセルに当たるかを出す。
        /// </summary>
        float EstimateTexelsPerViewPixel(int triangleIndex)
        {
            int[] tris = model.Triangles;
            if (triangleIndex < 0 || triangleIndex * 3 + 2 >= tris.Length) return 1f;
            int i0 = tris[triangleIndex * 3], i1 = tris[triangleIndex * 3 + 1], i2 = tris[triangleIndex * 3 + 2];

            var tf = model.Collider.transform;
            Vector3 s0 = viewCamera.WorldToScreenPoint(tf.TransformPoint(model.Vertices[i0]));
            Vector3 s1 = viewCamera.WorldToScreenPoint(tf.TransformPoint(model.Vertices[i1]));
            Vector3 s2 = viewCamera.WorldToScreenPoint(tf.TransformPoint(model.Vertices[i2]));
            float screenArea = Mathf.Abs((s1.x - s0.x) * (s2.y - s0.y) - (s2.x - s0.x) * (s1.y - s0.y));

            Vector2 size = new Vector2(fullSize, fullSize);
            Vector2 t0 = Vector2.Scale(model.UVs[i0], size), t1 = Vector2.Scale(model.UVs[i1], size), t2 = Vector2.Scale(model.UVs[i2], size);
            float texArea = Mathf.Abs((t1.x - t0.x) * (t2.y - t0.y) - (t2.x - t0.x) * (t1.y - t0.y));

            if (screenArea < 1e-6f || texArea < 1e-6f) return 1f;
            return Mathf.Sqrt(texArea / screenArea);
        }

        // ---------------- ブラシの輪 ----------------

        void MoveCursor(PointerEventData e, Vector2 viewPos)
        {
            if (brushCursor == null || document == null) return;
            SurfaceHit hit = default;
            bool brushLike = tools.Current == ToolType.Brush || tools.Current == ToolType.Eraser; // テープやスポイトでは輪を出さない
            bool show = brushLike && TryMap(viewPos, out hit);
            brushCursor.gameObject.SetActive(show);
            if (!show) return;

            var rt = image.rectTransform;
            var cam = e.pressEventCamera != null ? e.pressEventCamera : e.enterEventCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, cam, out Vector2 local);
            brushCursor.rectTransform.anchoredPosition = local - rt.rect.center;

            // テクスチャ上の直径 → 画面（viewTexture）上の直径 → RawImage の大きさに換算
            float diameter = brush.Radius * 2f / hit.texelsPerViewPixel * (rt.rect.width / viewTexture.width);
            brushCursor.rectTransform.sizeDelta = new Vector2(diameter, diameter);
        }

        // ---------------- カメラを寄せる ----------------

        /// <summary>その場所にカメラを寄せる（肌全体なら顔全体に戻す）。実際の動きは Update でなめらかに行う</summary>
        public void FocusOn(PaintArea area)
        {
            focusArea = area;
            overview = false;
        }

        /// <summary>寄る先だけを決めて、今の映し方（全体のまま）は変えない（最初の化粧品を決めるとき用）</summary>
        public void SetFocusArea(PaintArea area) => focusArea = area;

        /// <summary>上半身の全体を映す</summary>
        public void ShowWholeBody()
        {
            if (model != null && model.Seat != null) overview = true;
        }

        void Update()
        {
            if (model == null) return;

            Quaternion targetRotation = baseCameraRotation;
            float targetFov = baseFieldOfView;
            if (overview)
            {
                targetRotation = Quaternion.LookRotation(overviewLookAt - viewCamera.transform.position, Vector3.up);
                targetFov = overviewFieldOfView;
            }
            else if (model.TryGetFocus(focusArea, out Vector3 point, out float zoom))
            {
                // カメラの位置はそのままで、寄る先の方を向いて、画角を狭くする（＝大きく見える）
                targetRotation = Quaternion.LookRotation(point - viewCamera.transform.position, Vector3.up);
                float halfTan = Mathf.Tan(baseFieldOfView * 0.5f * Mathf.Deg2Rad) / zoom;
                targetFov = 2f * Mathf.Atan(halfTan) * Mathf.Rad2Deg;
            }

            float t = 1f - Mathf.Exp(-10f * Time.deltaTime); // 毎フレーム少しずつ近づける
            viewCamera.transform.rotation = Quaternion.Slerp(viewCamera.transform.rotation, targetRotation, t);
            viewCamera.fieldOfView = Mathf.Lerp(viewCamera.fieldOfView, targetFov, t);

            // 顔に寄ったら明るく・画面のふちを薄く（化粧の色が見えるように）。全体のときは暗い部屋
            closeUp = Mathf.Lerp(closeUp, overview ? 0f : 1f, t);
            if (lighting != null) lighting.SetCloseUp(closeUp);
            if (vignette == null) vignette = GetComponentInChildren<ScreenVignette>();
            if (vignette != null) vignette.SetCloseUp(closeUp);
        }

        // ---------------- 顔のテクスチャへの反映 ----------------

        void LateUpdate()
        {
            if (document == null) return;
            FlushComposite();
            foreach (var layer in document.Stack.Layers) layer.ApplyToTexture(); // レイヤーパネルの見本
        }

        /// <summary>変わった範囲だけ合成し直して、顔のテクスチャに書く</summary>
        public void FlushComposite()
        {
            if (!document.Stack.TakeDirty(out PixelRect rect)) return;
            document.Stack.CompositeRegion(compositeBuffer, rect);
            TextureUtil.WriteRegion(compositeTexture, compositeBuffer, document.Width, rect, crop.x, crop.y);
            compositeTexture.Apply(false);
        }

        /// <summary>ブラシの大きさを示す輪の画像を作る（白と黒の二重線で、どんな色の上でも見える）</summary>
        static Texture2D CreateRingTexture(int size)
        {
            var px = new Color[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c));
                    float a = Mathf.Min(Mathf.Clamp01(c - d), Mathf.Clamp01(d - (c - 3f)));
                    float shade = d > c - 1.5f ? 0f : 1f;
                    px[y * size + x] = new Color(shade, shade, shade, a * 0.9f);
                }
            return TextureUtil.CreateTexture(size, size, px, "BrushCursor");
        }
    }
}
