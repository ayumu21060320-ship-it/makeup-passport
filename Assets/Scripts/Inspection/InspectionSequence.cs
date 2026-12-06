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
    ///    不合格（＝失敗）：顔に水をかけられ、化粧が上から筋になって流れ落ち、すっぴんを晒される。
    ///    そのあと警備員が2人出てきて、両脇を抱えて別室へ連れて行く
    /// 4) 結果（部位ごとの点数）を出して終わり。「最初から」でやり直し
    ///
    /// 審査の場所（床・ブース・審査官・客の体・ゲート・水しぶき・カメラ）はシーン自動作成が置く。
    /// 今は仮の形（箱やカプセル）。本物のモデルが来たら差し替える。
    /// </summary>
    public class InspectionSequence : MonoBehaviour
    {
        [Header("場所")]
        public Camera cutsceneCamera;      // 演出用のカメラ（ふだんは止めておく）
        public Light[] areaLights = new Light[0]; // 審査の場所の天井の蛍光灯（LightingRig が点け消しする）
        public Transform customer;         // 客（体の親。これを動かして歩かせる）
        public Transform headAnchor;       // 客の首の上（化粧した頭をここに付ける）
        public Transform startPoint;       // 歩き始める所
        public Transform boothPoint;       // ブースの前（ここで止まる）
        public Transform exitPoint;        // ゲートの先（合格のとき歩いていく所）
        public Transform inspectorHead;    // 審査官の頭（カメラの向きに使う）
        public ParticleSystem waterSplash; // 水しぶき
        public Transform passportProp;     // 審査官が手に持つパスポート（子の "Photo" に写真を貼る）
        public Transform passportHoldPoint; // パスポートを掲げる位置（審査官の顔の横）
        public HumanoidPoser inspectorPoser; // 審査官が人のモデルのとき、腕を上げる（無くても動く）
        public Transform guardLeft;        // 警備員（失敗のときだけ出てくる）
        public Transform guardRight;
        public Transform detentionDoor;    // 別室の扉の前（警備員が出てきて、客を連れて行く所）

        [Header("画面")]
        public GameObject editUI;          // メイク画面の UI（演出のあいだは隠す）
        public GameObject captionPanel;    // 下に出るセリフの帯
        public Text captionText;
        public GameObject passportPanel;   // 審査官が見ているパスポート
        public PassportCardUI passportCard;
        public GameObject stampPanel;      // 「入国許可」のスタンプ
        public JudgeResultUI judgeResult;  // 最後に出す結果
        public Image fadePanel;            // 画面を暗くする黒い板（連れて行かれたあと）

        [Header("調整")]
        [Tooltip("客に付けたときの頭の大きさ（メイク画面の頭の大きさに対する割合）")]
        public float headScale = 0.17f;
        public float walkSpeed = 1.6f;     // 歩く速さ（1 秒に進む距離）
        public float washSeconds = 2.5f;   // 化粧が流れ落ちるまでの時間

        public bool IsPlaying { get; private set; }

        /// <summary>演出が終わったとき（結果を出す前）に呼ぶ。null なら結果の窓を出して「最初から」にする</summary>
        public System.Action<JudgeResult> Finished;

        void Awake()
        {
            if (cutsceneCamera != null) cutsceneCamera.enabled = false;
            SetActive(captionPanel, false);
            SetActive(passportPanel, false);
            SetActive(stampPanel, false);
            SetActive(guardLeft != null ? guardLeft.gameObject : null, false);
            SetActive(guardRight != null ? guardRight.gameObject : null, false);
            SetActive(fadePanel != null ? fadePanel.gameObject : null, false);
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

            if (face.IsPlaceholder)
            {
                // 仮の頭：化粧した頭を、客の仮の体の首の上に付ける
                var head = face.transform;
                Vector3 headSize = head.localScale;
                head.SetParent(headAnchor, false);
                head.localPosition = Vector3.zero;
                head.localRotation = Quaternion.Euler(0f, 180f, 0f); // 顔（-Z 向き）を進む方向（+Z）に向ける
                head.localScale = headSize * headScale;
            }
            else
            {
                // 本物のモデル：全身（服・髪付き）をそのまま客にする。仮の体は隠し、カメラは顔の真ん中の点を見る
                var body = customer.Find("Body");
                if (body != null) body.gameObject.SetActive(false);
                headAnchor = face.AttachForCutscene(customer);
            }

            customer.position = startPoint.position;
            customer.rotation = startPoint.rotation;

            // ---- 1) ブースまで歩く（横から少し後ろを、ついていくカメラ） ----
            yield return Walk(startPoint.position, boothPoint.position, new Vector3(2.4f, 1.2f, -3.2f));

            // ---- 2) 審査官が見比べる（パスポートを顔の横に掲げて、写真と客の顔を見比べる） ----
            if (passportCard != null) passportCard.SetPhoto(passportTexture);
            SetPropPhoto(passportTexture);
            yield return Say("審査官「パスポートを拝見します」", 1.0f, ShotOverInspector);
            yield return RaisePassport(true);
            yield return Say("審査官「……」", 1.4f, ShotCompare);
            SetActive(passportPanel, true);
            yield return Say("審査官「…………」", 1.4f, ShotFaceCloseUp);
            SetActive(passportPanel, false);
            yield return Say("審査官「………………」", 1.0f, ShotCompare);
            yield return RaisePassport(false);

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

                var wash = new MakeupWash(document.Stack, face.DownInDocument); // 顔の上から下へ流れる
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
                if (guardLeft != null && guardRight != null && detentionDoor != null)
                    yield return TakenAway();
                SetActive(captionPanel, false);
                judgeResult.verdictTextOverride = "失敗…… 入国できなかった";
            }

            // ---- 4) 結果を出して終わり ----
            if (Finished != null)
            {
                Finished(result);
                yield break;
            }
            judgeResult.Show(result);
            judgeResult.SetCloseButton("最初から", () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
        }

        // ---------------- 失敗：別室へ連れて行かれる ----------------

        IEnumerator TakenAway()
        {
            yield return Say("審査官「警備員！」", 1.0f, ShotWide);

            // 警備員が扉から出てきて、客の両脇につく
            Vector3 door = detentionDoor.position;
            Vector3 c = customer.position;
            Vector3 toDoor = (door - c); toDoor.y = 0f; toDoor.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toDoor); // 進む方向から見た右
            guardLeft.gameObject.SetActive(true);
            guardRight.gameObject.SetActive(true);
            guardLeft.position = door + side * 0.3f;
            guardRight.position = door - side * 0.3f;
            guardLeft.rotation = guardRight.rotation = Quaternion.LookRotation(-toDoor, Vector3.up); // 客の方を向いて出てくる
            Vector3 leftSpot = c - side * 0.55f, rightSpot = c + side * 0.55f;
            SetActive(captionPanel, false);

            float seconds = Vector3.Distance(door, c) / (walkSpeed * 1.6f); // 警備員は早足
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                MoveWalker(guardLeft, Vector3.Lerp(door + side * 0.3f, leftSpot, k), t);
                MoveWalker(guardRight, Vector3.Lerp(door - side * 0.3f, rightSpot, k), t);
                ShotWide();
                yield return null;
            }

            // 両脇を抱えて扉まで連れて行く（客は少し暴れる）
            yield return Say("客「ちょ、ちょっと待って……！」", 0.8f, ShotWide);
            Quaternion face = Quaternion.LookRotation(toDoor, Vector3.up);
            guardLeft.rotation = guardRight.rotation = face;
            Vector3 end = door - toDoor * 0.2f;
            seconds = Vector3.Distance(c, end) / walkSpeed;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                Vector3 p = Vector3.Lerp(c, end, t / seconds);
                MoveWalker(customer, p, t);
                customer.rotation = face * Quaternion.Euler(0f, Mathf.Sin(t * 14f) * 18f, Mathf.Sin(t * 11f) * 6f); // じたばた
                MoveWalker(guardLeft, p - side * 0.55f, t);
                MoveWalker(guardRight, p + side * 0.55f, t);
                ShotWide();
                yield return null;
            }

            // 扉の向こうへ消えて、画面が暗くなる
            if (fadePanel != null)
            {
                fadePanel.gameObject.SetActive(true);
                for (float t = 0f; t < 1f; t += Time.deltaTime)
                {
                    fadePanel.color = new Color(0f, 0f, 0f, t);
                    yield return null;
                }
                fadePanel.color = Color.black;
            }
            yield return Say("そのまま別室へ連れて行かれた……", 2.2f, null);
        }

        /// <summary>歩いている人を p の位置に置く（上下に少し揺らす）</summary>
        static void MoveWalker(Transform walker, Vector3 p, float t)
        {
            p.y += Mathf.Abs(Mathf.Sin(t * 9f)) * 0.05f;
            walker.position = p;
        }

        /// <summary>引きの構図：ブースの前と別室の扉が両方入るように、斜め前から</summary>
        void ShotWide()
        {
            cutsceneCamera.fieldOfView = 45f;
            Vector3 c = customer.position;
            Vector3 mid = (c + detentionDoor.position) * 0.5f + Vector3.up * 1.1f;
            cutsceneCamera.transform.position = mid + new Vector3(2.5f, 1.4f, -5.5f);
            cutsceneCamera.transform.LookAt(mid);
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

        // ---------------- パスポートを掲げる ----------------

        Vector3 propRestPosition;
        Quaternion propRestRotation;
        bool propRestSaved;

        /// <summary>手に持つパスポートの写真の面に、お手本の写真を貼る（縦長 3:4 に合わせて左右を切る）</summary>
        void SetPropPhoto(Texture texture)
        {
            if (passportProp == null) return;
            var photo = passportProp.Find("Photo");
            if (photo == null) return;
            var mat = photo.GetComponent<Renderer>().material;
            mat.mainTexture = texture;
            mat.mainTextureScale = new Vector2(0.75f, 1f);
            mat.mainTextureOffset = new Vector2(0.125f, 0f);
        }

        /// <summary>up = true で机の上から顔の横へ持ち上げる、false で机に戻す</summary>
        IEnumerator RaisePassport(bool up)
        {
            if (passportProp == null || passportHoldPoint == null) yield break;
            if (inspectorPoser != null) inspectorPoser.raiseRightArm = up;
            if (!propRestSaved)
            {
                propRestPosition = passportProp.position;
                propRestRotation = passportProp.rotation;
                propRestSaved = true;
            }
            Vector3 fromPos = up ? propRestPosition : passportHoldPoint.position;
            Vector3 toPos = up ? passportHoldPoint.position : propRestPosition;
            Quaternion fromRot = up ? propRestRotation : passportHoldPoint.rotation;
            Quaternion toRot = up ? passportHoldPoint.rotation : propRestRotation;
            const float seconds = 0.6f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                passportProp.position = Vector3.Lerp(fromPos, toPos, k);
                passportProp.rotation = Quaternion.Slerp(fromRot, toRot, k);
                yield return null;
            }
            passportProp.position = toPos;
            passportProp.rotation = toRot;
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

        /// <summary>客の右肩ごしに、パスポートを掲げて見比べる審査官を映す（参考の写真と同じ構図）</summary>
        void ShotCompare()
        {
            cutsceneCamera.fieldOfView = 38f;
            Vector3 target = passportProp != null ? (inspectorHead.position + passportProp.position) * 0.5f : inspectorHead.position;
            cutsceneCamera.transform.position = headAnchor.position + new Vector3(0.55f, 0.15f, -1.1f);
            cutsceneCamera.transform.LookAt(target);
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
            cutsceneCamera.transform.position = mid + new Vector3(2.2f, 0.4f, -2.2f); // ブースの仕切りに隠れない、客の側の斜めから
            cutsceneCamera.transform.LookAt(mid);
        }

        static void SetActive(GameObject go, bool active)
        {
            if (go != null) go.SetActive(active);
        }
    }
}
