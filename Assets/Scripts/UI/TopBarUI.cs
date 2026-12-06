using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>上のバー（元に戻す・やり直し・この化粧を落とす・所持金・残り時間）</summary>
    public class TopBarUI : MonoBehaviour
    {
        public Button undoButton;
        public Button redoButton;
        public Button clearButton;
        public Text timerText;
        public Text moneyText;

        [Tooltip("制限時間（秒）。今は表示だけで、0 になっても何も起きない")]
        public float timeLimitSeconds = 300f;

        MakeupDocument document;
        float remaining;
        bool running; // 依頼を引き受けるまでは時間を減らさない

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

        /// <summary>制限時間を決めて、減らし始める（依頼を引き受けたとき）</summary>
        public void StartTimer(float seconds)
        {
            timeLimitSeconds = seconds;
            remaining = seconds;
            running = true;
        }

        public void SetMoney(int money)
        {
            if (moneyText != null) moneyText.text = $"¥{money:N0}"; // 「所持金」の文字は横に別に置いてある
        }

        void Update()
        {
            if (document == null) return;
            if (running) remaining = Mathf.Max(0f, remaining - Time.deltaTime);
            int sec = Mathf.CeilToInt(remaining);
            timerText.text = $"{sec / 60:00}:{sec % 60:00}"; // 「残り」の文字は横に別に置いてある
        }
    }
}
