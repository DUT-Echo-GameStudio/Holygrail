using QFramework;

namespace Holygrail
{
    public class RequestJumpCommand : AbstractCommand
    {
        protected override void OnExecute()
        {
            this.GetModel<IPlayerModel>().JumpRequested.Value = true;
        }
    }
}
