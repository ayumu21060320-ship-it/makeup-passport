using System.Collections.Generic;
using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// テープで顔の形を変える（メッシュの頂点を動かす）。
    /// テープ1枚ごとに「貼った所（anchor）」「引っぱる向きと強さ（pull）」「効く範囲（radius）」を持ち、
    /// 貼った所に近い頂点ほど強く、範囲のふちでは 0 になるように引っぱる。テープが何枚あっても、
    /// 元の形から全部のテープの分を足し直す（はがしたときに元に戻せるように）。
    /// 位置はすべて、顔のメッシュから見た座標（Renderer の Transform のローカル座標）。
    /// </summary>
    public class FaceDeformer
    {
        public class Tape
        {
            public Vector3 anchor;  // 貼った所
            public Vector3 pull;    // 引っぱる向きと強さ（貼った所がこれだけ動く）
            public float radius;    // 効く範囲
        }

        readonly Mesh mesh;
        readonly Vector3[] baseVertices;
        readonly Vector3[] baseNormals;
        readonly Vector3[] vertices;
        readonly List<Tape> tapes = new List<Tape>();

        public FaceDeformer(Mesh mesh)
        {
            this.mesh = mesh;
            baseVertices = mesh.vertices;
            baseNormals = mesh.normals;
            vertices = (Vector3[])baseVertices.Clone();
        }

        public Mesh Mesh => mesh;

        /// <summary>今の（テープで動いたあとの）頂点</summary>
        public Vector3[] Vertices => vertices;

        public IReadOnlyList<Tape> Tapes => tapes;

        public void Add(Tape tape)
        {
            if (!tapes.Contains(tape)) tapes.Add(tape);
            Rebuild();
        }

        public void Remove(Tape tape)
        {
            tapes.Remove(tape);
            Rebuild();
        }

        /// <summary>元の形から、全部のテープの分を足し直してメッシュに入れる</summary>
        public void Rebuild()
        {
            System.Array.Copy(baseVertices, vertices, baseVertices.Length);
            foreach (var t in tapes)
            {
                if (t.radius <= 0f || t.pull.sqrMagnitude < 1e-12f) continue;
                float r2 = t.radius * t.radius;
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 d = baseVertices[i] - t.anchor;
                    float dist2 = d.sqrMagnitude;
                    if (dist2 >= r2) continue;
                    vertices[i] += t.pull * Falloff(Mathf.Sqrt(dist2) / t.radius);
                }
            }
            mesh.vertices = vertices;
            // 形が変わったら光の当たり方（法線）も計算し直す。テープが無いときは元の法線に戻す
            if (tapes.Count == 0 && baseNormals != null && baseNormals.Length == vertices.Length) mesh.normals = baseNormals;
            else mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        /// <summary>貼った所（x = 0）で 1、範囲のふち（x = 1）で 0。なめらかに減る</summary>
        public static float Falloff(float x)
        {
            if (x >= 1f) return 0f;
            float a = 1f - x * x;
            return a * a;
        }
    }
}
