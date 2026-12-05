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
        }

        public void End(Vector2 viewPos)
        {
            if (!active) return;
            Drag(viewPos);
            active = false;

            // テープの向き（テクスチャの上）：押した所から、引っぱった向きに少し進んだ所の位置で決める。
            // 当たり判定はまだ元の形なので、元の顔の上での向きになる
            Vector2 drag = viewPos - downView;
            Vector2 dirTexel = new Vector2(1f, 0f);
            if (drag.sqrMagnitude > 4f && mapper.TryMap(downView + drag.normalized * 8f, out SurfaceHit h2))
                dirTexel = (h2.texel - downTexel).normalized;

            // 素顔にテープの見た目を描く（テープは貼った所から引っぱった向きに伸びる）
            var stack = document.Stack;
            Vector2 center = downTexel + dirTexel * TapeLength * 0.3f;
            PixelRect area = new PixelRect(
                Mathf.FloorToInt(center.x - TapeLength), Mathf.FloorToInt(center.y - TapeLength),
                Mathf.CeilToInt(center.x + TapeLength) + 1, Mathf.CeilToInt(center.y + TapeLength) + 1).ClampTo(stack.Width, stack.Height);
            Color32[] before = TapeCommand.Extract(stack.BasePixels, stack.Width, area);
            TapeVisual.Draw(stack.BasePixels, stack.Width, stack.Height, center, dirTexel, TapeLength, TapeWidth);
            stack.MarkDirty(area);

            model.RefreshCollider();
            document.History.Push(new TapeCommand(stack, model.Deformer, current, area, before, model.RefreshCollider));
            current = null;
        }
    }
}
