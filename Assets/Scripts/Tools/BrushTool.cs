using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// ブラシ：選択中のレイヤーに色を重ね塗りする。
    ///
    /// 線の補間は「画面の上」で行い、補間した点ごとに ISurfaceMapper で顔に当て直してスタンプする。
    /// テクスチャの上で補間すると、展開図の継ぎ目をまたいだときに線が飛んでしまうため。
    /// </summary>
    public class BrushTool : IPaintTool
    {
        protected readonly MakeupDocument document;
        protected readonly BrushSettings brush;
        readonly ISurfaceMapper mapper;
        readonly BrushStamper stamper = new BrushStamper();
        bool active;                       // 塗れる状態でストロークが始まったか
        float texelsPerViewPixel = 1f;     // 最後に当たった所の倍率（間隔の計算に使う）

        public BrushTool(MakeupDocument document, BrushSettings brush, ISurfaceMapper mapper)
        {
            this.document = document;
            this.brush = brush;
            this.mapper = mapper;
        }

        /// <summary>true なら消しゴムとして動く</summary>
        protected virtual bool IsEraser => false;

        public void Begin(Vector2 viewPos)
        {
            active = document.BeginStroke();
            if (!active) return;
            stamper.Begin(viewPos, Stamp);
        }

        public void Drag(Vector2 viewPos)
        {
            if (!active) return;
            stamper.MoveTo(viewPos, Spacing(), Stamp);
        }

        public void End(Vector2 viewPos)
        {
            if (!active) return;
            stamper.MoveTo(viewPos, Spacing(), Stamp);
            document.EndStroke();
            active = false;
        }

        /// <summary>スタンプの間隔（画面側のピクセル）= テクスチャ上の半径の 1/4 を画面の長さに直したもの</summary>
        float Spacing() => brush.Radius * BrushStamper.SpacingRatio / Mathf.Max(0.0001f, texelsPerViewPixel);

        void Stamp(Vector2 viewPos)
        {
            var layer = document.StrokeLayer;
            if (layer == null) return;
            if (!mapper.TryMap(viewPos, out SurfaceHit hit)) return; // 顔から外れた所は塗らない
            texelsPerViewPixel = hit.texelsPerViewPixel;
            var rect = BrushStamper.StampDab(layer.Pixels, layer.Width, layer.Height, hit.texel, brush, IsEraser, document.NoPaintMask, layer.AllowedMask, layer.ColorSource);
            document.NotifyStrokeChanged(rect);
        }
    }

    /// <summary>消しゴム：ブラシと同じ形で、色の代わりに透明にしていく（素顔は消えない）</summary>
    public class EraserTool : BrushTool
    {
        public EraserTool(MakeupDocument document, BrushSettings brush, ISurfaceMapper mapper) : base(document, brush, mapper) { }
        protected override bool IsEraser => true;
    }
}
