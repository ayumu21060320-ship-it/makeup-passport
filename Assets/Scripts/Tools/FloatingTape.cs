using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// テープの「まだ肌に貼っていない半分」。ドラッグ中だけ、貼った所からマウスの所まで、顔の前に浮いた細い帯として見せる。
    /// 表と裏の両方から見える板（三角形 4 枚）で、色はテープの色（不透明）。
    /// </summary>
    public class FloatingTape
    {
        readonly GameObject go;
        readonly Mesh mesh;
        readonly Vector3[] vertices = new Vector3[4];

        public FloatingTape(Material baseMaterial)
        {
            go = new GameObject("FloatingTape");
            mesh = new Mesh { name = "FloatingTape" };
            mesh.vertices = vertices;
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3, 0, 1, 2, 1, 3, 2 }; // 表と裏
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mat = new Material(baseMaterial.shader) { name = "FloatingTape" };
            mat.color = TapeVisual.TapeColor;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.6f); // テープは少しつやがある
            mr.sharedMaterial = mat;
            go.SetActive(false);
        }

        /// <summary>from（貼った所）から to（つまんでいる所）まで、幅 width の帯を、viewDir（カメラの向き）に向けて置く</summary>
        public void Set(Vector3 from, Vector3 to, float width, Vector3 viewDir)
        {
            Vector3 along = to - from;
            if (along.sqrMagnitude < 1e-8f) { go.SetActive(false); return; }
            Vector3 side = Vector3.Cross(along, viewDir).normalized * (width * 0.5f);
            Vector3 lift = -viewDir.normalized * (width * 0.15f); // 顔に少しめり込まないよう、手前に浮かせる
            vertices[0] = from - side + lift;
            vertices[1] = from + side + lift;
            vertices[2] = to - side + lift;
            vertices[3] = to + side + lift;
            mesh.vertices = vertices;
            // 光の向き（法線）は、表も裏もカメラの方へ向ける（裏向きの面が真っ黒に映らないように）
            Vector3 n = -viewDir.normalized;
            mesh.normals = new[] { n, n, n, n };
            mesh.RecalculateBounds();
            go.SetActive(true);
        }

        public void Hide() => go.SetActive(false);

        public void Destroy()
        {
            Object.Destroy(go);
            Object.Destroy(mesh);
        }
    }
}
