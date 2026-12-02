using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// 「審査へ送る」のあとの演出。
    /// 1) 客が審査官のブースまで歩いていく
    /// 2) 審査官がパスポートと顔を見比べる
    /// 3) 合格：「入国許可」のスタンプ → ゲートを通っていく
    ///    不合格（＝失敗）：顔に水をかけられ、化粧が上から筋になって流れ落ち、すっぴんを晒される
    /// 4) 結果（部位ごとの点数）を出して終わり。「最初から」でやり直し
    ///
    /// 審査の場所（床・ブース・審査官・客の体・ゲート・水しぶき・カメラ）はシーン自動作成が置く。
    /// 今は仮の形（箱やカプセル）。本物のモデルが来たら差し替える。
    /// </summary>
    public class InspectionSequence : MonoBehaviour
    {
        [Header("場所")]
        public Camera cutsceneCamera;      // 演出用のカメラ（ふだんは止めておく）
        public Transform customer;         // 客（体の親。これを動かして歩かせる）
        public Transform headAnchor;       // 客の首の上（化粧した頭をここに付ける）
        public Transform startPoint;       // 歩き始める所
        public Transform boothPoint;       // ブースの前（ここで止まる）
        public Transform exitPoint;        // ゲートの先（合格のとき歩いていく所）
        public Transform inspectorHead;    // 審査官の頭（カメラの向きに使う）
        public ParticleSystem waterSplash; // 水しぶき

        [Header("画面")]
        public GameObject editUI;          // メイク画面の UI（演出のあいだは隠す）
        public GameObject captionPanel;    // 下に出るセリフの帯
        public Text captionText;
        public GameObject passportPanel;   // 審査官が見ているパスポート写真
        public RawImage passportImage;
        public GameObject stampPanel;      // 「入国許可」のスタンプ
        public JudgeResultUI judgeResult;  // 最後に出す結果

        [Header("調整")]
        [Tooltip("客に付けたときの頭の大きさ（メイク画面の頭の大きさに対する割合）")]
        public float headScale = 0.17f;
        public float walkSpeed = 1.6f;     // 歩く速さ（1 秒に進む距離）
        public float washSeconds = 2.5f;   // 化粧が流れ落ちるまでの時間

        public bool IsPlaying { get; private set; }

        void Awake()
        {
            if (cutsceneCamera != null) cutsceneCamera.enabled = false;
            SetActive(captionPanel, false);
            SetActive(passportPanel, false);
            SetActive(stampPanel, false);
        }

        /// <summary>演出を始める（審査の結果はもう出ている）</summary>
        public void Play(JudgeResult result, FaceModel face, MakeupDocument document, ModelPaintView paintView, Texture passportTexture)
        {
            if (IsPlaying) return;
            IsPlaying = true;
            StartCoroutine(Run(result, face, document, paintView, passportTexture));
        }

        IEnumerator Run(JudgeResult result, FaceModel face, MakeupDocument document, ModelPaintView paintView, Texture passportTexture)
        {
            // ---- 準備：メイク画面を隠し、化粧した頭を客の体に付ける ----
            SetActive(editUI, false);
            cutsceneCamera.enabled = true;

            var head = face.transform;
            Vector3 headSize = head.localScale;
            head.SetParent(headAnchor, false);
            head.localPosition = Vector3.zero;
            head.localRotation = Quaternion.Euler(0f, 180f, 0f); // 顔（-Z 向き）を進む方向（+Z）に向ける
            head.localScale = headSize * headScale;

            customer.position = startPoint.position;
            customer.rotation = startPoint.rotation;

            // ---- 1) ブースまで歩く（横から少し後ろを、ついていくカメラ） ----
            yield return Walk(startPoint.position, boothPoint.position, new Vector3(2.4f, 1.2f, -3.2f));

            // ---- 2) 審査官が見比べる ----
            yield return Say("審査官「パスポートを拝見します」", 1.6f, ShotOverInspector);
            if (passportImage != null) passportImage.texture = passportTexture;
            SetActive(passportPanel, true);
            yield return Say("審査官「……」", 1.4f, ShotFaceCloseUp);
            yield return Say("審査官「…………」", 1.2f, ShotOverInspector);
            SetActive(passportPanel, false);

            if (result.Passed)
            {
                // ---- 3a) 合格：スタンプ → ゲートを通る ----
                yield return Say("審査官「どうぞ、お通りください」", 1.2f, ShotOverInspector);
                yield return Stamp();
                SetActive(captionPanel, false);
                // 机をよけて横に出てから、ゲートを通る
                Vector3 side = new Vector3(exitPoint.position.x, boothPoint.position.y, boothPoint.position.z);
                yield return Walk(boothPoint.position, side, new Vector3(-2.4f, 1.2f, -3.0f));
                yield return Walk(side, exitPoint.position, new Vector3(-2.4f, 1.2f, -3.0f));
                judgeResult.verdictTextOverride = "合格！ 入国成功";
            }
            else
            {
                // ---- 3b) 不合格：水をかけられて、すっぴんを晒される ----
                yield return Say("審査官「……ちょっと失礼」", 1.4f, ShotOverInspector);
                SetActive(captionPanel, false);
                ShotSide();
                if (waterSplash != null) waterSplash.Play();
                yield return new WaitForSeconds(0.35f); // 水が顔に届くまで

                var wash = new MakeupWash(document.Stack);
                ShotFaceCloseUp();
                captionText.text = "化粧が流れ落ちていく……";
                SetActive(captionPanel, true);
                for (float t = 0f; t < washSeconds; t += Time.deltaTime)
                {
                    wash.Apply(t / washSeconds);
                    paintView.FlushComposite(); // メイク画面は隠れているので、ここで顔のテクスチャに反映する
                    yield return null;
                }
                wash.Apply(1f);
                paintView.FlushComposite();

                yield return Say("すっぴんがバレた！", 2.0f, ShotFaceCloseUp);
                SetActive(captionPanel, false);
                judgeResult.verdictTextOverride = "失敗…… 入国できなかった";
            }

            // ---- 4) 結果を出して終わり ----
            judgeResult.Show(result);
            judgeResult.SetCloseButton("最初から", () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
        }

        // ---------------- 動き ----------------

        IEnumerator Walk(Vector3 from, Vector3 to, Vector3 cameraOffset)
        {
            float distance = Vector3.Distance(from, to);
            float seconds = Mathf.Max(0.5f, distance / walkSpeed);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                Vector3 p = Vector3.Lerp(from, to, k);
                p.y += Mathf.Abs(Mathf.Sin(t * 9f)) * 0.05f; // 歩くときの上下の揺れ
                customer.position = p;
                Follow(cameraOffset);
                yield return null;
            }
            customer.position = to;
            Follow(cameraOffset);
        }

        void Follow(Vector3 offset)
        {
            cutsceneCamera.fieldOfView = 40f;
            cutsceneCamera.transform.position = customer.position + offset;
            cutsceneCamera.transform.LookAt(headAnchor.position - Vector3.up * 0.3f);
        }

        IEnumerator Stamp()
        {
            ShotOverInspector();
            SetActive(stampPanel, true);
            var rt = stampPanel.transform;
            // 大きく出てから、ドンと押される
            for (float t = 0f; t < 0.25f; t += Time.deltaTime)
            {
                rt.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, t / 0.25f);
                yield return null;
            }
            rt.localScale = Vector3.one;
            yield return new WaitForSeconds(1.2f);
            SetActive(stampPanel, false);
        }

        IEnumerator Say(string line, float seconds, System.Action shot)
        {
            shot?.Invoke();
            captionText.text = line;
            SetActive(captionPanel, true);
            yield return new WaitForSeconds(seconds);
        }

        // ---------------- カメラの構図 ----------------

        /// <summary>審査官の肩ごしに客を見る</summary>
        void ShotOverInspector()
        {
            cutsceneCamera.fieldOfView = 35f;
            Vector3 eye = inspectorHead.position + new Vector3(0.45f, 0.15f, 0.35f);
            cutsceneCamera.transform.position = eye;
            cutsceneCamera.transform.LookAt(headAnchor.position);
        }

        /// <summary>客の顔のアップ（正面）</summary>
        void ShotFaceCloseUp()
        {
            cutsceneCamera.fieldOfView = 30f;
            Vector3 front = headAnchor.forward; // 客が向いている方向
            cutsceneCamera.transform.position = headAnchor.position + front * 0.75f + Vector3.up * 0.03f;
            cutsceneCamera.transform.LookAt(headAnchor.position);
        }

        /// <summary>横から、審査官と客の両方を映す（水をかける瞬間）</summary>
        void ShotSide()
        {
            cutsceneCamera.fieldOfView = 40f;
            Vector3 mid = (headAnchor.position + inspectorHead.position) * 0.5f;
            cutsceneCamera.transform.position = mid + new Vector3(3.2f, 0.3f, 0f);
            cutsceneCamera.transform.LookAt(mid);
        }

        static void SetActive(GameObject go, bool active)
        {
            if (go != null) go.SetActive(active);
        }
    }
}
