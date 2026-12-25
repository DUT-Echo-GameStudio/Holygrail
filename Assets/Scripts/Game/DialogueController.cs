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
            this.RegisterEvent<DialogueFinishedEvent>(OnDialogueFinished)
                .UnRegisterWhenGameObjectDestroyed(gameObject);
            mStory.IsDialogueActive.Register(OnDialogueActiveChanged)
                .UnRegisterWhenGameObjectDestroyed(gameObject);
        }

        private void OnDialogueStarted(DialogueStartedEvent started)
        {
            if (!mDialogueUi.ExecuteBlock(Flowchart, started.BlockName))
            {
                this.SendCommand(new EndDialogueCommand("", "对话启动失败",
                    "Fungus Flowchart 无法启动 Block：" + started.BlockName, false,
                    started.SessionId, DialogueResult.Failed));
            }
        }

        private void OnDialogueFinished(DialogueFinishedEvent finished)
        {
            if (finished.Result != DialogueResult.Cancelled)
            {
                return;
            }

            Flowchart.StopAllBlocks();
            var say = Fungus.SayDialog.ActiveSayDialog;
            if (say != null)
            {
                // Writer 要继续运行一帧，才能清除等待输入与打字状态。
                say.Stop();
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
