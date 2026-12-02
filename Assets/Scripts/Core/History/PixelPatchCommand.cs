using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// レイヤーの一部の範囲を塗り替えた操作（ブラシ1本・消しゴム1本・全消去）。
    /// 画面全体ではなく、書き換わった四角い範囲の「前の色」と「後の色」だけを持つ（メモリ節約）。
    /// さらに色は 8 ビット（Color32、1ピクセル 4 バイト）で持つ。Color（16 バイト）の 1/4 で、見た目は変わらない。
    /// </summary>
    public class PixelPatchCommand : IUndoCommand
    {
        readonly LayerStack stack;
        readonly PaintLayer layer;
        readonly PixelRect rect;
        readonly Color32[] before;
        readonly Color32[] after;

        /// <param name="beforeFull">塗る前のレイヤー全体のコピー</param>
        public PixelPatchCommand(LayerStack stack, PaintLayer layer, PixelRect rect, Color[] beforeFull)
        {
            this.stack = stack;
            this.layer = layer;
            this.rect = rect;
            before = Extract(beforeFull, layer.Width, rect);
            after = Extract(layer.Pixels, layer.Width, rect);
        }

        public void Undo() => Restore(before);
        public void Redo() => Restore(after);

        void Restore(Color32[] patch)
        {
            int i = 0;
            for (int y = rect.yMin; y < rect.yMax; y++)
                for (int x = rect.xMin; x < rect.xMax; x++)
                    layer.Pixels[y * layer.Width + x] = patch[i++];

            layer.MarkDirty(rect);
            stack.MarkDirty(rect);
            // 戻した先のレイヤーを選んでおく（どこが戻ったか分かりやすいように）
            int index = stack.IndexOf(layer);
            if (index >= 0) stack.ActiveIndex = index;
        }

        static Color32[] Extract(Color[] src, int width, PixelRect rect)
        {
            var patch = new Color32[rect.Width * rect.Height];
            int i = 0;
            for (int y = rect.yMin; y < rect.yMax; y++)
                for (int x = rect.xMin; x < rect.xMax; x++)
                    patch[i++] = src[y * width + x];
            return patch;
        }
    }
}
