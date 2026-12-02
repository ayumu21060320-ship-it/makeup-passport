using UnityEngine;

namespace Makeup
{
    /// <summary>画面の1点が、塗る画像（テクスチャ）のどこに当たったか</summary>
    public struct SurfaceHit
    {
        /// <summary>テクスチャ上の位置（ピクセル。左下が 0,0）</summary>
        public Vector2 texel;

        /// <summary>
        /// その場所で、画面の1ピクセルがテクスチャの何ピクセルぶんに当たるか。
        /// 顔の端（斜めに見える所）ほど大きくなる。ブラシの間隔やカーソルの大きさの計算に使う。
        /// </summary>
        public float texelsPerViewPixel;
    }

    /// <summary>
    /// 「画面の位置 → テクスチャの位置」の変換。
    /// 3D の顔なら、マウスの位置から顔に向けて線を飛ばして当たった所を返す（ModelPaintView）。
    /// 道具はこの変換を通して塗るので、2D でも 3D でも同じ道具が使える。
    /// </summary>
    public interface ISurfaceMapper
    {
        /// <summary>viewPos（画面側の座標）が塗れる面に当たれば true</summary>
        bool TryMap(Vector2 viewPos, out SurfaceHit hit);
    }
}
