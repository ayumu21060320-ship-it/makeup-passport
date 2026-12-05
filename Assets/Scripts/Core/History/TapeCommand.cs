using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// テープを1枚貼った操作（元に戻す = はがす）。
    /// 顔の形（FaceDeformer のテープ）と、素顔に描いたテープの見た目（BasePixels の一部）の両方を戻す。
    /// </summary>
    public class TapeCommand : IUndoCommand
    {
        readonly LayerStack stack;
        readonly FaceDeformer deformer;
        readonly FaceDeformer.Tape tape;
        readonly System.Action afterChange; // 当たり判定の作り直しなど
        readonly PixelRect rect;
        readonly Color32[] before;
        readonly Color32[] after;

        /// <param name="beforePatch">テープを描く前の素顔の、rect の範囲</param>
        public TapeCommand(LayerStack stack, FaceDeformer deformer, FaceDeformer.Tape tape, PixelRect rect, Color32[] beforePatch, System.Action afterChange)
        {
            this.stack = stack;
            this.deformer = deformer;
            this.tape = tape;
            this.rect = rect;
            this.afterChange = afterChange;
            before = beforePatch;
            after = Extract(stack.BasePixels, stack.Width, rect);
        }

        public void Undo()
        {
            deformer.Remove(tape);
            Restore(before);
        }

        public void Redo()
        {
            deformer.Add(tape);
            Restore(after);
        }

        void Restore(Color32[] patch)
        {
            if (!rect.IsEmpty)
            {
                int i = 0;
                for (int y = rect.yMin; y < rect.yMax; y++)
                    for (int x = rect.xMin; x < rect.xMax; x++)
                        stack.BasePixels[y * stack.Width + x] = patch[i++];
                stack.MarkDirty(rect);
            }
            afterChange?.Invoke();
        }

        public static Color32[] Extract(Color[] src, int width, PixelRect rect)
        {
            if (rect.IsEmpty) return new Color32[0];
            var patch = new Color32[rect.Width * rect.Height];
            int i = 0;
            for (int y = rect.yMin; y < rect.yMax; y++)
                for (int x = rect.xMin; x < rect.xMax; x++)
                    patch[i++] = src[y * width + x];
            return patch;
        }
    }
}
