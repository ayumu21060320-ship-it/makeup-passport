using System;
using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 編集中の顔1つ分（レイヤーの重なり＋取り消し履歴）。
    /// 「取り消せる操作」はすべてここを通す。UI やツールは LayerStack を直接いじらず、ここを呼ぶ。
    /// </summary>
    public class MakeupDocument
    {
        public const int MaxLayers = 12;

        public readonly LayerStack Stack;
        public readonly UndoHistory History;

        int layerNameCounter = 0;

        // 塗っている最中のストロークの情報
        PaintLayer strokeLayer;
        Color[] strokeBefore;       // 塗り始める前のレイヤー全体のコピー（使い回す）
        PixelRect strokeRect;       // このストロークで書き換わった範囲

        /// <param name="layerNames">最初に作るレイヤーの名前（下から順）。null なら「レイヤー 1」を1枚</param>
        public MakeupDocument(int width, int height, Color[] basePixels, int undoCapacity = 20, string[] layerNames = null)
        {
            Stack = new LayerStack(width, height, basePixels);
            History = new UndoHistory(undoCapacity);
            strokeBefore = new Color[width * height];

            // 最初から塗れるレイヤーを用意しておく（取り消しには記録しない）
            if (layerNames == null || layerNames.Length == 0)
                Stack.Insert(0, new PaintLayer(NextLayerName(), width, height));
            else
                for (int i = 0; i < layerNames.Length; i++)
                    Stack.Insert(i, new PaintLayer(layerNames[i], width, height));
            Stack.ActiveIndex = 0;
        }

        /// <summary>
        /// 化粧が乗らない所の印（目の上など）。テクスチャと同じ並びで、1 = 塗れない、0 = 塗れる、間の値は少しだけ乗る。
        /// null なら全部塗れる。
        /// </summary>
        public float[] NoPaintMask
        {
            get => noPaintMask;
            set
            {
                if (value != null && value.Length != Width * Height)
                    throw new ArgumentException("NoPaintMask の大きさがテクスチャと合いません");
                noPaintMask = value;
            }
        }
        float[] noPaintMask;

        public int Width => Stack.Width;
        public int Height => Stack.Height;
        public bool IsStroking => strokeLayer != null;

        string NextLayerName() => "レイヤー " + (++layerNameCounter);

        // ---------------- ストローク（塗り始め〜離すまで） ----------------

        /// <summary>
        /// 選択中のレイヤーに塗り始める。塗れない（レイヤーが無い・非表示）なら false。
        /// </summary>
        public bool BeginStroke()
        {
            if (IsStroking) EndStroke();
            var layer = Stack.ActiveLayer;
            if (layer == null || !layer.Visible) return false;

            strokeLayer = layer;
            Array.Copy(layer.Pixels, strokeBefore, layer.Pixels.Length);
            strokeRect = PixelRect.Empty;
            return true;
        }

        /// <summary>塗っているレイヤー（ストローク中でなければ null）</summary>
        public PaintLayer StrokeLayer => strokeLayer;

        /// <summary>ストローク中に書き換えた範囲を知らせる</summary>
        public void NotifyStrokeChanged(PixelRect rect)
        {
            if (strokeLayer == null || rect.IsEmpty) return;
            strokeRect = strokeRect.Union(rect);
            strokeLayer.MarkDirty(rect);
            Stack.MarkDirty(rect);
        }

        /// <summary>塗り終わり。何か変わっていれば取り消し履歴に1回分として記録する。</summary>
        public void EndStroke()
        {
            if (strokeLayer == null) return;
            if (!strokeRect.IsEmpty)
                History.Push(new PixelPatchCommand(Stack, strokeLayer, strokeRect, strokeBefore));
            strokeLayer = null;
        }

        // ---------------- 取り消せる操作 ----------------

        public void Undo()
        {
            if (IsStroking) return;
            History.Undo();
        }

        public void Redo()
        {
            if (IsStroking) return;
            History.Redo();
        }

        /// <summary>選択中のレイヤーを全部消す</summary>
        public void ClearActiveLayer()
        {
            var layer = Stack.ActiveLayer;
            if (layer == null || IsStroking) return;

            Array.Copy(layer.Pixels, strokeBefore, layer.Pixels.Length);
            Array.Clear(layer.Pixels, 0, layer.Pixels.Length);
            var rect = PixelRect.Full(Width, Height);
            layer.MarkDirty(rect);
            Stack.MarkDirty(rect);
            History.Push(new PixelPatchCommand(Stack, layer, rect, strokeBefore));
        }

        public bool CanAddLayer => Stack.Layers.Count < MaxLayers;

        /// <summary>選択中のレイヤーのすぐ上に新しいレイヤーを足す</summary>
        public void AddLayer()
        {
            if (!CanAddLayer || IsStroking) return;
            int previous = Stack.ActiveIndex;
            int index = previous + 1;
            var layer = new PaintLayer(NextLayerName(), Width, Height);
            Stack.Insert(index, layer);
            History.Push(new AddLayerCommand(Stack, layer, index, previous));
        }

        /// <summary>選択中のレイヤーを消す（最後の1枚は消さない）</summary>
        public void DeleteActiveLayer()
        {
            if (Stack.Layers.Count <= 1 || IsStroking) return;
            int index = Stack.ActiveIndex;
            var layer = Stack.RemoveAt(index);
            History.Push(new RemoveLayerCommand(Stack, layer, index));
        }

        /// <summary>選択中のレイヤーを上（+1）か下（-1）に動かす</summary>
        public void MoveActiveLayer(int delta)
        {
            if (IsStroking) return;
            int from = Stack.ActiveIndex;
            int to = from + delta;
            if (from < 0 || to < 0 || to >= Stack.Layers.Count) return;
            Stack.Move(from, to);
            History.Push(new MoveLayerCommand(Stack, from, to));
        }
    }
}
