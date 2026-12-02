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
        public bool Passed => totalScore >= passThreshold;
    }
}
