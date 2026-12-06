using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// 画面のふちを黒く落とす（真ん中は透明、外へ行くほど暗い）。部屋の闇を深く見せるため。
    /// 絵は実行中に作るので、画像ファイルは要らない。押した操作は下の顔にそのまま届く。
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class ScreenVignette : MonoBehaviour
    {
        [Tooltip("全体を映すときのふちの暗さ（0 = なし、1 = 真っ黒）")]
        [Range(0f, 1f)] public float strength = 0.95f;
        [Tooltip("顔に寄ったときのふちの暗さ（化粧が見えるように薄くする）")]
        [Range(0f, 1f)] public float closeUpStrength = 0.55f;
        [Tooltip("暗くなり始める位置（真ん中からふちまでを 1 として）")]
        [Range(0f, 1f)] public float start = 0.30f;

        RawImage image;

        void Awake()
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // 真ん中からの距離（角で約 1.4、上下左右のふちで 1）
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float t = Mathf.Clamp01((d - start) / (1.35f - start));
                byte a = (byte)(Mathf.SmoothStep(0f, 1f, t) * 255f); // 濃さは色の a で決める（SetCloseUp）
                pixels[y * size + x] = new Color32(0, 0, 0, a);
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            image = GetComponent<RawImage>();
            image.texture = tex;
            image.raycastTarget = false;
            SetCloseUp(0f);
        }

        /// <summary>どれだけ顔に寄っているか（0 = 全体、1 = 寄っている）に合わせて、ふちの暗さを変える</summary>
        public void SetCloseUp(float amount)
        {
            if (image == null) return;
            image.color = new Color(1f, 1f, 1f, Mathf.Lerp(strength, closeUpStrength, Mathf.Clamp01(amount)));
        }
    }
}
