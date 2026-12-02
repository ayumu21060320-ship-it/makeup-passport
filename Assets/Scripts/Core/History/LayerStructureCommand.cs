namespace Makeup
{
    /// <summary>レイヤーを追加した操作</summary>
    public class AddLayerCommand : IUndoCommand
    {
        readonly LayerStack stack;
        readonly PaintLayer layer;
        readonly int index;
        readonly int previousActive;

        public AddLayerCommand(LayerStack stack, PaintLayer layer, int index, int previousActive)
        {
            this.stack = stack; this.layer = layer; this.index = index; this.previousActive = previousActive;
        }

        public void Undo()
        {
            stack.RemoveAt(index);
            stack.ActiveIndex = previousActive;
        }

        public void Redo() => stack.Insert(index, layer);
    }

    /// <summary>レイヤーを削除した操作</summary>
    public class RemoveLayerCommand : IUndoCommand
    {
        readonly LayerStack stack;
        readonly PaintLayer layer;
        readonly int index;

        public RemoveLayerCommand(LayerStack stack, PaintLayer layer, int index)
        {
            this.stack = stack; this.layer = layer; this.index = index;
        }

        public void Undo() => stack.Insert(index, layer);
        public void Redo() => stack.RemoveAt(index);
    }

    /// <summary>レイヤーの順番を変えた操作</summary>
    public class MoveLayerCommand : IUndoCommand
    {
        readonly LayerStack stack;
        readonly int from;
        readonly int to;

        public MoveLayerCommand(LayerStack stack, int from, int to)
        {
            this.stack = stack; this.from = from; this.to = to;
        }

        public void Undo() => stack.Move(to, from);
        public void Redo() => stack.Move(from, to);
    }
}
