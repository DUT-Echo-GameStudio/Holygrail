// Generate Id:b1dc8408-46d9-4239-8b63-112b27cef856
using UnityEngine;

namespace Holygrail
{
	public partial class CameraController : QFramework.IController
	{
		public Holygrail.Player Player;
		
		QFramework.IArchitecture QFramework.IBelongToArchitecture.GetArchitecture()=>Holygrail.Global.Interface;
	}
}
