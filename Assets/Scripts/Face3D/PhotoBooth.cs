using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 審査用の写真を撮る場所。正面のカメラで顔を撮って、2D の画像（Color[]）にする。
    /// お手本（パスポート写真）も、同じ顔のモデルにお手本のテクスチャを貼って、同じカメラで撮る。
    /// 光・向き・構図が同じなので、比べたときの違いは「顔の色（化粧）」だけになる。
    /// </summary>
    public class PhotoBooth : MonoBehaviour
    {
        [Tooltip("写真を撮るカメラ（ふだんは止めておき、撮るときだけ動かす）")]
        public Camera photoCamera;

        [Tooltip("写真の大きさ（縦横のピクセル数）")]
        public int photoSize = 512;

        [Tooltip("場面の明かり。撮るあいだだけ、まんべんなく明るい光にする（無くても動く）")]
        public LightingRig lighting;

        /// <summary>モデルに faceTexture を貼って正面から撮り、Color[]（photoSize x photoSize）で返す</summary>
        public Color[] Capture(FaceModel model, Texture faceTexture)
        {
            var mat = model.PaintMaterial;
            var t = model.transform;
            Texture previousTexture = mat.mainTexture;
            Quaternion previousRotation = t.localRotation;

            // 撮るあいだだけ、テクスチャを差し替えて正面を向かせる。
            // 明かりは写真用の明るい光にし、椅子と部屋は隠す（パスポートの写真は無地の背景で、まんべんなく明るく撮るため）
            mat.mainTexture = faceTexture;
            t.localRotation = model.FrontRotation;
            var previousMode = lighting != null ? lighting.Current : LightingRig.Mode.Daylight;
            if (lighting != null) lighting.SetMode(LightingRig.Mode.Daylight);
            model.SetEnvironmentVisible(false);

            var rt = RenderTexture.GetTemporary(photoSize, photoSize, 24, RenderTextureFormat.ARGB32);
            var previousTarget = photoCamera.targetTexture;
            var previousActive = RenderTexture.active;
            photoCamera.targetTexture = rt;
            photoCamera.Render();

            RenderTexture.active = rt;
            var tmp = new Texture2D(photoSize, photoSize, TextureFormat.RGBA32, false);
            tmp.ReadPixels(new Rect(0, 0, photoSize, photoSize), 0, 0);
            tmp.Apply(false);
            Color[] pixels = tmp.GetPixels();
            Destroy(tmp);

            // 元に戻す
            RenderTexture.active = previousActive;
            photoCamera.targetTexture = previousTarget;
            RenderTexture.ReleaseTemporary(rt);
            mat.mainTexture = previousTexture;
            t.localRotation = previousRotation;
            if (lighting != null) lighting.SetMode(previousMode);
            model.SetEnvironmentVisible(true);
            return pixels;
        }
    }
}
