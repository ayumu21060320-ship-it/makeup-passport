using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// 右上のパスポート写真（お手本）。スポイトを選んでいるとき、押した所の色を拾える。
    /// パスポート写真を表示する RawImage と同じ GameObject に付ける。
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class PassportView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerClickHandler
    {
        Color[] pixels;
        int width, height;
        RawImage image;

        /// <summary>押した所の色</summary>
        public event Action<Color> ColorPicked;
        /// <summary>離した</summary>
        public event Action PickFinished;
        /// <summary>押した（クリック。お手本を大きく表示するのに使う）</summary>
        public event Action Clicked;

        /// <summary>表示している画像の色（ほかの PassportView に同じ写真を出すとき用）</summary>
        public Color[] Pixels => pixels;
        public int Width => width;
        public int Height => height;

        public void SetImage(Color[] pixels, int width, int height)
        {
            this.pixels = pixels;
            this.width = width;
            this.height = height;
            image = GetComponent<RawImage>();
            image.texture = TextureUtil.CreateTexture(width, height, pixels, "Passport");
            image.color = Color.white;
        }

        public void OnPointerDown(PointerEventData e) => Pick(e);
        public void OnDrag(PointerEventData e) => Pick(e);
        public void OnPointerUp(PointerEventData e) => PickFinished?.Invoke();
        public void OnPointerClick(PointerEventData e) => Clicked?.Invoke();

        void Pick(PointerEventData e)
        {
            if (pixels == null) return;
            var rt = image.rectTransform;
            var cam = e.pressEventCamera != null ? e.pressEventCamera : e.enterEventCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, cam, out Vector2 local);
            Rect r = rt.rect;
            Rect uv = image.uvRect; // 写真の枠に合わせて左右を切っている分を考える
            float u = uv.x + (local.x - r.xMin) / r.width * uv.width;
            float v = uv.y + (local.y - r.yMin) / r.height * uv.height;
            int x = Mathf.Clamp(Mathf.FloorToInt(u * width), 0, width - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(v * height), 0, height - 1);
            ColorPicked?.Invoke(pixels[y * width + x]);
        }
    }
}
