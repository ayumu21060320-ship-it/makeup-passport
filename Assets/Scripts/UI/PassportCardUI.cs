using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// パスポートの顔写真のページ（身分事項ページ）の見た目。
    /// 上に国名と紋章、左に顔写真、右に姓・名・生年月日などの欄、右下に自署、下に機械読み取りの2行。
    /// 部品の位置はカードの大きさに対する割合で決めるので、メイク画面（小さい）でも演出（大きい）でも同じ見た目になる。
    /// 国・紋章は架空のもの（PassportData の Country*）。
    /// </summary>
    public class PassportCardUI : MonoBehaviour
    {
        public RawImage photo;  // 顔写真（PassportView もここに付く）
        public Text passportNumber, surname, givenName, nationality, birth, sex, domicile, issue, expiry, authority, signature;
        public Text mrz1, mrz2;
        public RawImage[] emblems = new RawImage[0];

        static readonly Color Paper = new Color(0.95f, 0.91f, 0.89f);
        static readonly Color PaperDark = new Color(0.86f, 0.80f, 0.84f);
        static readonly Color Ink = new Color(0.12f, 0.12f, 0.16f);
        static readonly Color LabelInk = new Color(0.35f, 0.30f, 0.40f);
        static readonly Color Gold = new Color(0.78f, 0.62f, 0.22f);

        /// <summary>中身を書き込む</summary>
        public void SetData(PassportData d)
        {
            // 紋章の絵と等幅の書体は実行中に作る（シーンのファイルには保存できないため）
            foreach (var e in emblems) if (e != null) e.texture = EmblemTexture();
            Font mono = MonoFont();
            if (mono != null) mrz1.font = mrz2.font = mono;

            passportNumber.text = d.passportNumber;
            surname.text = d.surname;
            givenName.text = d.givenName;
            nationality.text = PassportData.CountryCode;
            birth.text = PassportData.FormatDate(d.birth);
            sex.text = d.sex;
            domicile.text = d.domicile;
            issue.text = PassportData.FormatDate(d.issue);
            expiry.text = PassportData.FormatDate(d.expiry);
            authority.text = PassportData.Authority;
            signature.text = d.signature;
            mrz1.text = d.MrzLine1();
            mrz2.text = d.MrzLine2();
        }

        /// <summary>
        /// 顔写真のテクスチャ（正方形）を、パスポートの写真の枠（縦長 3:4）に合わせて左右を切って表示する
        /// </summary>
        public void SetPhoto(Texture texture)
        {
            photo.texture = texture;
            photo.color = Color.white;
            Rect r = photo.rectTransform.rect;
            float aspect = r.height > 0f ? r.width / r.height : 0.75f; // 枠の 幅÷高さ
            float w = Mathf.Clamp01(aspect);
            photo.uvRect = new Rect((1f - w) * 0.5f, 0f, w, 1f);
        }

        // ---------------- 組み立て（シーン自動作成から呼ぶ） ----------------

        /// <summary>parent の中に、幅 width・高さ height のカードを作る（真ん中に置く）</summary>
        public static PassportCardUI Create(Transform parent, float width, float height)
        {
            var bg = UIFactory.CreatePanel("PassportCard", parent, Paper);
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, height);
            bg.raycastTarget = false;
            var card = bg.gameObject.AddComponent<PassportCardUI>();
            float f = height / 310f; // 文字の大きさの倍率（高さ 310 のときを基準にする）

            // 上の帯：紋章・国名（日本語と英語）
            var band = UIFactory.CreatePanel("HeaderBand", rt, PaperDark);
            Area(band.rectTransform, 0f, 0f, 1f, 0.13f);
            band.raycastTarget = false;
            card.emblems = new[] { Emblem(rt, 0.015f, 0.01f, 0.09f, f), Emblem(rt, 0.895f, 0.01f, 0.09f, f) };
            Label(rt, PassportData.CountryJa, 0.30f, 0.015f, 0.30f, 0.10f, 16 * f, Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            Label(rt, PassportData.CountryEn, 0.58f, 0.015f, 0.31f, 0.10f, 12 * f, Ink, TextAnchor.MiddleRight, FontStyle.Bold);

            // 型・発行国・旅券番号
            Label(rt, "旅券 PASSPORT", 0.03f, 0.15f, 0.25f, 0.07f, 10 * f, LabelInk, TextAnchor.MiddleLeft, FontStyle.Bold);
            Field(rt, "型/Type", 0.32f, 0.14f, 0.12f, f, out Text type); type.text = "P";
            Field(rt, "発行国/Issuing country", 0.45f, 0.14f, 0.25f, f, out Text issuing); issuing.text = PassportData.CountryCode;
            Field(rt, "旅券番号/Passport No.", 0.72f, 0.14f, 0.26f, f, out card.passportNumber);

            // 顔写真（縦長の枠）
            var frame = UIFactory.CreatePanel("PhotoFrame", rt, new Color(0.75f, 0.75f, 0.78f));
            Area(frame.rectTransform, 0.03f, 0.25f, 0.26f, 0.57f);
            frame.raycastTarget = false;
            card.photo = UIFactory.CreateRawImage("Photo", frame.transform);
            UIFactory.Place(card.photo.rectTransform, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -2));
            card.photo.color = new Color(0.8f, 0.84f, 0.88f);

            // 姓・名
            Field(rt, "姓/Surname", 0.32f, 0.25f, 0.6f, f, out card.surname);
            Field(rt, "名/Given name", 0.32f, 0.34f, 0.6f, f, out card.givenName);
            // 国籍・生年月日
            Field(rt, "国籍/Nationality", 0.32f, 0.43f, 0.2f, f, out card.nationality);
            Field(rt, "生年月日/Date of birth", 0.55f, 0.43f, 0.4f, f, out card.birth);
            // 性別・本籍
            Field(rt, "性別/Sex", 0.32f, 0.52f, 0.2f, f, out card.sex);
            Field(rt, "本籍/Registered Domicile", 0.55f, 0.52f, 0.4f, f, out card.domicile);
            // 発行年月日・有効期間満了日・発行官庁
            Field(rt, "発行年月日/Date of issue", 0.32f, 0.61f, 0.3f, f, out card.issue);
            Field(rt, "有効期間満了日/Date of expiry", 0.32f, 0.70f, 0.3f, f, out card.expiry);
            Label(rt, "発行官庁/Authority", 0.32f, 0.79f, 0.3f, 0.04f, 7 * f, LabelInk, TextAnchor.MiddleLeft, FontStyle.Normal);
            card.authority = Label(rt, "", 0.32f, 0.82f, 0.3f, 0.06f, 8 * f, Ink, TextAnchor.UpperLeft, FontStyle.Bold);

            // 所持人自署（手書き風。斜めの太字で代わりにする）
            Label(rt, "所持人自署/Signature of bearer", 0.64f, 0.61f, 0.34f, 0.04f, 7 * f, LabelInk, TextAnchor.MiddleLeft, FontStyle.Normal);
            card.signature = Label(rt, "", 0.64f, 0.66f, 0.34f, 0.14f, 20 * f, new Color(0.15f, 0.15f, 0.3f), TextAnchor.MiddleCenter, FontStyle.Italic);

            // 機械読み取りの2行（等幅の書体が PC にあればそれを使う）
            var mrzBg = UIFactory.CreatePanel("MrzArea", rt, new Color(0.98f, 0.97f, 0.96f));
            Area(mrzBg.rectTransform, 0f, 0.885f, 1f, 0.115f);
            mrzBg.raycastTarget = false;
            card.mrz1 = Label(rt, "", 0.025f, 0.89f, 0.95f, 0.05f, 11.5f * f, Ink, TextAnchor.MiddleLeft, FontStyle.Normal);
            card.mrz2 = Label(rt, "", 0.025f, 0.94f, 0.95f, 0.05f, 11.5f * f, Ink, TextAnchor.MiddleLeft, FontStyle.Normal);
            return card;
        }

        /// <summary>小さいラベル（上）と、その値（下）の組</summary>
        static void Field(RectTransform card, string label, float x, float y, float w, float f, out Text value)
        {
            Label(card, label, x, y, w, 0.04f, 7 * f, LabelInk, TextAnchor.MiddleLeft, FontStyle.Normal);
            value = Label(card, "", x, y + 0.035f, w, 0.05f, 11 * f, Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
        }

        /// <summary>カードの左上を 0,0 とした割合 (x, y, 幅, 高さ) の位置に文字を置く</summary>
        static Text Label(RectTransform card, string text, float x, float y, float w, float h, float size, Color color, TextAnchor align, FontStyle style)
        {
            var t = UIFactory.CreateText("Text", card, text, Mathf.Max(6, Mathf.RoundToInt(size)), align);
            t.font = UIFactory.PrintFont; // 印刷された文字（画面の文字のドット風の書体は使わない）
            t.color = color;
            t.fontStyle = style;
            Area(t.rectTransform, x, y, w, h);
            return t;
        }

        /// <summary>カードの左上を 0,0 とした割合で位置を決める</summary>
        static void Area(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(x, 1f - (y + h));
            rt.anchorMax = new Vector2(x + w, 1f - y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>架空の国の紋章（金色の輪と星）</summary>
        static RawImage Emblem(RectTransform card, float x, float y, float w, float f)
        {
            var img = UIFactory.CreateRawImage("Emblem", card);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(x + w * 0.5f, 1f - (y + 0.055f));
            float size = 34f * f;
            rt.sizeDelta = new Vector2(size, size);
            img.raycastTarget = false;
            return img;
        }

        static Texture2D emblem;
        static Texture2D EmblemTexture()
        {
            if (emblem != null) return emblem;
            const int n = 64;
            var px = new Color[n * n];
            float c = n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / c;          // 0〜1
                    float ang = Mathf.Atan2(dy, dx) + Mathf.PI / 2f;     // 星の角が真上に来るように
                    float star = 0.45f + 0.17f * Mathf.Cos(5f * ang);    // 5 つの角の星の外形
                    bool ring = r > 0.80f && r < 0.95f;
                    bool inStar = r < star * 0.9f;
                    px[y * n + x] = ring || inStar ? Gold : new Color(0, 0, 0, 0);
                }
            emblem = TextureUtil.CreateTexture(n, n, px, "Emblem");
            return emblem;
        }

        /// <summary>機械読み取り欄用の等幅の書体（PC に入っていれば）</summary>
        static Font MonoFont()
        {
            try { return Font.CreateDynamicFontFromOSFont(new[] { "OCR-B", "Consolas", "Courier New", "Menlo", "Courier" }, 16); }
            catch { return null; }
        }
    }
}
