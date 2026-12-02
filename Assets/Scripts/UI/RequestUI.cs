using System;
using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// 依頼が来たときの画面。依頼人が持ってきた偽造パスポート（お手本）、ひとこと、報酬、制限時間、難しさを出す。
    /// 「引き受ける」でメイクを始め、「断る」で次の依頼人に進む。
    /// </summary>
    public class RequestUI : MonoBehaviour
    {
        public GameObject panel;          // 画面全体（後ろを暗くして、メイク画面を押せなくする）
        public PassportCardUI passportCard;
        public Text messageText;          // 依頼人のひとこと
        public Text detailText;           // 報酬・制限時間・難しさ
        public Text progressText;         // 所持金・これまでの件数
        public Button acceptButton;
        public Button refuseButton;

        public void Show(ClientRequest request, Texture passportPhoto, Action onAccept, Action onRefuse)
        {
            passportCard.SetData(request.passport);
            passportCard.SetPhoto(passportPhoto);

            messageText.text = "「" + request.message + "」";
            int sec = Mathf.RoundToInt(request.timeLimitSeconds);
            string stars = new string('★', request.Difficulty) + new string('☆', 4 - request.Difficulty);
            detailText.text =
                $"報酬　　　¥{request.reward:N0}\n" +
                $"制限時間　{sec / 60}:{sec % 60:00}\n" +
                $"難しさ　　{stars}";
            progressText.text = $"所持金 ¥{GameProgress.Money:N0}　／　入国させた {GameProgress.Succeeded} 件・捕まった {GameProgress.Failed} 件";

            acceptButton.onClick.RemoveAllListeners();
            refuseButton.onClick.RemoveAllListeners();
            acceptButton.onClick.AddListener(() => { panel.SetActive(false); onAccept(); });
            refuseButton.onClick.AddListener(() => onRefuse());
            panel.SetActive(true);
        }
    }
}
