using System.Collections.Generic;
using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// MakeHuman のモデル（骨の名前が Game_engine の形：thigh_l・calf_l など）を、椅子に座った姿勢にする。
    /// 脚と腕の骨だけを曲げる。背骨・首・頭は動かさないので、頭（顔）の形と位置は立っているときと同じまま。
    /// （そのおかげで、テープで変えた顔の形を、立った姿の体にもそのまま移せる）
    ///
    /// 仕組み：骨ごとに「次の骨へ向かう方向」を、決めた方向（前・下など）へ直接回す。
    /// Restore で元の姿勢（立った姿）に戻せる。
    /// </summary>
    public class SeatedPose
    {
        readonly Transform root;
        readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        readonly Dictionary<Transform, Quaternion> original = new Dictionary<Transform, Quaternion>();

        // 骨と、その骨の向きを測るための次の骨
        static readonly (string bone, string child)[] Chain =
        {
            ("thigh_l", "calf_l"), ("calf_l", "foot_l"), ("foot_l", "ball_l"),
            ("thigh_r", "calf_r"), ("calf_r", "foot_r"), ("foot_r", "ball_r"),
            ("upperarm_l", "lowerarm_l"), ("lowerarm_l", "hand_l"), ("hand_l", "middle_01_l"),
            ("upperarm_r", "lowerarm_r"), ("lowerarm_r", "hand_r"), ("hand_r", "middle_01_r"),
        };

        SeatedPose(Transform root)
        {
            this.root = root;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (!bones.ContainsKey(n)) bones[n] = t;
            }
        }

        /// <summary>座らせられるモデルなら作る（骨の名前が合わなければ null）</summary>
        public static SeatedPose TryCreate(Transform root)
        {
            var p = new SeatedPose(root);
            foreach (var (b, c) in Chain)
                if (p.Find(b) == null || p.Find(c) == null) return null;
            if (p.Find("pelvis") == null) return null;
            return p;
        }

        public Transform Find(string name) => bones.TryGetValue(name, out var t) ? t : null;

        /// <summary>体の前の向き（つま先の向き。上下の成分は除く）</summary>
        public Vector3 Forward(Vector3 up)
        {
            Vector3 f = Vector3.ProjectOnPlane(Find("ball_l").position - Find("foot_l").position, up)
                      + Vector3.ProjectOnPlane(Find("ball_r").position - Find("foot_r").position, up);
            return f.sqrMagnitude > 1e-8f ? f.normalized : root.forward;
        }

        /// <summary>座った姿勢にする。up はモデルの上の向き</summary>
        public void Apply(Vector3 up)
        {
            Vector3 fwd = Forward(up);
            // 体の左の向き（thigh_l の方）
            Vector3 left = Vector3.ProjectOnPlane(Find("thigh_l").position - Find("thigh_r").position, up).normalized;

            foreach (var (b, _) in Chain)
            {
                var t = Find(b);
                if (!original.ContainsKey(t)) original[t] = t.localRotation;
            }

            for (int i = 0; i < 2; i++)
            {
                string s = i == 0 ? "_l" : "_r";
                float side = i == 0 ? 1f : -1f;
                // 脚：ももは前へ水平、すねは真下、足は前
                Aim("thigh" + s, "calf" + s, fwd + left * side * 0.12f + up * 0.05f);
                Aim("calf" + s, "foot" + s, -up + fwd * 0.15f);
                Aim("foot" + s, "ball" + s, fwd - up * 0.3f);
                // 腕：上の腕は下へ少し外に開き、前の腕は前へ（ひじ掛けに乗せる）
                Aim("upperarm" + s, "lowerarm" + s, -up + fwd * 0.05f + left * side * 0.30f);
                Aim("lowerarm" + s, "hand" + s, fwd - up * 0.05f + left * side * 0.02f);
                Aim("hand" + s, "middle_01" + s, fwd - up * 0.15f - left * side * 0.1f);
            }
        }

        /// <summary>立った姿（座らせる前）に戻す</summary>
        public void Restore()
        {
            foreach (var kv in original) kv.Key.localRotation = kv.Value;
        }

        /// <summary>腰の左右の骨の真ん中（座面の高さの目安）</summary>
        public Vector3 HipCenter => (Find("thigh_l").position + Find("thigh_r").position) * 0.5f;

        /// <summary>左右のひざの位置</summary>
        public Vector3 Knee(bool left) => Find(left ? "calf_l" : "calf_r").position;

        /// <summary>左右のかかとの下あたり（床の高さの目安）</summary>
        public Vector3 Foot(bool left) => Find(left ? "foot_l" : "foot_r").position;

        /// <summary>左右のひじの位置</summary>
        public Vector3 Elbow(bool left) => Find(left ? "lowerarm_l" : "lowerarm_r").position;

        /// <summary>左右の手首の位置</summary>
        public Vector3 Wrist(bool left) => Find(left ? "hand_l" : "hand_r").position;

        /// <summary>左右の肩の位置</summary>
        public Vector3 Shoulder(bool left) => Find(left ? "upperarm_l" : "upperarm_r").position;

        void Aim(string bone, string child, Vector3 direction)
        {
            var t = Find(bone);
            var c = Find(child);
            Vector3 current = c.position - t.position;
            if (current.sqrMagnitude < 1e-10f || direction.sqrMagnitude < 1e-10f) return;
            t.rotation = Quaternion.FromToRotation(current, direction.normalized) * t.rotation;
        }
    }
}
