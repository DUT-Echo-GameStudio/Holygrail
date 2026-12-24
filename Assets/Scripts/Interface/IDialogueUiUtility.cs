using Fungus;
using QFramework;
using UnityEngine;

namespace Holygrail
{
    public interface IDialogueUiUtility : IUtility
    {
        void Prepare(Font font);
        bool ExecuteBlock(Flowchart flowchart, string blockName);
        void CloseActiveMenu();
    }
}
