using UnityEngine;
using UnityEngine.UI;

namespace Makeup
{
    /// <summary>左のツールバー。押したボタンの道具に切り替え、選択中のボタンを色で示す。</summary>
    public class ToolbarUI : MonoBehaviour
    {
        [System.Serializable]
        public class ToolButton
        {
            public ToolType tool;
            public Button button;
        }

        public ToolButton[] buttons = new ToolButton[0];

        ToolController tools;

        public void Bind(ToolController tools)
        {
            this.tools = tools;
            foreach (var tb in buttons)
            {
                var type = tb.tool;
                // まだ作っていない道具（フェーズ2）のボタンは押せなくする
                tb.button.interactable = tools.IsAvailable(type);
                tb.button.onClick.AddListener(() => tools.Select(type));
            }
            tools.ToolChanged += _ => Refresh();
            Refresh();
        }

        void Refresh()
        {
            foreach (var tb in buttons)
            {
                var img = tb.button.targetGraphic as Image;
                if (img != null) img.color = tb.tool == tools.Current ? UIFactory.AccentColor : UIFactory.ButtonColor;
            }
        }
    }
}
