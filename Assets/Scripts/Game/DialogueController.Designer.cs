using UnityEngine;

namespace Holygrail
{
    public partial class DialogueController : QFramework.IController
    {
        public Fungus.Flowchart Flowchart;
        public UnityEngine.Font DialogueFont;

        QFramework.IArchitecture QFramework.IBelongToArchitecture.GetArchitecture() => Holygrail.Global.Interface;
    }
}
