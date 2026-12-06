using Unity.Collections;
using UnityEngine;

namespace Makeup
{
    /// <summary>Color[] と Texture2D のやり取りをまとめた便利関数</summary>
    public static class TextureUtil
    {
        /// <summary>透明で初期化した RGBA32 のテクスチャを作る</summary>
        public static Texture2D CreateTexture(int width, int height, string name)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var data = tex.GetPixelData<Color32>(0);
            for (int i = 0; i < data.Length; i++) data[i] = new Color32(0, 0, 0, 0);
            tex.Apply(false);
            return tex;
        }

        /// <summary>Color[] の内容を全部書き込んだテクスチャを作る</summary>
        public static Texture2D CreateTexture(int width, int height, Color[] pixels, string name)
        {
            var tex = CreateTexture(width, height, name);
            WriteRegion(tex, pixels, PixelRect.Full(width, height));
            tex.Apply(false);
            return tex;
        }

        /// <summary>
        /// Color[] の rect の範囲だけをテクスチャの CPU 側のデータに書き込む（Apply は呼ぶ側で行う）。
        /// GetPixelData はテクスチャのデータを直接指すので、配列のコピーやゴミが出ない。
        /// テクスチャと Color[] は同じ大きさであること。
        /// </summary>
        public static void WriteRegion(Texture2D tex, Color[] src, PixelRect rect)
        {
            int w = tex.width;
            rect = rect.ClampTo(w, tex.height);
            if (rect.IsEmpty) return;

            NativeArray<Color32> data = tex.GetPixelData<Color32>(0);
            for (int y = rect.yMin; y < rect.yMax; y++)
            {
                int row = y * w;
                for (int x = rect.xMin; x < rect.xMax; x++)
                {
                    data[row + x] = src[row + x]; // Color → Color32 は自動で 0〜255 に変換される
                }
            }
        }

        /// <summary>
        /// src（幅 srcWidth）の rect の範囲を、テクスチャの (offsetX, offsetY) だけずらした所に書き込む（Apply は呼ぶ側で）。
        /// 塗る画像がテクスチャの一部（頭の部分）だけのときに使う
        /// </summary>
        public static void WriteRegion(Texture2D tex, Color[] src, int srcWidth, PixelRect rect, int offsetX, int offsetY)
        {
            int w = tex.width;
            NativeArray<Color32> data = tex.GetPixelData<Color32>(0);
            for (int y = rect.yMin; y < rect.yMax; y++)
            {
                int ty = y + offsetY;
                if (ty < 0 || ty >= tex.height) continue;
                for (int x = rect.xMin; x < rect.xMax; x++)
                {
                    int tx = x + offsetX;
                    if (tx < 0 || tx >= w) continue;
                    data[ty * w + tx] = src[y * srcWidth + x];
                }
            }
        }

        /// <summary>
        /// どんなテクスチャでも（インポート設定の Read/Write が切ってあっても）、
        /// 指定の大きさに拡大縮小して Color[] として読み出す。
        /// 仕組み: GPU 上で一時的な描画先に縮小コピーし、それを CPU に読み戻す。
        /// </summary>
        public static Color[] ReadPixels(Texture source, int width, int height)
        {
            var rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            var previous = RenderTexture.active;
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;

            var tmp = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tmp.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tmp.Apply(false);
            Color[] pixels = tmp.GetPixels();

            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(tmp);
            return pixels;
        }

        /// <summary>
        /// 画像をぼかす（たて・よこに radius ピクセルずつの平均。化粧下地で使う）。a はそのまま
        /// </summary>
        public static Color[] BoxBlur(Color[] src, int w, int h, int radius)
        {
            var tmp = new Color[src.Length];
            var dst = new Color[src.Length];
            // よこ方向
            for (int y = 0; y < h; y++)
            {
                float r = 0, g = 0, b = 0; int n = 0;
                int row = y * w;
                for (int x = -radius; x < w; x++)
                {
                    int add = x + radius, rem = x - radius - 1;
                    if (add < w) { Color c = src[row + add]; r += c.r; g += c.g; b += c.b; n++; }
                    if (rem >= 0) { Color c = src[row + rem]; r -= c.r; g -= c.g; b -= c.b; n--; }
                    if (x >= 0) tmp[row + x] = new Color(r / n, g / n, b / n, src[row + x].a);
                }
            }
            // たて方向
            for (int x = 0; x < w; x++)
            {
                float r = 0, g = 0, b = 0; int n = 0;
                for (int y = -radius; y < h; y++)
                {
                    int add = y + radius, rem = y - radius - 1;
                    if (add < h) { Color c = tmp[add * w + x]; r += c.r; g += c.g; b += c.b; n++; }
                    if (rem >= 0) { Color c = tmp[rem * w + x]; r -= c.r; g -= c.g; b -= c.b; n--; }
                    if (y >= 0) dst[y * w + x] = new Color(r / n, g / n, b / n, tmp[y * w + x].a);
                }
            }
            return dst;
        }

        /// <summary>
        /// 画像を縮小する（ボックス平均：縮小先の1ピクセルに入る元のピクセルを平均する）。
        /// 一致度判定で 512x512 → 64x64 にするのに使う。
        /// </summary>
        public static Color[] Downscale(Color[] src, int srcW, int srcH, int dstW, int dstH)
        {
            var dst = new Color[dstW * dstH];
            for (int dy = 0; dy < dstH; dy++)
            {
                int y0 = dy * srcH / dstH;
                int y1 = System.Math.Max(y0 + 1, (dy + 1) * srcH / dstH);
                for (int dx = 0; dx < dstW; dx++)
                {
                    int x0 = dx * srcW / dstW;
                    int x1 = System.Math.Max(x0 + 1, (dx + 1) * srcW / dstW);

                    float r = 0, g = 0, b = 0, a = 0;
                    int count = 0;
                    for (int y = y0; y < y1; y++)
                    {
                        int row = y * srcW;
                        for (int x = x0; x < x1; x++)
                        {
                            Color c = src[row + x];
                            r += c.r; g += c.g; b += c.b; a += c.a;
                            count++;
                        }
                    }
                    dst[dy * dstW + dx] = new Color(r / count, g / count, b / count, a / count);
                }
            }
            return dst;
        }
    }
}
