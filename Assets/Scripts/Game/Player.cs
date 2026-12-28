using QFramework;
using UnityEngine;

namespace Holygrail
{
    public partial class Player : ViewController
    {
        public float MoveSpeed = 2.4f;
        public float SprintSpeed = 4.6f;
        [Range(0f, 0.3f)] public float RotationSmoothTime = 0.12f;
        public float SpeedChangeRate = 10f;

        public float JumpHeight = 1.1f;
        public float Gravity = -18f;
        public float JumpTimeout = 0.35f;
        public float FallTimeout = 0.15f;

        public bool Grounded = true;
        public float GroundedOffset = -0.14f;
        public float GroundedRadius = 0.28f;
        public LayerMask GroundLayers = 1;

        public AudioClip LandingAudioClip;
        public AudioClip[] FootstepAudioClips;
        [Range(0, 1)] public float FootstepAudioVolume = 0.5f;

        [SerializeField] private Transform mRondineModel;
        [SerializeField] private Avatar mRondineAvatar;
        [SerializeField] private Transform mRobotModel;
        [SerializeField] private SkinnedMeshRenderer mRobotRenderer;
        [SerializeField] private Avatar mRobotAvatar;

        private PlayerCombat mCombat;
        public bool IsGroundMoving { get; private set; }
        private IPlayerModel mPlayerModel;
        private IStoryModel mStoryModel;

        private float mSpeed;
        private float mAnimationBlend;
        private float mVerticalVelocity;
        private float mRotationVelocity;
        private float mJumpTimeoutDelta;
        private float mFallTimeoutDelta;

        private int mAnimIdSpeed;
        private int mAnimIdGrounded;
        private int mAnimIdJump;
        private int mAnimIdFreeFall;
        private int mAnimIdMotionSpeed;

        private float TerminalVelocity => -53f;
        [EntityInfo("速度")]
        private float DebugSpeed => Controller == null ? 0f :
            new Vector2(Controller.velocity.x, Controller.velocity.z).magnitude;

        private void OnEnable()
        {
            if (Controller == null || AnimatorComponent == null)
            {
                Debug.LogError("[Player] CharacterController / Animator bind is missing.");
                enabled = false;
                return;
            }

            if (mRobotRenderer != null) mRobotRenderer.enabled = AnimatorComponent.avatar == mRobotAvatar;

            mCombat = GetComponent<PlayerCombat>();
            mPlayerModel = this.GetModel<IPlayerModel>();
            mStoryModel = this.GetModel<IStoryModel>();

            mAnimIdSpeed = Animator.StringToHash("Speed");
            mAnimIdGrounded = Animator.StringToHash("Grounded");
            mAnimIdJump = Animator.StringToHash("Jump");
            mAnimIdFreeFall = Animator.StringToHash("FreeFall");
            mAnimIdMotionSpeed = Animator.StringToHash("MotionSpeed");

            mJumpTimeoutDelta = JumpTimeout;
            mFallTimeoutDelta = FallTimeout;
        }

        private void Update()
        {
            bool dialogueActive = mStoryModel.IsDialogueActive.Value;

            bool movementLocked = dialogueActive || (mCombat != null && mCombat.MovementLocked);
            if (movementLocked)
            {
                this.SendCommand(new SetMoveInputCommand(Vector2.zero, false));
            }
            else
            {
                Vector2 input = new Vector2(
                    Input.GetAxisRaw("Horizontal"),
                    Input.GetAxisRaw("Vertical"));

                if (input.sqrMagnitude > 1f)
                {
                    input.Normalize();
                }

                bool sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                this.SendCommand(new SetMoveInputCommand(input, sprint && (mCombat == null || !mCombat.SprintLocked)));

                if (Input.GetKeyDown(KeyCode.Space))
                {
                    this.SendCommand<RequestJumpCommand>();
                }
            }

            GroundedCheck();
            if (!dialogueActive && Cursor.lockState == CursorLockMode.Locked && Input.GetKeyDown(KeyCode.Q))
                TrySwitchCharacter();

            bool rootMotion = mCombat != null && mCombat.UsesAttackRootMotion;
            if (rootMotion && mCombat.UsesSmashLift) mVerticalVelocity = 0f;
            else JumpAndGravity(movementLocked || (mCombat != null && mCombat.JumpLocked));
            Move(movementLocked);
            Vector3 velocity = Controller.velocity;
            IsGroundMoving = !movementLocked && mVerticalVelocity <= 0f && Controller.isGrounded &&
                mSpeed > 0.01f && velocity.x * velocity.x + velocity.z * velocity.z > 0.01f;
        }

