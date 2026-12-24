using QFramework;
using UnityEngine;

namespace Holygrail
{
    public class PlayerModel : AbstractModel, IPlayerModel
    {
        public BindableProperty<Vector2> MoveInput { get; } = new BindableProperty<Vector2>(Vector2.zero);
        public BindableProperty<bool> SprintHeld { get; } = new BindableProperty<bool>(false);
        public BindableProperty<bool> JumpRequested { get; } = new BindableProperty<bool>(false);

        protected override void OnInit()
        {
        }
    }
}
