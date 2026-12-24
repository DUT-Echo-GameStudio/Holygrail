using QFramework;
using UnityEngine;

namespace Holygrail
{
    public class NpcInteractable : MonoBehaviour, IInteractable
    {
        public string NpcId = "orange";
        public string DisplayName = "阿橙";
        public string RoleText = "橙 · 维护员";
        public Color LabelColor = Color.white;
        public string PromptFormat = "[E] 与{0}交谈";
        public float LabelHeight = 2.9f;

        public Transform Transform => transform;
        public string Id => NpcId;
        string IInteractable.DisplayName => DisplayName;

        public string GetPrompt()
        {
            if (NpcId == "beacon" &&
                !Global.Interface.GetSystem<IStoryRuleSystem>().CanAccessFinale)
            {
                return "[E] 查看回响（还缺少信息）";
            }

            return string.Format(PromptFormat, DisplayName);
        }

        public void Interact()
        {
            if (Global.Interface.GetModel<IStoryModel>().IsDialogueActive.Value)
            {
                return;
            }

            string block = Global.Interface.GetSystem<IStoryRuleSystem>().ResolveDialogueBlock(NpcId);
            Global.Interface.SendCommand(new StartDialogueCommand(NpcId, DisplayName, block));
        }
    }
}
