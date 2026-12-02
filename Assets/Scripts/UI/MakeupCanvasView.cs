using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// 中央の顔キャンバス。
    /// - マウス・タッチの操作を 512x512 のピクセル座標に変えて ToolController に渡す
    /// - LateUpdate で、変わった範囲だけ合成し直して画面のテクスチャに反映する
    /// この部品は、顔を表示する RawImage と同じ GameObject に付ける（クリックを受け取るため）。
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class MakeupCanvasView : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerMoveHandler, IPointerExitHandler
    {
        [Tooltip("ブラシの大きさを示す円（無くても動く）")]
        public RawImage brushCursor;

        RawImage canvasImage;
        MakeupDocument document;
        ToolController tools;
        BrushSettings brush;

        Texture2D compositeTexture; // 画面に出す合成結果
        Color[] compositeBuffer;
        int activePointerId = int.MinValue; // 塗っている指（2本目の指は無視する）
        bool pointerInside;

        public void Bind(MakeupDocument document, ToolController tools, BrushSettings brush)
        {
            this.document = document;
            this.tools = tools;
            this.brush = brush;

            canvasImage = GetComponent<RawImage>();
            compositeBuffer = new Color[document.Width * document.Height];
            compositeTexture = TextureUtil.CreateTexture(document.Width, document.Height, "Composite");
            canvasImage.texture = compositeTexture;
            canvasImage.color = Color.white;
            document.Stack.MarkAllDirty();

            if (brushCursor != null)
            {
                brushCursor.texture = CreateRingTexture(128);
                brushCursor.raycastTarget = false;
                var cursorRt = brushCursor.rectTransform;
                cursorRt.SetParent(canvasImage.rectTransform, false);
                cursorRt.anchorMin = cursorRt.anchorMax = new Vector2(0.5f, 0.5f);
                cursorRt.pivot = new Vector2(0.5f, 0.5f);
                brushCursor.gameObject.SetActive(false);
            }
        }

        // ---------------- 入力 ----------------

        public void OnPointerDown(PointerEventData e)
        {
            if (document == null || e.button != PointerEventData.InputButton.Left) return;
            if (activePointerId != int.MinValue) return; // すでに別の指で塗っている
            activePointerId = e.pointerId;
            tools.PointerDown(ToCanvas(e));
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != activePointerId) return;
            tools.PointerDrag(ToCanvas(e));
            MoveCursor(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.pointerId != activePointerId) return;
            activePointerId = int.MinValue;
            tools.PointerUp(ToCanvas(e));
        }

        public void OnPointerMove(PointerEventData e)
        {
            pointerInside = true;
            MoveCursor(e);
        }

        public void OnPointerExit(PointerEventData e)
        {
            pointerInside = false;
            if (activePointerId == int.MinValue && brushCursor != null) brushCursor.gameObject.SetActive(false);
        }

        /// <summary>画面上の位置 → キャンバスのピクセル座標（左下が 0,0。外側の値もそのまま返す）</summary>
        Vector2 ToCanvas(PointerEventData e)
        {
            var rt = canvasImage.rectTransform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, EventCamera(e), out Vector2 local);
            Rect r = rt.rect;
            float u = (local.x - r.xMin) / r.width;
            float v = (local.y - r.yMin) / r.height;
            return new Vector2(u * document.Width, v * document.Height);
        }

        static Camera EventCamera(PointerEventData e)
            => e.pressEventCamera != null ? e.pressEventCamera : e.enterEventCamera;

        void MoveCursor(PointerEventData e)
        {
            if (brushCursor == null || document == null) return;
            bool show = pointerInside || activePointerId != int.MinValue;
            brushCursor.gameObject.SetActive(show && tools.Current != ToolType.Eyedropper);
            if (!show) return;

            var rt = canvasImage.rectTransform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, EventCamera(e), out Vector2 local);
            // カーソルはキャンバスの子で、アンカーはキャンバスの中心（Bind で設定済み）
            var cursorRt = brushCursor.rectTransform;
            cursorRt.anchoredPosition = local - rt.rect.center;
            float diameter = brush.Radius * 2f * rt.rect.width / document.Width;
            cursorRt.sizeDelta = new Vector2(diameter, diameter);
        }

        // ---------------- 画面への反映 ----------------

        void LateUpdate()
        {
            if (document == null) return;

            // 変わった範囲だけ合成し直して、画面のテクスチャに書く
            if (document.Stack.TakeDirty(out PixelRect rect))
            {
                document.Stack.CompositeRegion(compositeBuffer, rect);
                TextureUtil.WriteRegion(compositeTexture, compositeBuffer, rect);
                compositeTexture.Apply(false);
            }

            // レイヤーパネルの見本の画像も更新する
            foreach (var layer in document.Stack.Layers) layer.ApplyToTexture();
        }

        /// <summary>ブラシの大きさを示す輪の画像を作る</summary>
        static Texture2D CreateRingTexture(int size)
        {
            var px = new Color[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c));
                    float outer = Mathf.Clamp01(c - d);            // 外側のふち
                    float inner = Mathf.Clamp01(d - (c - 3f));     // 内側のふち（太さ 3 ピクセル）
                    float a = Mathf.Min(outer, inner);
                    // 白と黒の二重線にして、どんな色の上でも見えるようにする
                    float shade = d > c - 1.5f ? 0f : 1f;
                    px[y * size + x] = new Color(shade, shade, shade, a * 0.9f);
                }
            return TextureUtil.CreateTexture(size, size, px, "BrushCursor");
        }
    }
}
