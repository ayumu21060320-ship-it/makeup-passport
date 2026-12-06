using System;
using System.Collections.Generic;
using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 違法入国したい依頼人からの依頼1件。
    /// 依頼人の素顔と、持ってきた偽造パスポートの顔（お手本）の違いをランダムに作る。
    ///
    /// 違いは「化粧品で再現できるもの」だけにする：
    /// - 肌の色（ファンデーションの2色を混ぜれば作れる色）
    /// - 眉の色（アイブロウの色番のどれか）・眉の太さ（太くする方だけ。素顔の眉は消せないので）
    /// - 唇の色（口紅の色番のどれか）
    /// 髪・目の色は変えない（化粧ではどうにもならないので）。
    /// 違いが多いほど難しく、報酬が高い。
    /// どの違いも見て分かる大きさにし、素顔のままでは審査に通らないことを判定で確かめてから出す。
    ///
    /// 本物のモデル（MakeHuman）のときは CreateForModel を使う。依頼人の素顔はモデルの肌そのままで、
    /// お手本は「その肌に、手持ちの化粧品で化粧をした顔」をコードで作る（ファンデ・眉・口紅・チーク）。
    /// なので、同じ化粧品で同じように塗れば必ず再現できる。
    /// </summary>
    public class ClientRequest
    {
        /// <summary>お手本と素顔の違いの種類</summary>
        public enum Difference { Skin, BrowColor, BrowThickness, Lips, Cheeks }

        public int seed;
        public PassportData passport;                 // 偽造パスポートの中身
        public PlaceholderImages.FaceLook customer;   // 依頼人の素顔
        public PlaceholderImages.FaceLook target;     // パスポートの写真の顔（お手本）
        public List<Difference> differences = new List<Difference>();
        public int reward;                            // 報酬（円）
        public float timeLimitSeconds;
        public string message;                        // 依頼人のひとこと
        public Color[] targetPixels;                  // 本物のモデル用：お手本の顔（塗る範囲の画像）

        /// <summary>難しさ（1〜4。違いの数）</summary>
        public int Difficulty => differences.Count;

        static readonly string[] Messages =
        {
            "どうしても今日中に入国したいんだ。",
            "向こうで家族が待ってる。頼む。",
            "詳しいことは聞かないでくれ。",
            "前の店では失敗したんだ……今度こそ頼む。",
            "報酬ははずむ。とにかく似せてくれ。",
            "写真の人？ ……知り合いだよ。",
        };

        static readonly Color[] HairColors =
        {
            new Color(0.08f, 0.07f, 0.07f), new Color(0.25f, 0.17f, 0.12f), new Color(0.45f, 0.30f, 0.18f),
        };
        static readonly Color[] IrisColors = { new Color(0.10f, 0.07f, 0.06f), new Color(0.30f, 0.20f, 0.12f) };

        public static ClientRequest Create(int seed, string sex = "F")
        {
            var request = CreatePlaceholder(seed);
            request.passport = PassportData.CreateRandom(seed, sex);
            return request;
        }

        static ClientRequest CreatePlaceholder(int seed)
        {
            var rng = new System.Random(seed);
            int count = 1 + rng.Next(4); // 違いの数（難しさ）は先に決めて、作り直しても変えない
            ClientRequest request = null;
            // 素顔のままで合格しそうな組み合わせなら、中身だけ作り直す（同じ seed なら毎回同じ結果になる）
            for (int attempt = 0; attempt < 40; attempt++)
            {
                request = CreateCandidate(seed, rng, count);
                if (!PassesWithoutMakeup(request)) break;
            }
            return request;
        }

        static MatchJudge checkJudge;

        /// <summary>
        /// 化粧をしないで送ったら合格しそうか（仮の顔の絵で判定する）。
        /// 写真の撮り方で点が少し変わるので、合格ラインより 8% 低くても「合格しそう」とみなす
        /// </summary>
        public static bool PassesWithoutMakeup(ClientRequest r)
        {
            if (checkJudge == null) checkJudge = new MatchJudge(new JudgeSettings());
            const int n = 256;
            Color[] bare = PlaceholderImages.DrawFace(n, r.customer);
            Color[] target = PlaceholderImages.DrawFace(n, r.target);
            var result = checkJudge.Evaluate(bare, n, n, target, n, n);
            var worst = result.WorstRegion;
            bool regionsOk = worst == null || worst.Value.score >= result.minRegionScore;
            return regionsOk && result.totalScore >= result.passThreshold - 8f;
        }

        static ClientRequest CreateCandidate(int seed, System.Random rng, int count)
        {
            var cosmetics = CosmeticCatalog.CreateDefault();
            var foundation = Find(cosmetics, "ファンデーション").shades;
            var eyebrow = Find(cosmetics, "アイブロウ").shades;
            var lipstick = Find(cosmetics, "口紅").shades;

            // ---- 依頼人の素顔 ----
            var c = PlaceholderImages.Customer; // 背景などはそのまま使う
            Color skinA = foundation[rng.Next(foundation.Count)].color, skinB = foundation[rng.Next(foundation.Count)].color;
            c.skin = Color.Lerp(skinA, skinB, (float)rng.NextDouble());
            c.hair = HairColors[rng.Next(HairColors.Length)];
            c.brow = eyebrow[rng.Next(eyebrow.Count)].color;
            c.iris = IrisColors[rng.Next(IrisColors.Length)];
            c.lip = Color.Lerp(c.skin, new Color(0.86f, 0.52f, 0.52f), 0.5f); // 化粧していない、うすい唇
            c.lip.a = 1f;
            c.browThickness = 0.012f + (float)rng.NextDouble() * 0.008f;

            // ---- お手本（パスポートの写真の顔）：素顔のいくつかを変える ----
            var t = c;
            var all = new List<Difference> { Difference.Skin, Difference.BrowColor, Difference.BrowThickness, Difference.Lips };
            Shuffle(all, rng);
            var chosen = all.GetRange(0, count);
            foreach (var d in chosen)
            {
                switch (d)
                {
                    case Difference.Skin:
                        // ファンデーションの2色を混ぜた色で、素顔とはっきり違う色
                        for (int i = 0; i < 30; i++)
                        {
                            Color a = foundation[rng.Next(foundation.Count)].color, b = foundation[rng.Next(foundation.Count)].color;
                            t.skin = Color.Lerp(a, b, (float)rng.NextDouble());
                            if (DeltaE(t.skin, c.skin) > 15f) break;
                        }
                        break;
                    case Difference.BrowColor:
                        for (int i = 0; i < 30; i++)
                        {
                            t.brow = eyebrow[rng.Next(eyebrow.Count)].color;
                            if (DeltaE(t.brow, c.brow) > 20f) break;
                        }
                        break;
                    case Difference.BrowThickness:
                        t.browThickness = 0.030f + (float)rng.NextDouble() * 0.006f; // 太い眉（描き足せば作れる）
                        break;
                    case Difference.Lips:
                        for (int i = 0; i < 30; i++)
                        {
                            t.lip = lipstick[rng.Next(lipstick.Count)].color;
                            if (DeltaE(t.lip, c.lip) > 15f) break;
                        }
                        break;
                }
            }
            // 混ぜた色の透明度を 1 に戻しておく
            c.skin.a = t.skin.a = c.brow.a = t.brow.a = t.lip.a = 1f;

            // 並びを見やすい順（肌 → 眉の色 → 眉の太さ → 唇）にそろえる
            chosen.Sort();

            return new ClientRequest
            {
                seed = seed,
                passport = PassportData.CreateRandom(seed),
                customer = c,
                target = t,
                differences = chosen,
                reward = 30000 + 20000 * count + rng.Next(0, 10) * 1000,
                timeLimitSeconds = 300f,
                message = Messages[rng.Next(Messages.Length)],
            };
        }

        /// <summary>違いの名前（依頼の画面には出さない。テストや調整用）</summary>
        public static string Describe(Difference d)
        {
            switch (d)
            {
                case Difference.Skin: return "肌の色";
                case Difference.BrowColor: return "眉の色";
                case Difference.BrowThickness: return "眉の太さ";
                case Difference.Cheeks: return "ほほの色";
                default: return "唇の色";
            }
        }

        // ---------------- 本物のモデル用 ----------------

        /// <summary>
        /// 本物のモデル用の依頼。basePixels はモデルの肌の塗る範囲（w x h）、areaMask は化粧品の塗れる場所の印、
        /// regions は審査で比べる部位。お手本は「素顔に、手持ちの化粧品の色で化粧をした顔」をコードで作る
        /// </summary>
        public static ClientRequest CreateForModel(int seed, string sex, Color[] basePixels, int w, int h,
                                                   Func<PaintArea, float[]> areaMask, List<MatchJudge.RegionMask> regions)
        {
            var rng = new System.Random(seed);
            int count = 1 + rng.Next(4); // 違いの数（難しさ）は先に決めて、作り直しても変えない
            var cosmetics = CosmeticCatalog.CreateDefault();
            var judge = new MatchJudge(new JudgeSettings());
            var masks = new Dictionary<PaintArea, float[]>();
            float[] Mask(PaintArea a)
            {
                if (!masks.TryGetValue(a, out float[] m)) masks[a] = m = areaMask(a);
                return m;
            }

            ClientRequest request = null;
            for (int attempt = 0; attempt < 40; attempt++)
            {
                var all = new List<Difference> { Difference.Skin, Difference.BrowColor, Difference.Lips, Difference.Cheeks };
                Shuffle(all, rng);
                var chosen = all.GetRange(0, count);
                chosen.Sort();

                var target = (Color[])basePixels.Clone();
                foreach (var d in chosen)
                {
                    switch (d)
                    {
                        case Difference.Skin:
                        {
                            var shades = Find(cosmetics, "ファンデーション").shades;
                            Color c = Color.Lerp(shades[rng.Next(shades.Count)].color, shades[rng.Next(shades.Count)].color, (float)rng.NextDouble());
                            Apply(target, Mask(PaintArea.Skin), c, 0.75f);
                            break;
                        }
                        case Difference.Cheeks:
                        {
                            var shades = Find(cosmetics, "チーク").shades;
                            Apply(target, Mask(PaintArea.Cheeks), shades[rng.Next(shades.Count)].color, 0.5f);
                            break;
                        }
                        case Difference.BrowColor:
                        {
                            var shades = Find(cosmetics, "アイブロウ").shades;
                            Apply(target, Mask(PaintArea.Brows), shades[rng.Next(3)].color, 0.75f); // 黒・こげ茶・茶のどれか（濃く描いた眉）
                            break;
                        }
                        case Difference.Lips:
                        {
                            var shades = Find(cosmetics, "口紅").shades;
                            Apply(target, Mask(PaintArea.Lips), shades[rng.Next(shades.Count)].color, 0.85f);
                            break;
                        }
                    }
                }

                request = new ClientRequest
                {
                    seed = seed,
                    passport = PassportData.CreateRandom(seed, sex),
                    differences = chosen,
                    targetPixels = target,
                    reward = 30000 + 20000 * count + rng.Next(0, 10) * 1000,
                    timeLimitSeconds = 300f,
                    message = Messages[rng.Next(Messages.Length)],
                };

                // 素顔のままで合格しそうなら作り直す（合格ラインより 8% 低くても「しそう」とみなす）
                var result = judge.EvaluateTexture(basePixels, target, w, h, regions);
                var worst = result.WorstRegion;
                bool regionsOk = worst == null || worst.Value.score >= result.minRegionScore;
                if (!(regionsOk && result.totalScore >= result.passThreshold - 8f)) break;
            }
            return request;
        }

        /// <summary>化粧を1つ塗る：色 c を、場所の印 mask（null なら全部）× 濃さ alpha で重ねる</summary>
        public static void Apply(Color[] pixels, float[] mask, Color c, float alpha)
        {
            for (int i = 0; i < pixels.Length; i++)
            {
                float a = alpha * (mask == null ? 1f : mask[i]);
                if (a <= 0f) continue;
                Color p = pixels[i];
                pixels[i] = new Color(p.r + (c.r - p.r) * a, p.g + (c.g - p.g) * a, p.b + (c.b - p.b) * a, p.a); // a（テカり）はそのまま
            }
        }

        static Cosmetic Find(List<Cosmetic> list, string name) => list.Find(x => x.name == name);

        static float DeltaE(Color a, Color b) => LabColor.DeltaE(LabColor.FromColor(a), LabColor.FromColor(b));

        static void Shuffle<T>(List<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
