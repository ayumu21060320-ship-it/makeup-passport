using UnityEngine;

namespace Makeup
{
    /// <summary>ブラシ：選択中のレイヤーに色を重ね塗りする</summary>
    public class BrushTool : IPaintTool
    {
        protected readonly MakeupDocument document;
        protected readonly BrushSettings brush;
        readonly BrushStamper stamper = new BrushStamper();
        bool active; // 塗れる状態でストロークが始まったか

        public BrushTool(MakeupDocument document, BrushSettings brush)
        {
            this.document = document;
            this.brush = brush;
        }

        /// <summary>true なら消しゴムとして動く</summary>
        protected virtual bool IsEraser => false;

        public void Begin(Vector2 position)
        {
            active = document.BeginStroke();
            if (!active) return;
            stamper.Begin(position, Stamp);
        }

        public void Drag(Vector2 position)
        {
            if (!active) return;
            stamper.MoveTo(position, brush.Radius * BrushStamper.SpacingRatio, Stamp);
        }

        public void End(Vector2 position)
        {
            if (!active) return;
            stamper.MoveTo(position, brush.Radius * BrushStamper.SpacingRatio, Stamp);
            document.EndStroke();
            active = false;
        }

        void Stamp(Vector2 p)
        {
            var layer = document.StrokeLayer;
            if (layer == null) return;
            var rect = BrushStamper.StampDab(layer.Pixels, layer.Width, layer.Height, p, brush, IsEraser);
            document.NotifyStrokeChanged(rect);
        }
    }

    /// <summary>消しゴム：ブラシと同じ形で、色の代わりに透明にしていく</summary>
    public class EraserTool : BrushTool
    {
        public EraserTool(MakeupDocument document, BrushSettings brush) : base(document, brush) { }
        protected override bool IsEraser => true;
    }
}
