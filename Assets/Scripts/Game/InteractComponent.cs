using QFramework;
using UnityEngine;

namespace Holygrail
{
    public partial class InteractComponent : ViewController
    {
        public float InteractionRadius = 2.8f;
        public float MaxHeightDifference = 0.8f;
        public LayerMask InteractableLayers = 1 << 7;
        public KeyCode InteractKey = KeyCode.E;

        private readonly Collider[] mColliders = new Collider[8];
        private IStoryModel mStory;
        private IInteractable mTarget;
        private string mLastPrompt = "";
        private string mLastId = "";

        private void Start()
        {
            mStory = this.GetModel<IStoryModel>();
        }

        private void Update()
        {
            if (mStory.IsDialogueActive.Value || mStory.StoryCompleted.Value)
            {
                ClearPrompt();
                return;
            }

            FindNearest();

            if (mTarget == null)
            {
                ClearPrompt();
                return;
            }

            string prompt = mTarget.GetPrompt();
            if (mTarget.Id != mLastId || prompt != mLastPrompt)
            {
                mLastId = mTarget.Id;
                mLastPrompt = prompt;
                this.SendCommand(new SetNearbyNpcCommand(mTarget.Id, mTarget.DisplayName, prompt));
            }

            if (Input.GetKeyDown(InteractKey))
            {
                mTarget.Interact();
            }
        }

        private void FindNearest()
        {
            int count = Physics.OverlapSphereNonAlloc(
                transform.position + Vector3.up * 0.8f,
                InteractionRadius,
                mColliders,
                InteractableLayers,
                QueryTriggerInteraction.Collide);

            IInteractable nearest = null;
            float nearestDistance = float.MaxValue;
            float playerBaseY = transform.position.y;

            for (int i = 0; i < count; i++)
            {
                var collider = mColliders[i];
                var interactable = collider.GetComponentInParent<IInteractable>();
                if (interactable == null)
                {
                    continue;
                }

                // 用目标碰撞体的底部和玩家脚底比较，而不是用角色中心点。
                // 这样玩家上到楼梯/二层后，不会隔着高度和下面的人物互动。
                if (Mathf.Abs(playerBaseY - collider.bounds.min.y) > MaxHeightDifference)
                {
                    continue;
                }

                Vector3 delta = interactable.Transform.position - transform.position;
                delta.y = 0f;
                float distance = delta.sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearest = interactable;
                    nearestDistance = distance;
                }
            }

            mTarget = nearest;
        }

        private void ClearPrompt()
        {
            mTarget = null;
            if (mLastId != "" || mLastPrompt != "")
            {
                mLastId = "";
                mLastPrompt = "";
                this.SendCommand(new SetNearbyNpcCommand("", "", ""));
            }
        }
    }
}
