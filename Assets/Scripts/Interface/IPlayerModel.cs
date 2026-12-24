using QFramework;
using UnityEngine;

namespace Holygrail
{
    public interface IPlayerModel : IModel
    {
        BindableProperty<Vector2> MoveInput { get; }
        BindableProperty<bool> SprintHeld { get; }
        BindableProperty<bool> JumpRequested { get; }
    }
}
