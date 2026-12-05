using System;
using System.Text;

namespace Makeup
{
    /// <summary>
    /// パスポートに書いてある中身（架空の国・架空の人）。
    /// 本物の国の旅券に見えないように、国は架空の「ミラリア共和国」にしてある（名前は Country* を変えれば変わる）。
    /// 下の2行の機械読み取り欄（MRZ）は、実際の旅券と同じ決まり（チェック数字付き）で作る。
    /// </summary>
    public class PassportData
    {
        public const string CountryJa = "ミラリア共和国";
        public const string CountryEn = "REPUBLIC OF MIRALIA";
        public const string CountryCode = "MRL";      // 3 文字の国の記号
        public const string Authority = "MINISTRY OF\nTRAVEL AFFAIRS";

        public string type = "P";
        public string passportNumber;   // 9 文字（例：MR1234567）
        public string surname;          // 姓（ローマ字・大文字）
        public string givenName;        // 名
        public string signature;        // 所持人自署（漢字・かな）
        public string sex;              // "F" / "M"
        public string domicile;         // 本籍
        public DateTime birth, issue, expiry;

        static readonly string[] Months = { "JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC" };

        // 架空の名前（ローマ字, 署名）
        static readonly (string, string)[] Surnames =
        {
            ("HOSHINO", "星野"), ("AOKI", "青木"), ("KUDO", "工藤"), ("MINAMI", "南"),
            ("TACHIBANA", "橘"), ("SERIZAWA", "芹沢"), ("KAZAMA", "風間"), ("MORIYA", "守屋"),
        };
        static readonly (string, string)[] GivenNamesF =
        {
            ("HANA", "はな"), ("MIO", "澪"), ("RINA", "里奈"), ("YUKI", "由紀"), ("SAYA", "紗矢"), ("NANAMI", "七海"),
        };
        static readonly (string, string)[] GivenNamesM =
        {
            ("SHOTA", "翔太"), ("RYO", "涼"), ("KENJI", "健二"), ("DAIKI", "大輝"), ("YUTO", "悠斗"), ("HARUKI", "春樹"),
        };
        static readonly string[] Domiciles = { "ARCA", "LUMEN", "VESTA", "NOVARA", "SOLIS" };

        /// <summary>ランダムな架空の人のパスポート（seed が同じなら同じ人）。sex は "F" か "M"</summary>
        public static PassportData CreateRandom(int seed, string sex = "F")
        {
            var rng = new Random(seed);
            bool male = sex == "M";
            var (sur, surJa) = Surnames[rng.Next(Surnames.Length)];
            var givenList = male ? GivenNamesM : GivenNamesF;
            var (giv, givJa) = givenList[rng.Next(givenList.Length)];
            var birth = new DateTime(1980, 1, 1).AddDays(rng.Next(0, 365 * 22));
            var issue = new DateTime(2022, 1, 1).AddDays(rng.Next(0, 365 * 4));
            return new PassportData
            {
                passportNumber = "MR" + rng.Next(0, 10000000).ToString("D7"),
                surname = sur,
                givenName = giv,
                signature = surJa + " " + givJa,
                sex = male ? "M" : "F",
                domicile = Domiciles[rng.Next(Domiciles.Length)],
                birth = birth,
                issue = issue,
                expiry = issue.AddYears(10).AddDays(-1),
            };
        }

        /// <summary>パスポートに書く日付の形（例：20 FEB 1991）</summary>
        public static string FormatDate(DateTime d) => $"{d.Day:00} {Months[d.Month - 1]} {d.Year}";

        // ---------------- 機械読み取り欄（MRZ） ----------------

        /// <summary>1 行目：P&lt;国&lt;姓&lt;&lt;名&lt;&lt;&lt;…（44 文字）</summary>
        public string MrzLine1()
        {
            string s = type + "<" + CountryCode + surname + "<<" + givenName;
            return Pad(s, 44);
        }

        /// <summary>2 行目：旅券番号・国籍・生年月日・性別・有効期限・チェック数字（44 文字）</summary>
        public string MrzLine2()
        {
            string number = Pad(passportNumber, 9);
            string birthStr = birth.ToString("yyMMdd");
            string expiryStr = expiry.ToString("yyMMdd");
            string optional = Pad("", 14);

            var sb = new StringBuilder();
            sb.Append(number).Append(CheckDigit(number));
            sb.Append(CountryCode);
            sb.Append(birthStr).Append(CheckDigit(birthStr));
            sb.Append(sex);
            sb.Append(expiryStr).Append(CheckDigit(expiryStr));
            sb.Append(optional).Append(CheckDigit(optional));
            // 最後は全体のチェック数字（番号＋チェック、生年月日＋チェック、有効期限＋チェック、任意欄＋チェック）
            string composite = sb.ToString(0, 10) + sb.ToString(13, 7) + sb.ToString(21, 22);
            sb.Append(CheckDigit(composite));
            return sb.ToString();
        }

        /// <summary>MRZ のチェック数字（重み 7,3,1 のくり返し。数字はそのまま、A〜Z は 10〜35、&lt; は 0）</summary>
        public static int CheckDigit(string s)
        {
            int[] weights = { 7, 3, 1 };
            int sum = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                int v = c >= '0' && c <= '9' ? c - '0' : c >= 'A' && c <= 'Z' ? c - 'A' + 10 : 0;
                sum += v * weights[i % 3];
            }
            return sum % 10;
        }

        static string Pad(string s, int length) => s.Length >= length ? s.Substring(0, length) : s + new string('<', length - s.Length);
    }
}
