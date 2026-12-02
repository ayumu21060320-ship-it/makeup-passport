using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// アニメーションが付いていない人型のモデル（Human Character Dummy など）に、簡単な姿勢をコードで付ける。
    /// - 立っている：腕を下ろす（そのままだと T の字に腕を広げてしまうため）
    /// - 歩いている：位置が動いていれば、足と腕を前後に振る（自動で判定）
    /// - パスポートを掲げる：右腕を前に上げる（raiseRightArm = true の間）
    ///
    /// 仕組み：Unity の人型（Humanoid）の「筋肉」の値（-1〜1）を毎フレーム書き換える（HumanPoseHandler）。
    /// モデルの Rig が Humanoid になっていることが必要。腕の下ろし具合などは Inspector で調整できる。
    /// </summary>
    public class HumanoidPoser : MonoBehaviour
    {
        [Tooltip("腕を下ろす量（大きいほど下がる）。T の字のままなら大きく、体にめり込むなら小さくする")]
        public float armsDown = 0.65f;
        [Tooltip("歩くときの足の振りの大きさ")]
        public float legSwing = 0.45f;
        [Tooltip("歩くときの腕の振りの大きさ")]
        public float armSwing = 0.35f;
        [Tooltip("1 秒あたりの歩幅のくり返し回数")]
        public float stepRate = 1.8f;

        [Tooltip("true の間、右腕を前に上げる（パスポートを掲げる）")]
        public bool raiseRightArm;

        Animator animator;
        HumanPoseHandler handler;
        HumanPose pose;
        Vector3 lastPosition;
        float walkPhase;
        float walkAmount; // 0 = 止まっている、1 = 歩いている（なめらかに切り替える）
        float raiseAmount;

        // 使う筋肉の番号（名前から探す）
        int lArmDownUp, rArmDownUp, lArmFrontBack, rArmFrontBack, lForearm, rForearm;
        int lLegFrontBack, rLegFrontBack, lKnee, rKnee;

        void Start()
        {
            animator = GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
            {
                Debug.LogWarning($"[Makeup] {name}: 人型（Humanoid）のモデルではないので、姿勢を付けられません。モデルの Rig を Humanoid にしてください。");
                enabled = false;
                return;
            }
            handler = new HumanPoseHandler(animator.avatar, animator.transform);
            lastPosition = transform.position;

            lArmDownUp = Muscle("Left Arm Down-Up");
            rArmDownUp = Muscle("Right Arm Down-Up");
            lArmFrontBack = Muscle("Left Arm Front-Back");
            rArmFrontBack = Muscle("Right Arm Front-Back");
            lForearm = Muscle("Left Forearm Stretch");
            rForearm = Muscle("Right Forearm Stretch");
            lLegFrontBack = Muscle("Left Upper Leg Front-Back");
            rLegFrontBack = Muscle("Right Upper Leg Front-Back");
            lKnee = Muscle("Left Lower Leg Stretch");
            rKnee = Muscle("Right Lower Leg Stretch");
        }

        static int Muscle(string name) => System.Array.IndexOf(HumanTrait.MuscleName, name);

        void LateUpdate()
        {
            if (handler == null) return;

            // 動いた量から、歩いているかを決める
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            lastPosition = transform.position;
            float speed = delta.magnitude / dt;
            walkAmount = Mathf.MoveTowards(walkAmount, speed > 0.2f ? 1f : 0f, dt * 4f);
            if (walkAmount > 0f) walkPhase += dt * stepRate * Mathf.PI * 2f;
            raiseAmount = Mathf.MoveTowards(raiseAmount, raiseRightArm ? 1f : 0f, dt * 3f);

            handler.GetHumanPose(ref pose);
            float swing = Mathf.Sin(walkPhase) * walkAmount;

            // 腕：下ろして、歩くときは足と逆に振る
            Set(lArmDownUp, -armsDown);
            Set(rArmDownUp, Mathf.Lerp(-armsDown, 0.35f, raiseAmount));
            Set(lArmFrontBack, -swing * armSwing);
            Set(rArmFrontBack, Mathf.Lerp(swing * armSwing, 0.9f, raiseAmount));
            Set(lForearm, 0.9f);
            Set(rForearm, Mathf.Lerp(0.9f, 0.1f, raiseAmount));

            // 足：前後に振って、後ろに来た足のひざを少し曲げる
            Set(lLegFrontBack, swing * legSwing);
            Set(rLegFrontBack, -swing * legSwing);
            Set(lKnee, 1f - Mathf.Max(0f, -swing) * 0.6f);
            Set(rKnee, 1f - Mathf.Max(0f, swing) * 0.6f);

            handler.SetHumanPose(ref pose);
        }

        void Set(int muscle, float value)
        {
            if (muscle >= 0 && pose.muscles != null && muscle < pose.muscles.Length)
                pose.muscles[muscle] = Mathf.Clamp(value, -1f, 1f);
        }

        void OnDestroy()
        {
            handler?.Dispose();
        }

        /// <summary>頭の骨（カメラの向きに使う）。人型でなければ null</summary>
        public static Transform FindHead(GameObject model)
        {
            var anim = model.GetComponentInChildren<Animator>();
            if (anim == null || anim.avatar == null || !anim.avatar.isHuman) return null;
            return anim.GetBoneTransform(HumanBodyBones.Head);
        }
    }
}
