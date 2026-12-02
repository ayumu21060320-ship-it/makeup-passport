using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>上のバー（元に戻す・やり直し・全消去・残り時間）</summary>
    public class TopBarUI : MonoBehaviour
    {
        public Button undoButton;
        public Button redoButton;
        public Button clearButton;
        public Text timerText;

        [Tooltip("制限時間（秒）。今は表示だけで、0 になっても何も起きない（フェーズ2で使う）")]
        public float timeLimitSeconds = 300f;

        MakeupDocument document;
        float remaining;

        public void Bind(MakeupDocument document)
        {
            this.document = document;
            remaining = timeLimitSeconds;

            undoButton.onClick.AddListener(document.Undo);
            redoButton.onClick.AddListener(document.Redo);
            clearButton.onClick.AddListener(document.ClearActiveLayer);

            document.History.Changed += Refresh;
            Refresh();
        }

        void Refresh()
        {
            undoButton.interactable = document.History.CanUndo;
            redoButton.interactable = document.History.CanRedo;
        }

        void Update()
        {
            if (document == null) return;
            remaining = Mathf.Max(0f, remaining - Time.deltaTime);
            int sec = Mathf.CeilToInt(remaining);
            timerText.text = $"残り {sec / 60:00}:{sec % 60:00}";
        }
    }
}
