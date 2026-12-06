using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>
    /// 左のツールバー。上に化粧品（ファンデーション〜口紅）、下に道具（メイク落とし・スポイトなど）。
    /// 選択中のボタンを色で示す。
    /// </summary>
    public class ToolbarUI : MonoBehaviour
    {
        [System.Serializable]
        public class ToolButton
        {
            public ToolType tool;
            public Button button;
        }

        [Tooltip("化粧品のボタン。順番は CosmeticCatalog の並びと同じ")]
        public Button[] cosmeticButtons = new Button[0];

        [Tooltip("道具のボタン（メイク落とし・スポイト・フェーズ2の道具）")]
        public ToolButton[] buttons = new ToolButton[0];

        ToolController tools;
        MakeupKit kit;

        public void Bind(ToolController tools, MakeupKit kit)
        {
            this.tools = tools;
            this.kit = kit;

            for (int i = 0; i < cosmeticButtons.Length; i++)
            {
                int index = i;
                cosmeticButtons[i].onClick.AddListener(() => kit.Select(index));
            }
            foreach (var tb in buttons)
            {
                var type = tb.tool;
                // まだ作っていない道具（フェーズ2）のボタンは押せなくする
                tb.button.interactable = tools.IsAvailable(type);
                tb.button.onClick.AddListener(() => tools.Select(type));
            }
            tools.ToolChanged += _ => Refresh();
            kit.Changed += Refresh;
            Refresh();
        }

        void Refresh()
        {
            // 塗っているとき（ブラシ）は今の化粧品を、ほかの道具のときはその道具を強調する。
            // メイク落としのときも、どの化粧品を落とすか分かるように化粧品を薄く強調する
            bool painting = tools.Current == ToolType.Brush;
            for (int i = 0; i < cosmeticButtons.Length; i++)
            {
                bool current = i == kit.CurrentIndex;
                UIFactory.SetSelected(cosmeticButtons[i], current && painting, current && !painting);
            }
            foreach (var tb in buttons)
                UIFactory.SetSelected(tb.button, tb.tool == tools.Current && !painting);
        }
    }
}
