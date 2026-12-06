using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// お手本（似せる顔の写真）を大きく見る窓。右上のお手本を押すと開き、「閉じる」・暗い所・写真を押すと閉じる。
    /// 大きい写真でも、スポイトを選んでいれば色を拾える（写真を押しても閉じない）。
    /// </summary>
    public class TargetZoomUI : MonoBehaviour
    {
        public GameObject panel;
        public RawImage image;
        public PassportView view;          // 大きい写真（スポイトで色を拾える）
        public Button closeButton;
        public Button backgroundButton;    // 暗い所

        PassportView source;

        void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
            if (backgroundButton != null) backgroundButton.onClick.AddListener(Hide);
            if (panel != null) panel.SetActive(false);
        }

        /// <summary>右上のお手本と同じ写真を出すようにする</summary>
        public void Bind(PassportView source)
        {
            this.source = source;
        }

        public void Show()
        {
            if (source != null && source.Pixels != null && view.Pixels == null)
                view.SetImage(source.Pixels, source.Width, source.Height);
            panel.SetActive(true);
        }

        public void Hide() => panel.SetActive(false);
    }
}
