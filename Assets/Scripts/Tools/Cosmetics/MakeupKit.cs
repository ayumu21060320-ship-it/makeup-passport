using System;
using System.Collections.Generic;
using UnityEngine;

namespace Makeup
{
    /// <summary>
    /// 化粧品のセット（メイク道具箱）。
    /// - 今どの化粧品を使っているか。選ぶと、その化粧品のレイヤーに切り替わり、ブラシの設定も切り替わる
    /// - 化粧品ごとに、選んだ色・混ぜ具合・太さ・硬さ・濃さを覚えておく（戻ったときにそのまま続けられる）
    /// - 色は決まった色番から選ぶ。ぴったりの色が無いときは 2 色を混ぜて作る
    ///
    /// レイヤーは化粧品と同じ並び（Layers[i] が Cosmetics[i] 用）。
    /// </summary>
    public class MakeupKit
    {
        /// <summary>色を選ぶ枠（1色目・2色目）</summary>
        public enum Slot { First, Second }

        class State
        {
            public int first;          // 1色目の色番の番号
            public int second = -1;    // 2色目（-1 = 混ぜない）
            public float mix = 0.5f;   // 2色目の割合（0〜1）
            public float radius, hardness, flow;
        }

        readonly List<Cosmetic> cosmetics;
        readonly State[] states;
        readonly MakeupDocument document;
        readonly BrushSettings brush;
        readonly ToolController tools;
        int current;
        bool applying; // 自分でブラシを書き換えている最中

        /// <summary>次に色番を押したとき、どちらの枠に入るか</summary>
        public Slot EditingSlot { get; private set; } = Slot.First;

        /// <summary>化粧品・色・混ぜ具合が変わったとき</summary>
        public event Action Changed;

        public MakeupKit(List<Cosmetic> cosmetics, MakeupDocument document, BrushSettings brush, ToolController tools)
        {
            this.cosmetics = cosmetics;
            this.document = document;
            this.brush = brush;
            this.tools = tools;

            states = new State[cosmetics.Count];
            for (int i = 0; i < states.Length; i++)
            {
                var c = cosmetics[i];
                states[i] = new State { radius = c.radius, hardness = c.hardness, flow = c.flow };
            }

            // スライダーで変えた太さなどを、今の化粧品の設定として覚える
            brush.Changed += RememberBrush;
            // 元に戻すなどでレイヤーが切り替わったら、化粧品もそれに合わせる
            document.Stack.StructureChanged += FollowActiveLayer;

            Select(0);
        }

        public IReadOnlyList<Cosmetic> Cosmetics => cosmetics;
        public int CurrentIndex => current;
        public Cosmetic Current => cosmetics[current];
        public int FirstShade => states[current].first;
        public int SecondShade => states[current].second;
        public float Mix => states[current].mix;
        public bool IsMixing => states[current].second >= 0;

        /// <summary>今の色（混ぜている場合は混ぜた色）</summary>
        public Color CurrentColor
        {
            get
            {
                var s = states[current];
                var shades = Current.shades;
                Color a = shades[s.first].color;
                return s.second < 0 ? a : Color.Lerp(a, shades[s.second].color, s.mix);
            }
        }

        /// <summary>今の色の名前（例：「オークル20」「オークル20 + ピンクオークル10（30%）」）</summary>
        public string CurrentColorName
        {
            get
            {
                var s = states[current];
                var shades = Current.shades;
                string a = shades[s.first].name;
                if (s.second < 0) return a;
                return $"{a} + {shades[s.second].name}（{Mathf.RoundToInt(s.mix * 100f)}%）";
            }
        }

        // ---------------- 化粧品を選ぶ ----------------

        /// <summary>化粧品を選ぶ（そのレイヤーに切り替え、塗る道具にする）</summary>
        public void Select(int index)
        {
            current = Mathf.Clamp(index, 0, cosmetics.Count - 1);
            EditingSlot = Slot.First;
            if (document.Stack.ActiveIndex != current) document.Stack.ActiveIndex = current;
            ApplyToBrush();
            tools.Select(ToolType.Brush);
            Changed?.Invoke();
        }

        void FollowActiveLayer()
        {
            int active = document.Stack.ActiveIndex;
            if (active < 0 || active >= cosmetics.Count || active == current) return;
            current = active;
            EditingSlot = Slot.First;
            ApplyToBrush();
            Changed?.Invoke();
        }

        // ---------------- 色を選ぶ・混ぜる ----------------

        /// <summary>次に色番を押したときに入る枠を選ぶ</summary>
        public void SetEditingSlot(Slot slot)
        {
            EditingSlot = slot;
            Changed?.Invoke();
        }

        /// <summary>色番を押した。今の枠（1色目か2色目）に入れる</summary>
        public void ChooseShade(int shadeIndex)
        {
            if (shadeIndex < 0 || shadeIndex >= Current.shades.Count) return;
            var s = states[current];
            if (EditingSlot == Slot.First) s.first = shadeIndex;
            else s.second = shadeIndex;
            ApplyColor();
        }

        /// <summary>2色目の割合（0〜1）</summary>
        public void SetMix(float t)
        {
            states[current].mix = Mathf.Clamp01(t);
            ApplyColor();
        }

        /// <summary>混ぜるのをやめる（1色だけに戻す）</summary>
        public void ClearSecond()
        {
            states[current].second = -1;
            EditingSlot = Slot.First;
            ApplyColor();
        }

        /// <summary>
        /// スポイトで拾った色に一番近い色番を、今の化粧品の中から選ぶ（混ぜるのはやめる）。
        /// 近さは人の目の感じ方に近い Lab 色空間の距離で測る。
        /// </summary>
        public void PickNearest(Color target)
        {
            states[current].first = NearestShade(Current, target);
            states[current].second = -1;
            EditingSlot = Slot.First;
            ApplyColor();
        }

        public static int NearestShade(Cosmetic cosmetic, Color target)
        {
            var t = LabColor.FromColor(target);
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < cosmetic.shades.Count; i++)
            {
                float d = LabColor.DeltaE(t, LabColor.FromColor(cosmetic.shades[i].color));
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        // ---------------- ブラシとのやり取り ----------------

        void ApplyColor()
        {
            applying = true;
            brush.Color = CurrentColor;
            applying = false;
            Changed?.Invoke();
        }

        void ApplyToBrush()
        {
            var s = states[current];
            applying = true;
            brush.Radius = s.radius;
            brush.Hardness = s.hardness;
            brush.Flow = s.flow;
            brush.Color = CurrentColor;
            applying = false;
        }

        void RememberBrush()
        {
            if (applying) return;
            var s = states[current];
            s.radius = brush.Radius;
            s.hardness = brush.Hardness;
            s.flow = brush.Flow;
        }
    }
}
