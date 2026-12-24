using UnityEngine;

namespace Holygrail
{
    public partial class CameraController : QFramework.IController
    {
        public Holygrail.Player Player;

        QFramework.IArchitecture QFramework.IBelongToArchitecture.GetArchitecture() => Holygrail.Global.Interface;
    }
}
