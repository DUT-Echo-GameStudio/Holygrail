using Fungus;
using UnityEngine;
using UnityEngine.UI;

namespace Holygrail
{
    public class DialogueUiUtility : IDialogueUiUtility
    {
        private Font mFont;

        public void Prepare(Font font)
        {
            mFont = font;

            var say = SayDialog.GetSayDialog();
            var menu = MenuDialog.GetMenuDialog();

            if (say != null)
            {
                ApplyChineseFont(say);
                say.SetActive(false);
            }

            if (menu != null)
            {
                ApplyChineseFont(menu);
                menu.SetActive(false);
            }
        }

        public bool ExecuteBlock(Flowchart flowchart, string blockName)
        {
            if (flowchart == null)
            {
                return false;
            }

            var block = flowchart.FindBlock(blockName);
            return block != null && flowchart.ExecuteBlock(block);
        }

        public void CloseActiveMenu()
        {
            var menu = MenuDialog.ActiveMenuDialog;
            if (menu != null && menu.IsActive())
            {
                menu.Clear();
                menu.SetActive(false);
            }
        }

        private void ApplyChineseFont(Component root)
        {
            if (mFont == null)
            {
                return;
            }

            foreach (var text in root.GetComponentsInChildren<Text>(true))
            {
                if (text != null)
                {
                    text.font = mFont;
                }
            }
        }
    }
}
