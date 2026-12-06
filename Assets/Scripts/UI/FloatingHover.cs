using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// 文字だけのボタン（UIFactory.CreateFloatingButton）で、マウスを乗せたときに文字を少し明るくする。
    /// 選んでいるボタンは、もともと白いので何もしない。
    /// </summary>
    public class FloatingHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public bool Selected { get; set; }
        Text label;
        Color normal;
        bool hovering;

        public void OnPointerEnter(PointerEventData e)
        {
            if (Selected || hovering) return;
            label = label != null ? label : transform.Find("Label")?.GetComponent<Text>();
            if (label == null) return;
            hovering = true;
            normal = label.color;
            label.color = Color.Lerp(normal, Color.white, 0.6f);
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (!hovering) return;
            hovering = false;
            if (label != null && !Selected) label.color = normal;
        }
    }
}
