using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 化粧をする顔のモデル。
    /// - 塗る面（Renderer）と、マウスを当てる判定用の形（MeshCollider）を用意する
    /// - 素顔とお手本（パスポート）のテクスチャを用意する
    ///
    /// メッシュが空なら仮の頭（UV 付きの球）を作り、テクスチャが空なら仮の顔を描く。
    /// MakeHuman などのモデルに差し替えるときは、この部品をそのモデルに付けて、
    /// faceRenderer・faceTexture・passportFaceTexture・textureSize を設定する。
    /// </summary>
    public class FaceModel : MonoBehaviour
    {
        [Tooltip("化粧を塗る面（顔の Renderer）。空ならこの GameObject の子から探す")]
        public Renderer faceRenderer;

        [Tooltip("Renderer に材質が複数あるとき、顔の材質の番号")]
        public int materialIndex = 0;

        [Tooltip("素顔のテクスチャ（モデルの UV に合わせた画像）。空なら仮の顔を描く")]
        public Texture2D faceTexture;

        [Tooltip("お手本（パスポート用）の顔のテクスチャ。同じ UV で、化粧を終えた顔。空なら仮の顔を描く")]
        public Texture2D passportFaceTexture;

        [Tooltip("化粧が乗らない所の印（白い所 = 目の上など塗れない所。同じ UV の画像）。空なら仮の頭では目を自動で塗れなくする")]
        public Texture2D noPaintMask;

        [Tooltip("塗るテクスチャの大きさ（縦横のピクセル数）")]
        public int textureSize = 1024;

        public MeshCollider Collider { get; private set; }
        public Material PaintMaterial { get; private set; }
        public Quaternion FrontRotation { get; private set; } // 正面を向いているときの回転

        // マウスが当たった三角形を調べるための、メッシュのデータの控え
        public Vector3[] Vertices { get; private set; }
        public Vector2[] UVs { get; private set; }
        public int[] Triangles { get; private set; }

        /// <summary>使う前に1回呼ぶ</summary>
        public void Setup()
        {
            FrontRotation = transform.localRotation;
            if (faceRenderer == null) faceRenderer = GetComponentInChildren<Renderer>();

            Mesh mesh;
            if (faceRenderer is SkinnedMeshRenderer skinned)
            {
                // 骨で動くモデルは、今のポーズの形を写し取って当たり判定に使う
                mesh = new Mesh { name = "FaceCollider" };
                skinned.BakeMesh(mesh);
            }
            else
            {
                var filter = faceRenderer.GetComponent<MeshFilter>();
                if (filter.sharedMesh == null) filter.sharedMesh = PlaceholderHead.CreateMesh();
                mesh = filter.sharedMesh;
            }

            Collider = faceRenderer.GetComponent<MeshCollider>();
            if (Collider == null) Collider = faceRenderer.gameObject.AddComponent<MeshCollider>();
            Collider.sharedMesh = mesh;

            Vertices = mesh.vertices;
            UVs = mesh.uv;
            Triangles = mesh.triangles;

            // 材質は、このモデル専用の複製を使う（元の材質のファイルを書き換えないように）
            PaintMaterial = faceRenderer.materials[materialIndex];
        }

        /// <summary>素顔（化粧の前）のテクスチャを Color[] で返す</summary>
        public Color[] GetBasePixels()
        {
            return faceTexture != null
                ? TextureUtil.ReadPixels(faceTexture, textureSize, textureSize)
                : PlaceholderImages.DrawHeadTexture(textureSize, PlaceholderImages.Customer);
        }

        /// <summary>化粧が乗らない所の印（1 = 塗れない）。無ければ null（全部塗れる）</summary>
        public float[] GetNoPaintMask()
        {
            if (noPaintMask != null)
            {
                Color[] px = TextureUtil.ReadPixels(noPaintMask, textureSize, textureSize);
                var mask = new float[px.Length];
                for (int i = 0; i < px.Length; i++) mask[i] = Mathf.Max(px[i].r, Mathf.Max(px[i].g, px[i].b)) * px[i].a;
                return mask;
            }
            // 仮の頭（素顔のテクスチャも仮のもの）なら、仮の顔の目の位置を塗れなくする
            return faceTexture == null ? PlaceholderImages.DrawHeadNoPaintMask(textureSize) : null;
        }

        /// <summary>お手本の顔のテクスチャを Color[] で返す</summary>
        public Color[] GetPassportPixels()
        {
            return passportFaceTexture != null
                ? TextureUtil.ReadPixels(passportFaceTexture, textureSize, textureSize)
                : PlaceholderImages.DrawHeadTexture(textureSize, PlaceholderImages.Passport);
        }
    }
}
