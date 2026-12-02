using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// アニメーションが付いていない人型のモデル（Human Character Dummy など）に、簡単な姿勢をコードで付ける。
    /// - 立っている：腕を下ろす（そのままだと T の字に腕を広げてしまうため）
    /// - 歩いている：位置が動いていれば、足と腕を前後に振る（自動で判定）
    /// - パスポートを掲げる：右腕を前に上げる（raiseRightArm = true の間）
    ///
    /// 仕組み：腕と足の骨だけを、毎フレーム「この方向を向け」と直接回す。
    /// 体（腰）の位置には触らないので、モデルがどこかへ動いてしまうことはない。
    /// 向きはモデルの向き（前 = +Z、右 = +X、上 = +Y）で考える。
    /// モデルの Rig が Humanoid であることが必要（骨の場所を Unity に教えてもらうため）。
    /// </summary>
    public class HumanoidPoser : MonoBehaviour
    {
        [Tooltip("腕を下ろす角度（度）。90 で真下。T の字のままなら大きく、体にめり込むなら小さくする")]
        public float armsDownAngle = 75f;
        [Tooltip("歩くときの足の振り（度）")]
        public float legSwingAngle = 25f;
        [Tooltip("歩くときの腕の振り（度）")]
        public float armSwingAngle = 20f;
        [Tooltip("1 秒あたりの歩幅のくり返し回数")]
        public float stepRate = 1.8f;

        [Tooltip("true の間、右腕を前に上げる（パスポートを掲げる）")]
        public bool raiseRightArm;

        /// <summary>1本の骨：最初の向き（モデルから見た向き）と、次の骨への方向</summary>
        class Bone
        {
            public Transform t;
            public Quaternion initial;   // モデルから見た最初の回転
            public Vector3 initialDir;   // モデルから見た、次の骨への最初の方向
        }

        Bone lUpperArm, rUpperArm, lLowerArm, rLowerArm, lUpperLeg, rUpperLeg, lLowerLeg, rLowerLeg;
        Vector3 lastPosition;
        float walkPhase, walkAmount, raiseAmount;
        bool ready;

        void Start()
        {
            var animator = GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
            {
                Debug.LogWarning($"[Makeup] {name}: 人型（Humanoid）のモデルではないので、姿勢を付けられません。モデルの Rig を Humanoid にしてください。");
                enabled = false;
                return;
            }

            lUpperArm = Make(animator, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm);
            rUpperArm = Make(animator, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm);
            lLowerArm = Make(animator, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            rLowerArm = Make(animator, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            lUpperLeg = Make(animator, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg);
            rUpperLeg = Make(animator, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg);
            lLowerLeg = Make(animator, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            rLowerLeg = Make(animator, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);

            // 動かすのはこの部品だけにする（Animator が骨を上書きしないように止める）
            animator.enabled = false;
            lastPosition = transform.position;
            ready = true;
        }

        Bone Make(Animator animator, HumanBodyBones bone, HumanBodyBones child)
        {
            Transform t = animator.GetBoneTransform(bone);
            Transform c = animator.GetBoneTransform(child);
            if (t == null || c == null) return null;
            Quaternion toModel = Quaternion.Inverse(transform.rotation);
            return new Bone
            {
                t = t,
                initial = toModel * t.rotation,
                initialDir = (toModel * (c.position - t.position)).normalized,
            };
        }

        void LateUpdate()
        {
            if (!ready) return;

            // 動いた量から、歩いているかを決める
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            lastPosition = transform.position;
            walkAmount = Mathf.MoveTowards(walkAmount, delta.magnitude / dt > 0.2f ? 1f : 0f, dt * 4f);
            if (walkAmount > 0f) walkPhase += dt * stepRate * Mathf.PI * 2f;
            raiseAmount = Mathf.MoveTowards(raiseAmount, raiseRightArm ? 1f : 0f, dt * 3f);
            float swing = Mathf.Sin(walkPhase) * walkAmount; // -1〜1

            // ---- 腕：下ろして、歩くときは足と逆に前後に振る ----
            float down = armsDownAngle * Mathf.Deg2Rad;
            Vector3 leftArm = new Vector3(-Mathf.Cos(down), -Mathf.Sin(down), 0f);  // 左腕（モデルの左 = -X）
            Vector3 rightArm = new Vector3(Mathf.Cos(down), -Mathf.Sin(down), 0f);  // 右腕（モデルの右 = +X）
            leftArm = Forward(leftArm, -swing * armSwingAngle);
            rightArm = Forward(rightArm, swing * armSwingAngle);
            // パスポートを掲げる：右腕を前に出し、ひじを曲げて手を顔の高さへ
            Vector3 rightRaised = new Vector3(0.35f, -0.15f, 0.92f).normalized;
            rightArm = Vector3.Slerp(rightArm, rightRaised, raiseAmount);
            Vector3 rightForearm = Vector3.Slerp(rightArm, new Vector3(-0.1f, 0.85f, 0.5f).normalized, raiseAmount);

            Aim(lUpperArm, leftArm);
            Aim(rUpperArm, rightArm);
            Aim(lLowerArm, Forward(leftArm, 10f));   // ひじを少しだけ曲げる
            Aim(rLowerArm, raiseAmount > 0f ? rightForearm : Forward(rightArm, 10f));

            // ---- 足：前後に振って、後ろに来た足のひざを曲げる ----
            Vector3 lLeg = Forward(Vector3.down, swing * legSwingAngle);
            Vector3 rLeg = Forward(Vector3.down, -swing * legSwingAngle);
            Aim(lUpperLeg, lLeg);
            Aim(rUpperLeg, rLeg);
            Aim(lLowerLeg, Forward(lLeg, -Mathf.Max(0f, -swing) * 35f)); // 後ろの足はひざが曲がる（足先が後ろへ）
            Aim(rLowerLeg, Forward(rLeg, -Mathf.Max(0f, swing) * 35f));
        }

        /// <summary>方向 dir を、前（+Z）の方へ angle 度だけ倒す（右 = +X の軸のまわりに回す）</summary>
        static Vector3 Forward(Vector3 dir, float angle) => Quaternion.AngleAxis(-angle, Vector3.right) * dir;

        /// <summary>骨を、モデルから見て dir の方向に向ける（最初の姿勢からの回転で）</summary>
        void Aim(Bone b, Vector3 dir)
        {
            if (b == null) return;
            Quaternion turn = Quaternion.FromToRotation(b.initialDir, dir.normalized);
            b.t.rotation = transform.rotation * (turn * b.initial);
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