        internal bool TrySwitchCharacter()
        {
            if (!Grounded || mVerticalVelocity > 0f || mStoryModel.IsDialogueActive.Value ||
                mCombat != null && !mCombat.CanSwitchCharacter ||
                !mRondineModel || !mRobotModel || !mRondineAvatar || !mRobotAvatar)
                return false;

            bool useRobot = AnimatorComponent.avatar == mRondineAvatar;
            var nextAvatar = useRobot ? mRobotAvatar : mRondineAvatar;
            if (!nextAvatar.isValid || !nextAvatar.isHuman) return false;

            var state = AnimatorComponent.GetCurrentAnimatorStateInfo(0);
            mRondineModel.gameObject.SetActive(!useRobot);
            mRobotModel.gameObject.SetActive(useRobot);
            if (mRobotRenderer != null) mRobotRenderer.enabled = useRobot;
            AnimatorComponent.avatar = nextAvatar;
            AnimatorComponent.Rebind();
            AnimatorComponent.SetFloat(mAnimIdSpeed, mAnimationBlend);
            AnimatorComponent.SetFloat(mAnimIdMotionSpeed, Mathf.Max(mPlayerModel.MoveInput.Value.magnitude, 0.01f));
            AnimatorComponent.SetBool(mAnimIdGrounded, true);
            AnimatorComponent.SetLayerWeight(1, 0f);
            int locomotion = Animator.StringToHash("Base Layer.Idle Walk Run Blend");
            AnimatorComponent.Play(locomotion, 0, state.fullPathHash == locomotion ? state.normalizedTime : 0f);
            AnimatorComponent.Update(0f);
            mCombat?.RefreshAvatarBones();
            return true;
        }

        private void OnDisable() => IsGroundMoving = false;

        private void OnAnimatorMove()
        {
            if (mCombat != null && mCombat.UsesAttackRootMotion && Controller.enabled)
            {
                var displacement = AnimatorComponent.deltaPosition;
                if (!mCombat.UsesSmashLift) displacement.y = mVerticalVelocity * Time.deltaTime;
                else if (displacement.y > 0f) mCombat.CaptureSmashTargets();
                Controller.Move(displacement);
                mCombat.UpdateSmashLift();
            }
            if (mCombat != null && mCombat.UsesPunchRotation)
                transform.rotation *= Quaternion.Euler(0f, AnimatorComponent.deltaRotation.eulerAngles.y, 0f);
        }

        private void OnAnimatorIK(int layerIndex) => mCombat?.ApplyAttackIK(layerIndex);

        private void GroundedCheck()
        {
            Vector3 spherePosition = new Vector3(
                transform.position.x,
                transform.position.y - GroundedOffset,
                transform.position.z);

            Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers,
                QueryTriggerInteraction.Ignore);
            AnimatorComponent.SetBool(mAnimIdGrounded, Grounded);
        }

        private void JumpAndGravity(bool dialogueActive)
        {
            if (Grounded)
            {
                mFallTimeoutDelta = FallTimeout;
                AnimatorComponent.SetBool(mAnimIdJump, false);
                AnimatorComponent.SetBool(mAnimIdFreeFall, false);

                if (mVerticalVelocity < 0f)
                {
                    mVerticalVelocity = -2f;
                }

                if (mPlayerModel.JumpRequested.Value)
                {
                    if (!dialogueActive && mJumpTimeoutDelta <= 0f)
                    {
                        mVerticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
                        AnimatorComponent.SetBool(mAnimIdJump, true);
                    }

                    this.SendCommand<ConsumeJumpRequestCommand>();
                }

                if (mJumpTimeoutDelta >= 0f)
                {
                    mJumpTimeoutDelta -= Time.deltaTime;
                }
            }
            else
            {
                mJumpTimeoutDelta = JumpTimeout;

                if (mFallTimeoutDelta >= 0f)
                {
                    mFallTimeoutDelta -= Time.deltaTime;
                }
                else
                {
                    AnimatorComponent.SetBool(mAnimIdFreeFall, true);
                }

                if (mPlayerModel.JumpRequested.Value)
                {
                    this.SendCommand<ConsumeJumpRequestCommand>();
                }
            }

            if (mVerticalVelocity > TerminalVelocity)
            {
                mVerticalVelocity += Gravity * Time.deltaTime;
            }
        }

