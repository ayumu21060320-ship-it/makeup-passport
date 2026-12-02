namespace Makeup
{
    /// <summary>取り消し・やり直しができる操作1回分</summary>
    public interface IUndoCommand
    {
        void Undo();
        void Redo();
    }
}
