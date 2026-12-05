using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 顔キャンバスの上で使う道具の共通の形。
    /// 座標はキャンバスのピクセル座標（左下が 0,0。キャンバスの外の値も来ることがある）。
    /// フェーズ2の ぼかし・ゆがみ・スタンプ も、この形で作って ToolController に登録する。
    /// </summary>
    public interface IPaintTool
    {
        /// <summary>押した瞬間</summary>
        void Begin(Vector2 position);
        /// <summary>押したまま動かした</summary>
        void Drag(Vector2 position);
        /// <summary>離した</summary>
        void End(Vector2 position);
    }

    /// <summary>道具の種類。ツールバーのボタンと1対1。</summary>
    public enum ToolType
    {
        Brush,      // ブラシ
        Eraser,     // 消しゴム
        Eyedropper, // スポイト
        Blur,       // ぼかし（フェーズ2）
        Liquify,    // ゆがみ（フェーズ2）
        Stamp,      // スタンプ（フェーズ2）
        LiftTape,   // リフトアップテープ（フェイスラインを引き上げる）
        EyeTape,    // アイテープ（目じりを引っぱる）
    }
}
