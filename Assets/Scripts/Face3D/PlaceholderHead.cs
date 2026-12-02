using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 本物の顔のモデル（MakeHuman など）が無いあいだに使う、仮の頭の形（UV 付きの球）。
    ///
    /// UV（テクスチャの貼り方）は地球儀と同じ形：
    /// - 横（u）＝ 経度。u = 0.5 が顔の正面、u = 0 と 1 が後頭部（ここが継ぎ目）
    /// - 縦（v）＝ 緯度。v = 0 があごの下、v = 1 が頭のてっぺん
    /// 顔の正面はカメラの方向（-Z）を向く。縦長・奥行き少なめの形は GameObject の Scale で付ける。
    /// </summary>
    public static class PlaceholderHead
    {
        /// <summary>Scale に入れる大きさ（横・縦・奥行き）。審査の写真の構図もこれに合わせてある</summary>
        public static readonly Vector3 DefaultScale = new Vector3(0.75f, 0.95f, 0.85f);

        /// <summary>u,v（0〜1）に対応する、半径 1 の球の上の点</summary>
        public static Vector3 PointOnSphere(float u, float v)
        {
            float lon = (u - 0.5f) * 2f * Mathf.PI;  // 経度：正面が 0
            float lat = (v - 0.5f) * Mathf.PI;       // 緯度：-90°〜+90°
            return new Vector3(
                Mathf.Sin(lon) * Mathf.Cos(lat),
                Mathf.Sin(lat),
                -Mathf.Cos(lon) * Mathf.Cos(lat));   // 正面（経度 0）が -Z
        }

        public static Mesh CreateMesh(int lonSegments = 96, int latSegments = 64)
        {
            int cols = lonSegments + 1, rows = latSegments + 1; // 継ぎ目の頂点は2つずつ持つ
            var vertices = new Vector3[cols * rows];
            var normals = new Vector3[cols * rows];
            var uvs = new Vector2[cols * rows];

            for (int y = 0; y < rows; y++)
            {
                float v = y / (float)latSegments;
                for (int x = 0; x < cols; x++)
                {
                    float u = x / (float)lonSegments;
                    int i = y * cols + x;
                    Vector3 p = PointOnSphere(u, v);
                    vertices[i] = p;
                    normals[i] = p;
                    uvs[i] = new Vector2(u, v);
                }
            }

            // 四角を2つの三角形に分ける。外から見て時計回り（Unity の表面の向き）になる順番にする
            var tris = new int[lonSegments * latSegments * 6];
            int t = 0;
            for (int y = 0; y < latSegments; y++)
            {
                for (int x = 0; x < lonSegments; x++)
                {
                    int a = y * cols + x;       // 左下
                    int b = a + 1;              // 右下
                    int c = a + cols;           // 左上
                    int d = c + 1;              // 右上
                    tris[t++] = a; tris[t++] = c; tris[t++] = b;
                    tris[t++] = b; tris[t++] = c; tris[t++] = d;
                }
            }

            var mesh = new Mesh { name = "PlaceholderHead" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
