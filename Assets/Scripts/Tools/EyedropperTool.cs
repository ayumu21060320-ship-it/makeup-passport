using System;
using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// スポイト：顔の「素顔＋化粧を合成した色」を拾ってブラシの色にする（光や影は含まない）。
    /// パスポート写真から拾うときは PassportView → ToolController.PickColorFromPassport を通る。
    /// </summary>
    public class EyedropperTool : IPaintTool
    {
        readonly MakeupDocument document;
        readonly ISurfaceMapper mapper;
        readonly Action<Color> onPick;  // 拾った色を渡す先
        readonly Action onFinished;     // 離したとき（ブラシに戻すなど）

        public EyedropperTool(MakeupDocument document, ISurfaceMapper mapper, Action<Color> onPick, Action onFinished)
        {
            this.document = document;
            this.mapper = mapper;
            this.onPick = onPick;
            this.onFinished = onFinished;
        }

        public void Begin(Vector2 viewPos) => Pick(viewPos);
        public void Drag(Vector2 viewPos) => Pick(viewPos);   // 押したまま動かすと色が変わり続ける
        public void End(Vector2 viewPos) => onFinished?.Invoke();

        void Pick(Vector2 viewPos)
        {
            if (!mapper.TryMap(viewPos, out SurfaceHit hit)) return;
            onPick(document.Stack.SampleComposite(Mathf.FloorToInt(hit.texel.x), Mathf.FloorToInt(hit.texel.y)));
        }
    }
}
