using System;
using UnityEngine;

namespace Makeup
{
    /// <summary>判定の調整値（インスペクターで変えられる）</summary>
    [Serializable]
    public class JudgeSettings
    {
        [Tooltip("比べるときに縮小する大きさ（64 なら 64x64）")]
        public int compareSize = 64;

        [Tooltip("合格ライン（総合一致度がこれ以上で合格）")]
        [Range(0, 100)] public float passThreshold = 80f;

        [Tooltip("部位の最低ライン。1つでもこれを下回ると、総合が合格ラインを超えていても怪しまれて不合格")]
        [Range(0, 100)] public float minRegionScore = 60f;

        [Tooltip("色の差 ΔE がこの値以上だと一致度 0%。小さくするほど判定が厳しくなる")]
        public float zeroScoreDeltaE = 35f;

        public RegionMaskSet masks = new RegionMaskSet();
    }

    /// <summary>
    /// 一致度判定。
    /// 1) 合成した顔とパスポート写真を小さく縮小する（細かいノイズを無視して、全体の印象で比べるため）
    /// 2) 両方を Lab 色空間に変換する
    /// 3) 部位ごとに、マスクの内側のピクセルの色の差（ΔE）を平均する
    /// 4) 差 0 → 100%、差 zeroScoreDeltaE 以上 → 0% として一致度にする
    /// 5) 部位の重みで平均して総合一致度を出す
    /// </summary>
    public class MatchJudge
    {
        readonly JudgeSettings settings;
        readonly float[][] maskWeights; // 部位ごとの重み配列（compareSize x compareSize）

        public MatchJudge(JudgeSettings settings)
        {
            this.settings = settings;
            int size = settings.compareSize;
            var entries = settings.masks.entries;
            maskWeights = new float[entries.Length][];
            for (int i = 0; i < entries.Length; i++)
                maskWeights[i] = RegionMaskSet.BuildWeights(entries[i], size);
        }

        /// <summary>部位1つ分の印（比べる画像と同じ大きさ。1 = その部位）と重み</summary>
        public struct RegionMask
        {
            public FaceRegion region;
            public float weight;
            public float[] mask;
        }

        /// <summary>
        /// テクスチャどうしで比べる（本物のモデル用）。face と target は同じ大きさ（w x h）の、塗る範囲の画像。
        /// 部位の印も同じ大きさ。比べる前に 1/step に縮小する（細かいむらを無視するため）。
        /// 光や影が入らないので、違いは「顔の色（化粧）」だけになる
        /// </summary>
        public JudgeResult EvaluateTexture(Color[] face, Color[] target, int w, int h, System.Collections.Generic.List<RegionMask> regions, int step = 6)
        {
            int sw = Mathf.Max(1, w / step), sh = Mathf.Max(1, h / step);
            LabColor[] faceLab = ToLab(TextureUtil.Downscale(face, w, h, sw, sh));
            LabColor[] targetLab = ToLab(TextureUtil.Downscale(target, w, h, sw, sh));

            var result = new JudgeResult { passThreshold = settings.passThreshold, minRegionScore = settings.minRegionScore };
            float weightedSum = 0f, weightTotal = 0f;
            foreach (var rm in regions)
            {
                float[] mask = DownscaleMask(rm.mask, w, h, sw, sh);
                float diffSum = 0f, maskSum = 0f;
                for (int i = 0; i < mask.Length; i++)
                {
                    if (mask[i] <= 0f) continue;
                    diffSum += LabColor.DeltaE(faceLab[i], targetLab[i]) * mask[i];
                    maskSum += mask[i];
                }
                if (maskSum <= 0f) continue;
                float avg = diffSum / maskSum;
                float score = Mathf.Clamp01(1f - avg / settings.zeroScoreDeltaE) * 100f;
                float wgt = Mathf.Max(0f, rm.weight);
                result.regions.Add(new RegionScore { region = rm.region, score = score, averageDeltaE = avg, weight = wgt });
                weightedSum += score * wgt;
                weightTotal += wgt;
            }
            result.totalScore = weightTotal > 0f ? weightedSum / weightTotal : 0f;
            return result;
        }

        static float[] DownscaleMask(float[] mask, int w, int h, int sw, int sh)
        {
            var px = new Color[mask.Length];
            for (int i = 0; i < mask.Length; i++) px[i] = new Color(mask[i], 0f, 0f, 1f);
            Color[] small = TextureUtil.Downscale(px, w, h, sw, sh);
            var result = new float[small.Length];
            for (int i = 0; i < small.Length; i++) result[i] = small[i].r;
            return result;
        }

        public JudgeResult Evaluate(Color[] face, int faceW, int faceH, Color[] passport, int passW, int passH)
        {
            int size = settings.compareSize;
            LabColor[] faceLab = ToLab(TextureUtil.Downscale(face, faceW, faceH, size, size));
            LabColor[] passLab = ToLab(TextureUtil.Downscale(passport, passW, passH, size, size));

            var result = new JudgeResult { passThreshold = settings.passThreshold, minRegionScore = settings.minRegionScore };
            var entries = settings.masks.entries;
            float weightedSum = 0f, weightTotal = 0f;

            for (int r = 0; r < entries.Length; r++)
            {
                float[] mask = maskWeights[r];
                float diffSum = 0f, maskSum = 0f;
                for (int i = 0; i < mask.Length; i++)
                {
                    if (mask[i] <= 0f) continue;
                    diffSum += LabColor.DeltaE(faceLab[i], passLab[i]) * mask[i];
                    maskSum += mask[i];
                }
                if (maskSum <= 0f) continue; // マスクが空の部位は判定しない

                float avg = diffSum / maskSum;
                float score = Mathf.Clamp01(1f - avg / settings.zeroScoreDeltaE) * 100f;
                float w = Mathf.Max(0f, entries[r].weight);

                result.regions.Add(new RegionScore
                {
                    region = entries[r].region,
                    score = score,
                    averageDeltaE = avg,
                    weight = w,
                });
                weightedSum += score * w;
                weightTotal += w;
            }

            result.totalScore = weightTotal > 0f ? weightedSum / weightTotal : 0f;
            return result;
        }

        static LabColor[] ToLab(Color[] px)
        {
            var lab = new LabColor[px.Length];
            for (int i = 0; i < px.Length; i++) lab[i] = LabColor.FromColor(px[i]);
            return lab;
        }
    }
}
