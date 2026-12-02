using System.Collections.Generic;

namespace Makeup
{
    /// <summary>部位1つ分の判定結果</summary>
    public struct RegionScore
    {
        public FaceRegion region;
        public float score;         // 一致度 0〜100
        public float averageDeltaE; // 色の差の平均（小さいほど似ている）
        public float weight;
    }

    /// <summary>「審査へ送る」の結果</summary>
    public class JudgeResult
    {
        public readonly List<RegionScore> regions = new List<RegionScore>();
        public float totalScore;     // 重み付きの総合一致度 0〜100
        public float passThreshold;  // 合格ライン
        public float minRegionScore; // 部位の最低ライン（1つでも下回ると不合格）

        /// <summary>一番点の低い部位（部位が無ければ null）</summary>
        public RegionScore? WorstRegion
        {
            get
            {
                RegionScore? worst = null;
                foreach (var r in regions)
                    if (worst == null || r.score < worst.Value.score) worst = r;
                return worst;
            }
        }

        /// <summary>総合が合格ライン以上で、どの部位も最低ラインを下回っていなければ合格</summary>
        public bool Passed => totalScore >= passThreshold && (WorstRegion == null || WorstRegion.Value.score >= minRegionScore);
    }
}
