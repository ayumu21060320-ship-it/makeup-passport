using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// 押した・ドラッグした場所を、その画像の中の割合（左下 0,0 〜 右上 1,1）で知らせる小さな部品。
    /// カラーピッカーの四角と帯に付ける。
    /// </summary>
    public class PickerArea : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        Action<Vector2> onPick;
        RectTransform rect;

        public static void Attach(Graphic target, Action<Vector2> onPick)
        {
            var area = target.GetComponent<PickerArea>();
            if (area == null) area = target.gameObject.AddComponent<PickerArea>();
            area.onPick = onPick;
            area.rect = target.rectTransform;
            target.raycastTarget = true;
        }

        public void OnPointerDown(PointerEventData e) => Pick(e);
        public void OnDrag(PointerEventData e) => Pick(e);

        void Pick(PointerEventData e)
        {
            var cam = e.pressEventCamera != null ? e.pressEventCamera : e.enterEventCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, cam, out Vector2 local);
            Rect r = rect.rect;
            onPick?.Invoke(new Vector2(
                Mathf.Clamp01((local.x - r.xMin) / r.width),
                Mathf.Clamp01((local.y - r.yMin) / r.height)));
        }
    }
}
