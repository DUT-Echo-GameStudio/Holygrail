using QFramework;
using UnityEngine;

namespace Holygrail
{
    public class SetMoveInputCommand : AbstractCommand
    {
        private readonly Vector2 mInput;
        private readonly bool mSprint;

        public SetMoveInputCommand(Vector2 input, bool sprint)
        {
            mInput = input;
            mSprint = sprint;
        }

        protected override void OnExecute()
        {
            var player = this.GetModel<IPlayerModel>();
            player.MoveInput.Value = mInput;
            player.SprintHeld.Value = mSprint;
        }
    }
}
