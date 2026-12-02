using System.Collections.Generic;

namespace Makeup
{
    /// <summary>
    /// ゲームで使える化粧品と色の一覧（リアル準拠）。
    /// 並び順が塗る順番（レイヤーの下から上）。色を足すときは、ここに1行足す。
    /// フェーズ2の「道具の購入」では、ここに買った化粧品・色を足す形にする。
    /// </summary>
    public static class CosmeticCatalog
    {
        public static List<Cosmetic> CreateDefault()
        {
            return new List<Cosmetic>
            {
                // ファンデーション：明るさの番号（数字が大きいほど暗い）× 色み（オークル＝黄み、ピンクオークル＝赤み、ベージュ＝中間）
                new Cosmetic("ファンデーション", PaintArea.Skin, 40f, 0.2f, 0.15f)
                    .Add("オークル00", 0.97f, 0.86f, 0.76f)
                    .Add("オークル10", 0.94f, 0.81f, 0.69f)
                    .Add("オークル20", 0.90f, 0.76f, 0.62f)
                    .Add("オークル30", 0.85f, 0.69f, 0.55f)
                    .Add("オークル40", 0.78f, 0.61f, 0.47f)
                    .Add("オークル50", 0.70f, 0.53f, 0.40f)
                    .Add("ピンクオークル00", 0.97f, 0.85f, 0.79f)
                    .Add("ピンクオークル10", 0.94f, 0.80f, 0.73f)
                    .Add("ピンクオークル20", 0.90f, 0.74f, 0.66f)
                    .Add("ピンクオークル30", 0.84f, 0.67f, 0.58f)
                    .Add("ベージュ20", 0.88f, 0.75f, 0.65f)
                    .Add("ベージュ30", 0.82f, 0.68f, 0.57f),

                new Cosmetic("シェーディング", PaintArea.Skin, 30f, 0.1f, 0.10f)
                    .Add("ライトブラウン", 0.68f, 0.52f, 0.42f)
                    .Add("ブラウン", 0.55f, 0.40f, 0.31f)
                    .Add("ダークブラウン", 0.40f, 0.28f, 0.22f)
                    .Add("グレージュ", 0.58f, 0.50f, 0.45f),

                new Cosmetic("ハイライト", PaintArea.Skin, 20f, 0.1f, 0.12f)
                    .Add("ホワイト", 1.00f, 0.98f, 0.96f)
                    .Add("パール", 0.98f, 0.94f, 0.90f)
                    .Add("シャンパンベージュ", 0.97f, 0.89f, 0.78f),

                new Cosmetic("アイブロウ", PaintArea.Brows, 4f, 0.7f, 0.60f)
                    .Add("ブラック", 0.10f, 0.09f, 0.08f)
                    .Add("ダークブラウン", 0.25f, 0.18f, 0.13f)
                    .Add("ナチュラルブラウン", 0.42f, 0.30f, 0.21f)
                    .Add("ライトブラウン", 0.58f, 0.44f, 0.32f)
                    .Add("グレー", 0.35f, 0.34f, 0.33f),

                new Cosmetic("アイシャドウ", PaintArea.Eyelids, 12f, 0.2f, 0.20f)
                    .Add("ベージュ", 0.85f, 0.72f, 0.62f)
                    .Add("ブラウン", 0.55f, 0.38f, 0.28f)
                    .Add("ピンク", 0.88f, 0.60f, 0.62f)
                    .Add("オレンジ", 0.92f, 0.62f, 0.42f)
                    .Add("ボルドー", 0.48f, 0.18f, 0.22f)
                    .Add("ゴールド", 0.85f, 0.72f, 0.42f),

                new Cosmetic("アイライナー", PaintArea.EyeLine, 2f, 0.8f, 0.80f)
                    .Add("ブラック", 0.06f, 0.05f, 0.05f)
                    .Add("ブラウン", 0.28f, 0.19f, 0.14f),

                new Cosmetic("チーク", PaintArea.Cheeks, 28f, 0.05f, 0.10f)
                    .Add("ピンク", 0.95f, 0.60f, 0.65f)
                    .Add("コーラル", 0.96f, 0.56f, 0.48f)
                    .Add("オレンジ", 0.96f, 0.62f, 0.40f)
                    .Add("ローズ", 0.85f, 0.45f, 0.52f)
                    .Add("ベージュピンク", 0.90f, 0.66f, 0.62f),

                new Cosmetic("口紅", PaintArea.Lips, 8f, 0.5f, 0.40f)
                    .Add("レッド", 0.75f, 0.12f, 0.16f)
                    .Add("ローズ", 0.75f, 0.32f, 0.40f)
                    .Add("ピンク", 0.90f, 0.48f, 0.56f)
                    .Add("コーラル", 0.92f, 0.45f, 0.40f)
                    .Add("オレンジ", 0.93f, 0.45f, 0.22f)
                    .Add("ベージュ", 0.80f, 0.58f, 0.52f)
                    .Add("ボルドー", 0.45f, 0.10f, 0.15f)
                    .Add("ブラウンレッド", 0.55f, 0.22f, 0.18f),
            };
        }

        /// <summary>ツールバーに出す短い名前</summary>
        public static string ShortName(string name)
        {
            return name == "ファンデーション" ? "ファンデ" : name;
        }
    }
}
