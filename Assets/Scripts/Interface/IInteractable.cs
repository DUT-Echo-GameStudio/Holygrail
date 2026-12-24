using UnityEngine;

namespace Holygrail
{
    /// <summary>
    /// 可交互对象只需要实现这个接口，交互检测组件不关心它具体是谁。
    /// </summary>
    public interface IInteractable
    {
        Transform Transform { get; }
        string Id { get; }
        string DisplayName { get; }
        string GetPrompt();
        void Interact();
    }
}
