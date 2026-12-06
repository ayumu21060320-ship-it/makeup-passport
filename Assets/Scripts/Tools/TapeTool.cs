using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// テープ：本物のリフトアップテープと同じ貼り方。
    /// 1) 押す：テープの端を、押した所の肌に貼る（まだ向きが決まらないので、肌には何も描かない）
    /// 2) ドラッグ：貼った端の少し（テープの 3 割）だけが肌に付いていて、残りは肌から浮いたまま、
    ///    つまんで引っぱっている状態。浮いた部分は顔の前の帯として、貼った所からマウスの所まで伸びる。
    ///    貼った所のまわりの顔の表面が、引っぱる向きに動く
    /// 3) 離す：浮いていた部分も、離した所に向かって肌に貼りつく（テープ全体が肌に描かれる）
    ///
    /// - リフトアップテープ：大きめ。ほほ・こめかみに貼って上や耳の方へ引くと、フェイスラインが上がる
    /// - アイテープ：小さめ。目じりの外側に貼って引くと、つり目・横に長い目になる
    /// 肌に貼った部分は素顔（ファンデーションより下）に描くので、上からファンデーションを塗れば隠れる。元に戻すではがせる。
    /// 大きさ・引っぱれる量は、メイク画面の顔の大きさ（頭の高さ 約 1.9）を基準にした値。
    /// </summary>
    public class TapeTool : IPaintTool
    {
        public enum Kind { Lift, Eye }

        readonly Kind kind;
        readonly MakeupDocument document;
        readonly FaceModel model;
        readonly ISurfaceMapper mapper;
        readonly ISurfaceRaycaster caster;

        // 種類ごとの大きさ
        float RadiusWorld => kind == Kind.Lift ? 0.45f : 0.16f;   // 引っぱりが効く範囲
        float MaxPullWorld => kind == Kind.Lift ? 0.14f : 0.05f;  // 一番強く引いたときに動く量
        float PullFactor => kind == Kind.Lift ? 0.35f : 0.25f;    // ドラッグの量に対する引っぱる量
        float TapeLength => kind == Kind.Lift ? 70f : 34f;        // テープ全体の長さの目安（テクスチャのピクセル）
        float TapeWidth => kind == Kind.Lift ? 24f : 10f;         // テープの幅（テクスチャのピクセル）
        float StripWidthWorld => kind == Kind.Lift ? 0.13f : 0.055f; // 浮いている半分の幅（3D）

        FaceDeformer.Tape current;
        FloatingTape floating;
        bool active;
        Vector2 downView;     // 押した所（画面）
        Vector2 downTexel;    // 押した所（テクスチャ）
        Vector3 anchorWorld;  // 押した所（3D）
        Vector3 pullWorld;    // 今の引っぱり（3D）
        PixelRect area;       // テープの見た目を描く範囲（押した所のまわり）
        Color[] areaBefore;   // テープを描く前の素顔（ドラッグ中に描き直すため）
        Vector2 dirTexel = new Vector2(1f, 0f); // テープの向き（テクスチャの上。押した所 → つまんでいる所）

        public TapeTool(Kind kind, MakeupDocument document, FaceModel model, ISurfaceMapper mapper, ISurfaceRaycaster caster)
        {
            this.kind = kind;
            this.document = document;
            this.model = model;
            this.mapper = mapper;
            this.caster = caster;
        }

        // ---------------- 1) 押す：半分を貼る ----------------

        public void Begin(Vector2 viewPos)
        {
            active = false;
            if (model.Deformer == null) return;
            if (!caster.TryRaycast(viewPos, out RaycastHit hit)) return;
            if (!mapper.TryMap(viewPos, out SurfaceHit sh)) return; // 塗れる範囲（頭）の外には貼らない

            Transform mt = model.MeshTransform;
            float scale = Mathf.Max(0.0001f, mt.lossyScale.x);
            current = new FaceDeformer.Tape
            {
                anchor = mt.InverseTransformPoint(hit.point),
                pull = Vector3.zero,
                radius = RadiusWorld / scale,
            };
            model.Deformer.Add(current);
            anchorWorld = hit.point;
            pullWorld = Vector3.zero;
            downView = viewPos;
            downTexel = sh.texel;
            dirTexel = new Vector2(1f, 0f);
            active = true;

            // テープを描く範囲の元の素顔を控える（ドラッグ中は描き直し、元に戻すにも使う）
            var stack = document.Stack;
            float reach = TapeLength * 1.8f;
            area = new PixelRect(
                Mathf.FloorToInt(downTexel.x - reach), Mathf.FloorToInt(downTexel.y - reach),
                Mathf.CeilToInt(downTexel.x + reach) + 1, Mathf.CeilToInt(downTexel.y + reach) + 1).ClampTo(stack.Width, stack.Height);
            areaBefore = new Color[area.Width * area.Height];
            CopyArea(stack.BasePixels, stack.Width, area, areaBefore, toArea: true);
            dragging = false; // 向きが決まるまで（少し動かすまで）は、肌には何も描かない
        }

        bool dragging; // 少し動かして、テープの向きが決まったか

        // ---------------- 2) ドラッグ：浮いた半分をつまんで引っぱる ----------------

        public void Drag(Vector2 viewPos)
        {
            if (!active) return;

            // 貼った所を通り、カメラに向いた平面の上で、つまんでいる所（マウス）の 3D の位置を求める
            var plane = new Plane(-caster.CameraForward, anchorWorld);
            Ray ray = caster.ViewRay(viewPos);
            if (!plane.Raycast(ray, out float enter)) return;
            Vector3 held = ray.GetPoint(enter);

            pullWorld = Vector3.ClampMagnitude((held - anchorWorld) * PullFactor, MaxPullWorld);
            current.pull = model.MeshTransform.InverseTransformVector(pullWorld);
            model.Deformer.Rebuild();

            // テープの向き：マウスの下の顔の位置（元の形の当たり判定で）へ向ける。顔から外れていれば、少しだけ先で測る
            Vector2 drag = viewPos - downView;
            if (drag.sqrMagnitude > 16f)
            {
                dragging = true;
                SurfaceHit h;
                bool ok = mapper.TryMap(viewPos, out h) || mapper.TryMap(downView + drag.normalized * 8f, out h);
                if (ok)
                {
                    Vector2 d = h.texel - downTexel;
                    if (d.sqrMagnitude > 1e-6f) dirTexel = d.normalized;
                }
            }

            if (!dragging) return;

            // 肌に付いている端を描き直し、浮いた部分を、動いた貼り口からマウスまで伸ばす
            DrawOnSkin(0f);
            if (floating == null) floating = new FloatingTape(model.PaintMaterial);
            floating.Set(anchorWorld + pullWorld, held, StripWidthWorld, caster.CameraForward);
        }

        // ---------------- 3) 離す：残り半分も貼る ----------------

        public void End(Vector2 viewPos)
        {
            if (!active) return;
            Drag(viewPos);
            active = false;
            floating?.Hide();

            // 残り半分は、離した所（顔の上）まで伸ばして貼る。顔から外れていたら、決まった長さで貼る
            float second = TapeLength * 0.6f;
            if (mapper.TryMap(viewPos, out SurfaceHit endHit))
            {
                Vector2 d = endHit.texel - downTexel;
                if (d.sqrMagnitude > 1e-6f) dirTexel = d.normalized;
                second = Mathf.Clamp(d.magnitude, TapeLength * 0.4f, TapeLength * 1.2f);
            }
            DrawOnSkin(second);

            // 元に戻す用に、描く前の素顔を控える
            var stack = document.Stack;
            var before = new Color32[areaBefore.Length];
            for (int i = 0; i < before.Length; i++) before[i] = areaBefore[i];

            model.RefreshCollider();
            document.History.Push(new TapeCommand(stack, model.Deformer, current, area, before, model.RefreshCollider));
            current = null;
        }

        // ---------------- テープの見た目（肌の上） ----------------

        /// <summary>
        /// 素顔を元に戻してから、肌に貼った部分を描く。
        /// 最初に付いている端は、押した所から「つまんでいる向きの反対」へテープの 3 割。secondLength が 0 より大きければ、
        /// 押した所からつまんでいた向きへ、その長さぶんも描く（離したあと＝テープ全体）
        /// </summary>
        void DrawOnSkin(float secondLength)
        {
            var stack = document.Stack;
            CopyArea(stack.BasePixels, stack.Width, area, areaBefore, toArea: false);
            float first = TapeLength * 0.3f; // 押した所から後ろへ、テープの 3 割（最初に肌に付いている端）
            Vector2 start = downTexel - dirTexel * first;
            Vector2 end = downTexel + dirTexel * secondLength;
            Vector2 center = (start + end) * 0.5f;
            TapeVisual.Draw(stack.BasePixels, stack.Width, stack.Height, center, dirTexel, first + secondLength, TapeWidth);
            stack.MarkDirty(area);
        }

        static void CopyArea(Color[] pixels, int width, PixelRect r, Color[] buffer, bool toArea)
        {
            int i = 0;
            for (int y = r.yMin; y < r.yMax; y++)
                for (int x = r.xMin; x < r.xMax; x++, i++)
                {
                    if (toArea) buffer[i] = pixels[y * width + x];
                    else pixels[y * width + x] = buffer[i];
                }
        }
    }
}
