using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// テープ：顔を押した所に貼り、ドラッグした向きに顔の表面を引っぱる（離すと固定）。
    /// - リフトアップテープ：大きめ。ほほ・こめかみに貼って上や耳の方へ引くと、フェイスラインが上がる
    /// - アイテープ：小さめ。目じりの外側に貼って引くと、つり目・横に長い目になる
    /// 貼ったテープは素顔（ファンデーションより下）に肌色の半透明の四角として描かれる。元に戻すではがせる。
    ///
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
        float TapeLength => kind == Kind.Lift ? 70f : 34f;        // テープの見た目（テクスチャのピクセル）
        float TapeWidth => kind == Kind.Lift ? 24f : 10f;

        FaceDeformer.Tape current;
        bool active;
        Vector2 downView;     // 押した所（画面）
        Vector2 downTexel;    // 押した所（テクスチャ）
        Vector3 anchorWorld;  // 押した所（3D）
        PixelRect area;       // テープの見た目を描く範囲（押した所のまわり）
        Color[] areaBefore;   // テープを描く前の素顔（ドラッグ中に描き直すため）
        Vector2 dirTexel = new Vector2(1f, 0f); // テープの向き（テクスチャの上）

        public TapeTool(Kind kind, MakeupDocument document, FaceModel model, ISurfaceMapper mapper, ISurfaceRaycaster caster)
        {
            this.kind = kind;
            this.document = document;
            this.model = model;
            this.mapper = mapper;
            this.caster = caster;
        }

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
            downView = viewPos;
            downTexel = sh.texel;
            active = true;

            // テープの見た目は押した瞬間から出す。ドラッグ中は向きに合わせて描き直すので、元の素顔を控えておく
            var stack = document.Stack;
            float reach = TapeLength * 1.1f;
            area = new PixelRect(
                Mathf.FloorToInt(downTexel.x - reach), Mathf.FloorToInt(downTexel.y - reach),
                Mathf.CeilToInt(downTexel.x + reach) + 1, Mathf.CeilToInt(downTexel.y + reach) + 1).ClampTo(stack.Width, stack.Height);
            areaBefore = new Color[area.Width * area.Height];
            CopyArea(stack.BasePixels, stack.Width, area, areaBefore, toArea: true);
            dirTexel = new Vector2(1f, 0f);
            DrawTape();
        }

        /// <summary>素顔を元に戻してから、今の向きでテープを描き直す</summary>
        void DrawTape()
        {
            var stack = document.Stack;
            CopyArea(stack.BasePixels, stack.Width, area, areaBefore, toArea: false);
            Vector2 center = downTexel + dirTexel * TapeLength * 0.3f; // テープは貼った所から引っぱる向きに伸びる
            TapeVisual.Draw(stack.BasePixels, stack.Width, stack.Height, center, dirTexel, TapeLength, TapeWidth);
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

        public void Drag(Vector2 viewPos)
        {
            if (!active) return;
            // 貼った所を通り、カメラに向いた平面の上で、指（マウス）がどれだけ動いたかを測る
            var plane = new Plane(-caster.CameraForward, anchorWorld);
            Ray ray = caster.ViewRay(viewPos);
            if (!plane.Raycast(ray, out float enter)) return;
            Vector3 pullWorld = (ray.GetPoint(enter) - anchorWorld) * PullFactor;
            pullWorld = Vector3.ClampMagnitude(pullWorld, MaxPullWorld);
            current.pull = model.MeshTransform.InverseTransformVector(pullWorld);
            model.Deformer.Rebuild();

            // テープの向き：押した所から、引っぱった向きに少し進んだ所の位置で決める。
            // 当たり判定はドラッグ中は元の形のままなので、元の顔の上での向きになる
            Vector2 drag = viewPos - downView;
            if (drag.sqrMagnitude > 4f && mapper.TryMap(downView + drag.normalized * 8f, out SurfaceHit h2))
            {
                Vector2 d = h2.texel - downTexel;
                if (d.sqrMagnitude > 1e-6f) dirTexel = d.normalized;
            }
            DrawTape();
        }

        public void End(Vector2 viewPos)
        {
            if (!active) return;
            Drag(viewPos);
            active = false;

            // テープの見た目はドラッグ中に描いてある。元に戻す用に、描く前の素顔を控える
            var stack = document.Stack;
            var before = new Color32[areaBefore.Length];
            for (int i = 0; i < before.Length; i++) before[i] = areaBefore[i];

            model.RefreshCollider();
            document.History.Push(new TapeCommand(stack, model.Deformer, current, area, before, model.RefreshCollider));
            current = null;
        }
    }
}
