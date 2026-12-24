namespace Holygrail
{
    public partial class InteractComponent : QFramework.IController
    {
        QFramework.IArchitecture QFramework.IBelongToArchitecture.GetArchitecture() => Holygrail.Global.Interface;
    }
}