        private void Move(bool movementLocked)
        {
            Vector2 moveInput = movementLocked ? Vector2.zero : mPlayerModel.MoveInput.Value;
            Vector3 inputDirection = new Vector3(moveInput.x, 0f, moveInput.y);
            float inputMagnitude = Mathf.Clamp01(inputDirection.magnitude);

            float targetSpeed = 0f;
            if (inputMagnitude > 0.01f)
            {
                targetSpeed = (mPlayerModel.SprintHeld.Value ? SprintSpeed : MoveSpeed) * inputMagnitude;
            }

            float currentHorizontalSpeed =
                new Vector3(Controller.velocity.x, 0f, Controller.velocity.z).magnitude;
            const float speedOffset = 0.1f;

            if (movementLocked)
            {
                mSpeed = 0f;
            }
            else if (currentHorizontalSpeed < targetSpeed - speedOffset ||
                currentHorizontalSpeed > targetSpeed + speedOffset)
            {
                mSpeed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed, Time.deltaTime * SpeedChangeRate);
                mSpeed = Mathf.Round(mSpeed * 1000f) / 1000f;
            }
            else
            {
                mSpeed = targetSpeed;
            }

            if (mCombat != null && mCombat.SprintLocked)
            {
                mSpeed = Mathf.Min(mSpeed, MoveSpeed);
                mAnimationBlend = Mathf.Min(mAnimationBlend, MoveSpeed);
            }
            mAnimationBlend = Mathf.Lerp(mAnimationBlend, targetSpeed, Time.deltaTime * SpeedChangeRate);
            if (mAnimationBlend < 0.01f)
            {
                mAnimationBlend = 0f;
            }

            Vector3 normalizedInput = inputDirection.normalized;
            float targetRotation = transform.eulerAngles.y;

            if (inputMagnitude > 0.01f)
            {
                Camera mainCamera = Camera.main;
                float cameraYaw = mainCamera != null ? mainCamera.transform.eulerAngles.y : 0f;
                targetRotation = Mathf.Atan2(normalizedInput.x, normalizedInput.z) * Mathf.Rad2Deg + cameraYaw;

                float rotation = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetRotation,
                    ref mRotationVelocity, RotationSmoothTime);
                if (mCombat == null || !mCombat.Punching)
                    transform.rotation = Quaternion.Euler(0f, rotation, 0f);
            }

            Vector3 moveDirection = Quaternion.Euler(0f, targetRotation, 0f) * Vector3.forward;
            if (mCombat == null || !mCombat.UsesAttackRootMotion)
            {
                Controller.Move(moveDirection.normalized * (mSpeed * Time.deltaTime) +
                                new Vector3(0f, mVerticalVelocity, 0f) * Time.deltaTime);
            }

            AnimatorComponent.SetFloat(mAnimIdSpeed, mAnimationBlend);
            AnimatorComponent.SetFloat(mAnimIdMotionSpeed, Mathf.Max(inputMagnitude, 0.01f));
        }

        private void OnFootstep(AnimationEvent animationEvent)
        {
            if (FootstepAudioClips == null || FootstepAudioClips.Length == 0)
            {
                return;
            }

            if (animationEvent.animatorClipInfo.weight > 0.5f)
            {
                var clip = FootstepAudioClips[Random.Range(0, FootstepAudioClips.Length)];
                if (clip != null)
                {
                    AudioSource.PlayClipAtPoint(clip, transform.TransformPoint(Controller.center), FootstepAudioVolume);
                }
            }
        }

        private void OnLand(AnimationEvent animationEvent)
        {
            if (LandingAudioClip != null)
            {
                AudioSource.PlayClipAtPoint(LandingAudioClip, transform.TransformPoint(Controller.center), FootstepAudioVolume);
            }
        }
    }
}
