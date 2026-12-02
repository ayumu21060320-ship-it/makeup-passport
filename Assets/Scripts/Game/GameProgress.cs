namespace Makeup
{
    /// <summary>
    /// 依頼をまたいで残る進み具合（所持金・こなした件数・今の依頼の番号）。
    /// 次の依頼に進むときはシーンを読み直すので、シーンの外（static）に置く。
    /// ゲームを止めて再生し直すと 0 に戻る（保存はまだしない）。
    /// </summary>
    public static class GameProgress
    {
        public static int Money;        // 所持金（円）
        public static int Succeeded;    // 入国させた件数
        public static int Failed;       // 捕まった件数

        static int? seed;

        /// <summary>今の依頼の番号（同じ番号なら同じ依頼人になる）</summary>
        public static int CurrentSeed
        {
            get
            {
                if (seed == null) seed = System.Environment.TickCount & 0x7fffffff;
                return seed.Value;
            }
        }

        /// <summary>次の依頼人に進む（断ったとき・結果を見たあと）</summary>
        public static void NextRequest()
        {
            seed = new System.Random(CurrentSeed).Next();
        }
    }
}
