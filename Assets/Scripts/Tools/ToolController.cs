using System;
using System.Collections.Generic;
using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 今どの道具を使っているかを持ち、キャンバスからの入力をその道具に振り分ける。
    /// 新しい道具を足すときは、IPaintTool を作って コンストラクタの Register に1行足す。
    /// </summary>
    public class ToolController
    {
        readonly Dictionary<ToolType, IPaintTool> tools = new Dictionary<ToolType, IPaintTool>();
        readonly BrushSettings brush;

        ToolType current = ToolType.Brush;
        ToolType lastPaintTool = ToolType.Brush; // スポイトの前に使っていた道具
        IPaintTool strokeTool;                   // 押している間の道具（途中で切り替わっても混ざらないように）

        /// <summary>
        /// スポイトで拾った色の渡し先。最初はブラシの色をそのまま変える。
        /// 化粧品を使うときは MakeupKit.PickNearest（一番近い色番を選ぶ）に差し替える。
        /// </summary>
        public Action<Color> ColorPickHandler;

        /// <summary>スポイトで色を拾ったら、前の道具（ブラシ等）に自動で戻すか</summary>
        public bool ReturnAfterEyedropper = true;

        public event Action<ToolType> ToolChanged;

        /// <param name="mapper">画面の位置 → 塗るテクスチャの位置 の変換（3D の顔なら ModelPaintView）</param>
        public ToolController(MakeupDocument document, BrushSettings brush, ISurfaceMapper mapper)
        {
            this.brush = brush;
            ColorPickHandler = c => brush.Color = c;
            Register(ToolType.Brush, new BrushTool(document, brush, mapper));
            Register(ToolType.Eraser, new EraserTool(document, brush, mapper));
            Register(ToolType.Eyedropper, new EyedropperTool(document, mapper, SetColor, OnEyedropperFinished));
            // フェーズ2: Register(ToolType.Blur, new BlurTool(...)); など
        }

        public void Register(ToolType type, IPaintTool tool) => tools[type] = tool;

        public ToolType Current => current;
        public bool IsAvailable(ToolType type) => tools.ContainsKey(type);

        public void Select(ToolType type)
        {
            if (!IsAvailable(type)) return;
            if (type != ToolType.Eyedropper) lastPaintTool = type;
            current = type;
            ToolChanged?.Invoke(type);
        }

        // ---------------- キャンバスからの入力 ----------------

        public void PointerDown(Vector2 canvasPos)
        {
            strokeTool = tools[current];
            strokeTool.Begin(canvasPos);
        }

        public void PointerDrag(Vector2 canvasPos)
        {
            strokeTool?.Drag(canvasPos);
        }

        public void PointerUp(Vector2 canvasPos)
        {
            var tool = strokeTool;
            strokeTool = null;
            tool?.End(canvasPos);
        }

        // ---------------- スポイト ----------------

        /// <summary>パスポート写真から色を拾ったとき（スポイトを選んでいるときだけ受け付ける）</summary>
        public void PickColorFromPassport(Color color)
        {
            if (current != ToolType.Eyedropper) return;
            SetColor(color);
        }

        /// <summary>パスポート写真の上で指を離したとき</summary>
        public void PassportPickFinished()
        {
            if (current == ToolType.Eyedropper) OnEyedropperFinished();
        }

        void SetColor(Color c) => ColorPickHandler?.Invoke(c);

        void OnEyedropperFinished()
        {
            if (ReturnAfterEyedropper) Select(lastPaintTool);
        }
    }
}
