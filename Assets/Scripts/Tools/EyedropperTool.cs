using System;
using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// スポイト：キャンバスの「合成した見た目」から色を拾ってブラシの色にする。
    /// パスポート写真から拾うときは PassportView → ToolController.PickColor を通る。
    /// </summary>
    public class EyedropperTool : IPaintTool
    {
        readonly MakeupDocument document;
        readonly Action<Color> onPick;  // 拾った色を渡す先
        readonly Action onFinished;     // 離したとき（ブラシに戻すなど）

        public EyedropperTool(MakeupDocument document, Action<Color> onPick, Action onFinished)
        {
            this.document = document;
            this.onPick = onPick;
            this.onFinished = onFinished;
        }

        public void Begin(Vector2 position) => Pick(position);
        public void Drag(Vector2 position) => Pick(position);   // 押したまま動かすと色が変わり続ける
        public void End(Vector2 position) => onFinished?.Invoke();

        void Pick(Vector2 p)
        {
            onPick(document.Stack.SampleComposite(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y)));
        }
    }
}
