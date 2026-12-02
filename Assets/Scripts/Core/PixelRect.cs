namespace Makeup
{
    /// <summary>
    /// ピクセル単位の四角い範囲（xMin, yMin を含み、xMax, yMax は含まない）。
    /// 「どこが書き換わったか」を覚えておき、その範囲だけ合成・テクスチャ反映するために使う。
    /// 座標は Texture2D と同じく左下が (0,0)。
    /// </summary>
    public struct PixelRect
    {
        public int xMin, yMin, xMax, yMax;

        public PixelRect(int xMin, int yMin, int xMax, int yMax)
        {
            this.xMin = xMin; this.yMin = yMin; this.xMax = xMax; this.yMax = yMax;
        }

        /// <summary>空の範囲（何も変わっていない）</summary>
        public static PixelRect Empty => new PixelRect(int.MaxValue, int.MaxValue, int.MinValue, int.MinValue);

        /// <summary>画像全体</summary>
        public static PixelRect Full(int width, int height) => new PixelRect(0, 0, width, height);

        public bool IsEmpty => xMin >= xMax || yMin >= yMax;
        public int Width => IsEmpty ? 0 : xMax - xMin;
        public int Height => IsEmpty ? 0 : yMax - yMin;

        /// <summary>2つの範囲を両方含む最小の範囲</summary>
        public PixelRect Union(PixelRect other)
        {
            if (other.IsEmpty) return this;
            if (IsEmpty) return other;
            return new PixelRect(
                System.Math.Min(xMin, other.xMin), System.Math.Min(yMin, other.yMin),
                System.Math.Max(xMax, other.xMax), System.Math.Max(yMax, other.yMax));
        }

        /// <summary>画像の外にはみ出した部分を切り取る</summary>
        public PixelRect ClampTo(int width, int height)
        {
            if (IsEmpty) return Empty;
            var r = new PixelRect(
                System.Math.Max(0, xMin), System.Math.Max(0, yMin),
                System.Math.Min(width, xMax), System.Math.Min(height, yMax));
            return r.IsEmpty ? Empty : r;
        }
    }
}
