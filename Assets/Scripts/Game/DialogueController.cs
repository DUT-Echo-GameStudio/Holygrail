using QFramework;
using UnityEngine;

namespace Holygrail
{
    public partial class DialogueController : ViewController
    {
        private IStoryModel mStory;
        private IDialogueUiUtility mDialogueUi;

        private void Start()
        {
            mStory = this.GetModel<IStoryModel>();
            mDialogueUi = this.GetUtility<IDialogueUiUtility>();

            mDialogueUi.Prepare(DialogueFont);

            this.RegisterEvent<DialogueStartedEvent>(OnDialogueStarted)
                .UnRegisterWhenGameObjectDestroyed(gameObject);
            mStory.IsDialogueActive.Register(OnDialogueActiveChanged)
                .UnRegisterWhenGameObjectDestroyed(gameObject);
        }

        private void OnDialogueStarted(DialogueStartedEvent started)
        {
            if (!mDialogueUi.ExecuteBlock(Flowchart, started.BlockName))
            {
                this.SendCommand(new EndDialogueCommand("", "对话启动失败",
                    "Fungus Flowchart 中找不到 Block：" + started.BlockName, false));
            }
        }

        private void OnDialogueActiveChanged(bool active)
        {
            if (!active)
            {
                mDialogueUi.CloseActiveMenu();
            }
        }
    }
}
