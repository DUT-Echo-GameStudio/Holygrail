using QFramework;
using UnityEngine;

namespace Holygrail
{
    public partial class InteractComponent : ViewController
    {
        public LayerMask InteractableLayers = 1 << 7;
        public KeyCode InteractKey = KeyCode.E;

        private readonly Collider[] mColliders = new Collider[16];
        private CharacterController mController;
        private IStoryModel mStory;
        private IInteractable mTarget;
        private string mLastPrompt = "";
        private string mLastId = "";

        private void OnEnable()
        {
            mController = GetComponent<CharacterController>();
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
            var center = mController != null
                ? mController.transform.TransformPoint(mController.center)
                : transform.position;
            int count = Physics.OverlapSphereNonAlloc(
                center,
                0.04f,
                mColliders,
                InteractableLayers,
                QueryTriggerInteraction.Collide);

            IInteractable nearest = null;
            float nearestDistance = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                var collider = mColliders[i];
                if (!collider.TryGetComponent<InteractArea>(out var area) || !area.TryGetTarget(center, out var interactable))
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
