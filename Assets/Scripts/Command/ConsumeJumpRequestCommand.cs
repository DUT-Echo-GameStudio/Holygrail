using QFramework;

namespace Holygrail
{
    public class ConsumeJumpRequestCommand : AbstractCommand
    {
        protected override void OnExecute()
        {
            this.GetModel<IPlayerModel>().JumpRequested.Value = false;
        }
    }
}
