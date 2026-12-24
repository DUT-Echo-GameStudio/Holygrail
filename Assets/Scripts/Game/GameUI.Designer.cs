using UnityEngine;

namespace Holygrail
{
    public partial class GameUI : QFramework.IController
    {
        public UnityEngine.Font UIFont;

        QFramework.IArchitecture QFramework.IBelongToArchitecture.GetArchitecture() => Holygrail.Global.Interface;
    }
}
