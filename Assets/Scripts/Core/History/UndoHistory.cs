using System;
using System.Collections.Generic;

namespace Makeup
{
    /// <summary>
    /// 元に戻す・やり直しの履歴。古いものから捨てて、最大 Capacity 回まで戻せる。
    /// </summary>
    public class UndoHistory
    {
        public readonly int Capacity;

        // 先頭が一番古い。末尾が一番新しい。
        readonly LinkedList<IUndoCommand> undoList = new LinkedList<IUndoCommand>();
        readonly Stack<IUndoCommand> redoStack = new Stack<IUndoCommand>();

        /// <summary>戻せる・やり直せる状態が変わったとき（ボタンの有効・無効の切り替え用）</summary>
        public event Action Changed;

        public UndoHistory(int capacity = 20)
        {
            Capacity = capacity;
        }

        public bool CanUndo => undoList.Count > 0;
        public bool CanRedo => redoStack.Count > 0;

        /// <summary>
        /// 済んだ操作を記録する（操作そのものはもう行われている前提）。
        /// 新しい操作をすると、やり直しの履歴は消える。
        /// </summary>
        public void Push(IUndoCommand command)
        {
            undoList.AddLast(command);
            if (undoList.Count > Capacity) undoList.RemoveFirst();
            redoStack.Clear();
            Changed?.Invoke();
        }

        public void Undo()
        {
            if (!CanUndo) return;
            var cmd = undoList.Last.Value;
            undoList.RemoveLast();
            cmd.Undo();
            redoStack.Push(cmd);
            Changed?.Invoke();
        }

        public void Redo()
        {
            if (!CanRedo) return;
            var cmd = redoStack.Pop();
            cmd.Redo();
            undoList.AddLast(cmd);
            Changed?.Invoke();
        }
    }
}
