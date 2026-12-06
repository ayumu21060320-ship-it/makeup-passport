using System.Collections.Generic;
using UnityEngine;

namespace Makeup
{
    /// <summary>化粧品を塗れる場所（顔の部位）。化粧品ごとに1つ決まっていて、その外には色が乗らない</summary>
    public enum PaintArea
    {
        Skin,     // 肌全体（目・髪は除く）
        Brows,    // 眉のまわり
        Eyelids,  // まぶた（目の上）と目の下少し
        EyeLine,  // 目のふちのまわり
        Cheeks,   // ほほ
        Lips,     // 唇
    }

    /// <summary>化粧品の働き</summary>
    public enum CosmeticEffect
    {
        Color,   // 色を乗せる（ふつうの化粧品）
        Primer,  // 化粧下地：塗った所の素顔の色むらをならす（素顔をぼかした色を乗せる）
        Powder,  // フェイスパウダー：テカリを抑える（色はほとんど変えない）
    }

    /// <summary>化粧品の色1つ（色番）</summary>
    public class Shade
    {
        public readonly string name;   // 例：「オークル20」
        public readonly Color color;

        public Shade(string name, Color color)
        {
            this.name = name;
            this.color = new Color(color.r, color.g, color.b, 1f);
        }
    }

    /// <summary>
    /// 化粧品1つ（ファンデーション・口紅など）。
    /// 決まった色（色番）と、塗り方の最初の設定（太さ・ぼかし・濃さ）を持つ。
    /// 化粧品ごとに専用のレイヤーがあり、一覧の順番がそのまま塗る順番（下から上）になる。
    /// </summary>
    public class Cosmetic
    {
        public readonly string name;        // 一覧に出す名前
        public readonly List<Shade> shades = new List<Shade>();
        public readonly float radius;       // 最初の太さ（テクスチャのピクセル）
        public readonly float hardness;     // 最初の硬さ（0〜1）
        public readonly float flow;         // 最初の濃さ（0〜1）
        public readonly PaintArea area;     // 塗れる場所
        public readonly CosmeticEffect effect;

        public Cosmetic(string name, PaintArea area, float radius, float hardness, float flow, CosmeticEffect effect = CosmeticEffect.Color)
        {
            this.name = name;
            this.area = area;
            this.effect = effect;
            this.radius = radius;
            this.hardness = hardness;
            this.flow = flow;
        }

        public Cosmetic Add(string shadeName, float r, float g, float b)
        {
            shades.Add(new Shade(shadeName, new Color(r, g, b)));
            return this;
        }
    }
}
