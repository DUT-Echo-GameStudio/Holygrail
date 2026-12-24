using UnityEngine;

namespace Holygrail
{
    public partial class Player : QFramework.IController
    {
        public UnityEngine.CharacterController Controller;
        public UnityEngine.Animator AnimatorComponent;

        QFramework.IArchitecture QFramework.IBelongToArchitecture.GetArchitecture() => Holygrail.Global.Interface;
    }
}
