using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 依頼人が座る椅子（床屋の椅子のような、革の背もたれ・ひじ掛け・頭あて付き）と、まわりの暗い部屋を作る。
    /// 大きさと位置は、座らせた体の骨の位置から決める（モデルの大きさが変わっても合う）。
    /// 立方体と円柱を組み合わせただけの簡単な形。材質は Unity に最初から入っている Standard。
    /// </summary>
    public static class BarberChair
    {
        static readonly Color Leather = new Color(0.13f, 0.03f, 0.025f);
        static readonly Color Metal = new Color(0.30f, 0.30f, 0.30f);
        static readonly Color Floor = new Color(0.06f, 0.06f, 0.055f);
        static readonly Color Wall = new Color(0.07f, 0.075f, 0.07f);

        /// <summary>体の向きと大きさの目安</summary>
        struct Frame
        {
            public Vector3 up, fwd, left, hip;
            public float u; // ももの長さ（大きさの目安）
            public float floorY;
        }

        static Frame Measure(FaceModel model)
        {
            var seat = model.Seat;
            var f = new Frame();
            f.up = model.transform.up;
            f.fwd = seat.Forward(f.up);
            f.left = Vector3.ProjectOnPlane(seat.Knee(true) - seat.Knee(false), f.up).normalized;
            f.hip = seat.HipCenter;
            f.u = Vector3.Distance(f.hip, (seat.Knee(true) + seat.Knee(false)) * 0.5f);
            f.floorY = Vector3.Dot(Vector3.Lerp(seat.Foot(true), seat.Foot(false), 0.5f), f.up) - 0.18f * f.u;
            return f;
        }

        /// <summary>椅子を作る。顔を回すと一緒に回るように、モデルの子にする</summary>
        public static GameObject BuildChair(FaceModel model)
        {
            var seat = model.Seat;
            var f = Measure(model);
            float u = f.u;
            var root = new GameObject("Chair");
            root.transform.SetParent(model.transform, true);
            var leather = CreateMaterial("ChairLeather", Leather, 0.45f, 0f);
            var metal = CreateMaterial("ChairMetal", Metal, 0.6f, 0.8f);

            float shoulderWidth = Vector3.Distance(seat.Shoulder(true), seat.Shoulder(false));
            float seatTop = Vector3.Dot(f.hip, f.up) - 0.18f * u;
            Vector3 OnAxis(float forward, float side, float height)
                => Vector3.ProjectOnPlane(f.hip, f.up) + f.fwd * forward + f.left * side + f.up * height;

            // 座面（腰の少し後ろから、ひざの少し手前まで）
            float seatW = shoulderWidth * 1.25f;
            Block("Seat", root, OnAxis(0.30f * u, 0f, seatTop - 0.12f * u), new Vector3(seatW, 0.24f * u, 1.3f * u), f, leather);

            // 背もたれ（背中の後ろ。座面から肩の高さまで）
            float shoulderY = Vector3.Dot((seat.Shoulder(true) + seat.Shoulder(false)) * 0.5f, f.up);
            float backH = shoulderY - seatTop + 0.15f * u;
            Block("Back", root, OnAxis(-0.42f * u, 0f, seatTop + backH * 0.5f), new Vector3(seatW, backH, 0.22f * u), f, leather);

            // 頭あて（首の後ろ）
            // 顔の真ん中の点（目と口の間）の高さ。頭あてはその少し下（首の後ろ）に置く
            float headY = model.FacePoint != null ? Vector3.Dot(model.FacePoint.position, f.up) : shoulderY + 1.2f * u;
            Block("HeadRest", root, OnAxis(-0.55f * u, 0f, headY - 0.45f * u), new Vector3(shoulderWidth * 0.6f, 0.5f * u, 0.2f * u), f, leather);
            Block("HeadRestPost", root, OnAxis(-0.55f * u, 0f, (seatTop + backH + headY - 0.45f * u) * 0.5f), new Vector3(0.08f * u, Mathf.Max(0.01f, headY - 0.45f * u - seatTop - backH), 0.08f * u), f, metal);

            // ひじ掛け（ひじの下、左右）
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0;
                Vector3 elbow = seat.Elbow(left);
                float side = Vector3.Dot(elbow - f.hip, f.left) + (left ? 0.12f : -0.12f) * u;
                float top = Vector3.Dot(elbow, f.up) - 0.10f * u;
                Block(left ? "ArmL" : "ArmR", root, OnAxis(0.25f * u, side, top - 0.08f * u), new Vector3(0.28f * u, 0.16f * u, 1.1f * u), f, leather);
                Block(left ? "ArmPostL" : "ArmPostR", root, OnAxis(0.25f * u, side, (top + seatTop) * 0.5f), new Vector3(0.08f * u, Mathf.Max(0.01f, top - seatTop), 0.08f * u), f, metal);
            }

            // 脚（真ん中の柱と、床の丸い台）
            float poleH = Mathf.Max(0.01f, seatTop - 0.24f * u - f.floorY);
            Cylinder("Pole", root, OnAxis(0.2f * u, 0f, f.floorY + poleH * 0.5f), 0.15f * u, poleH, f, metal);
            Cylinder("Base", root, OnAxis(0.2f * u, 0f, f.floorY + 0.03f * u), 0.75f * u, 0.06f * u, f, metal);
            return root;
        }

        /// <summary>まわりの暗い部屋（床と奥の壁）。顔を回しても動かない</summary>
        public static GameObject BuildRoom(FaceModel model)
        {
            var f = Measure(model);
            var root = new GameObject("Room");
            var floor = CreateMaterial("RoomFloor", Floor, 0.25f, 0f);
            var wall = CreateMaterial("RoomWall", Wall, 0.05f, 0f);
            float big = 40f * f.u;
            Block("Floor", root, Vector3.ProjectOnPlane(f.hip, f.up) + f.up * (f.floorY - 0.05f * f.u), new Vector3(big, 0.1f * f.u, big), f, floor);
            Block("BackWall", root, Vector3.ProjectOnPlane(f.hip, f.up) - f.fwd * (6f * f.u) + f.up * (f.floorY + big * 0.25f), new Vector3(big, big * 0.5f, 0.2f * f.u), f, wall);
            return root;
        }

        static void Block(string name, GameObject parent, Vector3 center, Vector3 size, Frame f, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Prepare(go, name, parent, m);
            go.transform.position = center;
            go.transform.rotation = Quaternion.LookRotation(f.fwd, f.up); // x = 横、y = 上、z = 前
            SetWorldScale(go.transform, size);
        }

        static void Cylinder(string name, GameObject parent, Vector3 center, float radius, float height, Frame f, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Prepare(go, name, parent, m);
            go.transform.position = center;
            go.transform.rotation = Quaternion.LookRotation(f.fwd, f.up);
            SetWorldScale(go.transform, new Vector3(radius * 2f, height * 0.5f, radius * 2f)); // 円柱の高さは scale.y の 2 倍
        }

        static void Prepare(GameObject go, string name, GameObject parent, Material m)
        {
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>()); // 塗るときの当たり判定は顔だけにする
            go.transform.SetParent(parent.transform, false);
            go.GetComponent<Renderer>().sharedMaterial = m;
        }

        /// <summary>親の大きさ（モデルは拡大されている）を打ち消して、見た目の大きさを size にする</summary>
        static void SetWorldScale(Transform t, Vector3 size)
        {
            Vector3 p = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(size.x / p.x, size.y / p.y, size.z / p.z);
        }

        static Material CreateMaterial(string name, Color color, float smoothness, float metallic)
        {
            var m = new Material(Shader.Find("Standard")) { name = name, color = color };
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            return m;
        }
    }
}
