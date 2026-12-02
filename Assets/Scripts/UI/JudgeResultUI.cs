using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>「審査へ送る」を押したあとに出る結果の窓（部位ごとの一致度・総合・合否）</summary>
    public class JudgeResultUI : MonoBehaviour
    {
        [Tooltip("結果の窓全体（最初は隠しておく）")]
        public GameObject panel;
        public Text verdictText;  // 合格／不合格
        public Text detailText;   // 部位ごとの一致度
        public Button closeButton;

        void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
            if (panel != null) panel.SetActive(false);
        }

        /// <summary>null でなければ、合否の文の代わりにこれを出す（演出の最後の「失敗…」など）</summary>
        [System.NonSerialized] public string verdictTextOverride;

        /// <summary>点数の下に足す文（報酬・所持金など）</summary>
        [System.NonSerialized] public string footerText;

        public void Show(JudgeResult result)
        {
            var sb = new StringBuilder();
            foreach (var r in result.regions)
            {
                int bars = Mathf.RoundToInt(r.score / 10f);
                sb.Append(FaceRegionNames.ToJapanese(r.region).PadRight(3, '　'))
                  .Append(' ')
                  .Append(new string('■', bars)).Append(new string('□', 10 - bars))
                  .Append($"  {r.score,5:0.0}%  (色の差 {r.averageDeltaE:0.0} / 重み {r.weight:0.#})")
                  .Append('\n');
            }
            sb.Append($"\n総合一致度  {result.totalScore:0.0}%   （合格ライン {result.passThreshold:0}%）");
            var worst = result.WorstRegion;
            if (worst != null && worst.Value.score < result.minRegionScore)
                sb.Append($"\n{FaceRegionNames.ToJapanese(worst.Value.region)}が違いすぎて怪しまれた（部位の最低ライン {result.minRegionScore:0}%）");
            if (!string.IsNullOrEmpty(footerText)) sb.Append("\n\n").Append(footerText);
            detailText.text = sb.ToString();

            verdictText.text = verdictTextOverride ?? (result.Passed ? "合格！ 入国審査を通過" : "不合格… 怪しまれた");
            verdictText.color = result.Passed ? new Color(0.5f, 0.95f, 0.55f) : new Color(1f, 0.45f, 0.4f);
            panel.SetActive(true);
        }

        public void Hide() => panel.SetActive(false);

        /// <summary>下のボタンの文字と、押したときの動きを差し替える（「最初から」など）</summary>
        public void SetCloseButton(string label, System.Action onClick)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(() => onClick());
            var text = closeButton.GetComponentInChildren<Text>();
            if (text != null) text.text = label;
        }
    }
}
