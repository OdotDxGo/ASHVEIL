using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    [RequireComponent(typeof(CharacterController), typeof(Stamina))]
    public sealed class AssassinMovement : MonoBehaviour
    {
        [SerializeField] private MovementTuning tuning;
        [SerializeField] private Camera view;
        [SerializeField] private float resetBelow = -10f;
        [SerializeField, Range(0f, .06f)] private float stepBobAmount = .022f;

        private CharacterController motor;
        private Stamina stamina;
        private AssassinSurvival survival;
        private AssassinCombat combat;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private Vector3 horizontalVelocity;
        private Vector3 dashDirection;
        private float verticalSpeed;
        private float pitch;
        private float dashRemaining;
        private float invulnerableUntil;
        private float normalFieldOfView;
        private Vector3 standingCenter;
        private Vector3 standingCamera;
        private Vector3 stanceCamera;
        private float stepPhase;
        private Vector3 stepOffset;
        private float standingHeight;
        private float slideRemaining;
        private float slideInitialSpeed;
        private Vector3 slideDirection;
        private bool slamming;
        private bool jumped;
        private float reboundUntil;
        private bool reboundQueued;
        private int slamInputFrame = -1;
        public bool SlamConsumedClick => slamInputFrame == Time.frameCount;
        private bool hasFocus = true;

        public bool IsDashing => dashRemaining > 0f;
        public float DashFraction => Mathf.Clamp01(dashRemaining/Mathf.Max(.01f,tuning.dashDuration));
        public float DashCost => tuning.dashCost;
        public bool IsInvulnerable => Time.time < invulnerableUntil;
        public bool IsSlamming => slamming;
        public bool IsSliding => slideRemaining > 0f;
        public Vector3 CameraBasePosition { get; private set; }
        public Vector3 LastSlamPosition { get; private set; }
        public float LastSlamTime { get; private set; } = float.NegativeInfinity;
        public float LastPlateBounceTime { get; private set; } = float.NegativeInfinity;

        public void Configure(MovementTuning movementTuning, Camera playerView)
        {
            tuning = movementTuning;
            view = playerView;
        }

        private void Awake()
        {
            motor = GetComponent<CharacterController>();
            stamina = GetComponent<Stamina>();
            survival = GetComponent<AssassinSurvival>();
            combat = GetComponent<AssassinCombat>();
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            normalFieldOfView = view.fieldOfView;
            standingHeight = motor.height;
            standingCenter = motor.center;
            standingCamera = stanceCamera = CameraBasePosition = view.transform.localPosition;
        }

        private void OnApplicationFocus(bool focused)
        {
            hasFocus = focused;
            if (!focused)
            {
                LockCursor(false);
                ClearStepBob();
            }
        }

        private void OnDisable() => LockCursor(false);

        private void Update()
        {
            if (GameJamPolish.For(this)?.Opening == true) return;
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;

            bool playerTimeStopped=GameJamPolish.For(this)?.PlayerTimeStopActive==true;
            if (!hasFocus || survival?.ResolvingDeath == true || combat?.Boss?.Executing == true || (Time.timeScale <= 0f && !playerTimeStopped))
                return;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !GetComponent<AshOverlay>())
            {
                LockCursor(false);
                ClearStepBob();
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
                    return;
                LockCursor(true);
            }

            if (transform.position.y < resetBelow || (keyboard?.rKey.wasPressedThisFrame == true && survival == null))
            {
                if (survival != null)
                    survival.BeginFatal(fromFall: true);
                else
                    Respawn(spawnPosition, spawnRotation);
                return;
            }

            if (mouse != null)
                Look(mouse.delta.ReadValue());

            Move(keyboard, playerTimeStopped ? Time.unscaledDeltaTime : Time.deltaTime);
            if (motor.isGrounded)
                survival?.RecordGround(transform.position);
        }

        private void Look(Vector2 delta)
        {
            float sensitivity=tuning.lookSensitivity*GameSettings.MouseSensitivity;
            transform.Rotate(Vector3.up, delta.x * sensitivity);
            pitch = Mathf.Clamp(pitch - delta.y * sensitivity, -86f, 86f);
            view.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void Move(Keyboard keyboard, float dt)
        {
            Vector3 before = transform.position;
            bool grounded = motor.isGrounded;
            if (grounded)
            {
                if (verticalSpeed <= 0f) jumped = false;
            }
            if (slamming && keyboard?.spaceKey.wasPressedThisFrame == true) reboundQueued=true;
            Vector2 input = ReadMovement(keyboard);
            Vector3 wish = transform.right * input.x + transform.forward * input.y;

            if (grounded && verticalSpeed < 0f)
                verticalSpeed = -2f;

            if (keyboard != null && !slamming && dashRemaining <= 0f)
                ReadActions(keyboard, wish, grounded);
            if (!slamming && !grounded && jumped && dashRemaining <= 0f &&
                Mouse.current?.leftButton.wasPressedThisFrame == true && combat?.UsesHammer == true)
            {
                slamInputFrame=Time.frameCount;
                TryStartSlam();
            }

            float dashStep = Mathf.Min(dashRemaining, dt);
            if (dashStep > 0f)
            {
                motor.Move(dashDirection * (tuning.dashSpeed * dashStep));
                dashRemaining -= dashStep;
                horizontalVelocity = dashDirection * tuning.sprintSpeed;
                verticalSpeed = grounded ? -2f : 0f;
            }

            float normalStep = dt - dashStep;
            if (normalStep > 0f)
                MoveNormally(keyboard, wish, grounded, normalStep);

            UpdateStance(dt);
            Vector3 travel = Vector3.ProjectOnPlane(transform.position - before, Vector3.up);
            UpdateStepBob(travel.magnitude, dt, motor.isGrounded && dashStep <= 0f && !IsSliding
                && !IsSlamming && wish.sqrMagnitude > .01f);

            stamina.Recover();

            float desiredFov = normalFieldOfView + (IsInvulnerable ? 10f : 0f);
            view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, desiredFov, 90f * dt);
        }

        private void ReadActions(Keyboard keyboard, Vector3 wish, bool grounded)
        {
            if (keyboard.qKey.wasPressedThisFrame && TryStartDash(wish))
                return;

            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                if (grounded && CanStand())
                {
                    slideRemaining = 0f;
                    StartGroundJump();
                    return;
                }
            }

            bool slidePressed = keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.cKey.wasPressedThisFrame;
            if (grounded && !IsSliding && slidePressed
                && horizontalVelocity.magnitude >= tuning.walkSpeed * 0.65f && stamina.TrySpend(tuning.slideCost))
            {
                slideDirection = horizontalVelocity.normalized;
                slideInitialSpeed = Mathf.Min(tuning.slideSpeed, horizontalVelocity.magnitude * 1.5f);
                slideRemaining = tuning.slideDuration;
                return;
            }

            if (!grounded && keyboard.leftCtrlKey.wasPressedThisFrame && combat?.UsesHammer != true)
                TryStartSlam();
        }

        private void StartGroundJump()
        {
            GameJamPolish.For(this)?.JumpSound();
            verticalSpeed=Mathf.Sqrt(2f*tuning.gravity*(Time.time<reboundUntil?tuning.jumpHeight*3.15f:tuning.jumpHeight));
            jumped=true;
            reboundUntil=0;
            motor.Move(Vector3.up*.025f);
        }

        private bool TryStartSlam()
        {
            if (!stamina.TrySpend(tuning.slamCost)) return false;
            slamming=true;
            jumped=false;
            slideRemaining=0;
            horizontalVelocity=Vector3.zero;
            verticalSpeed=-tuning.slamSpeed;
            reboundQueued=false;
            slamInputFrame=Time.frameCount;
            combat?.BeginSlam();
            return true;
        }

        private bool TryStartDash(Vector3 wish)
        {
            if (!stamina.TrySpend(tuning.dashCost))
                return false;

            slideRemaining = 0f;
            dashDirection = wish.sqrMagnitude > 0.01f ? wish.normalized : transform.forward;
            dashRemaining = tuning.dashDuration;
            invulnerableUntil = Time.time + tuning.dashDuration;
            GameJamPolish.For(this)?.DashSound();
            return true;
        }

        private void MoveNormally(Keyboard keyboard, Vector3 wish, bool grounded, float dt)
        {
            if (IsSliding && grounded)
            {
                float speed = Mathf.Lerp(slideInitialSpeed * 0.45f, slideInitialSpeed, slideRemaining / tuning.slideDuration);
                horizontalVelocity = slideDirection * speed;
                slideRemaining = Mathf.Max(0f, slideRemaining - dt);
                verticalSpeed -= tuning.gravity * dt;
            }
            else if (!slamming)
            {
                slideRemaining = 0f;
                bool sprinting = grounded && motor.height >= standingHeight && wish.sqrMagnitude > 0f && keyboard != null
                    && keyboard.leftShiftKey.isPressed && !stamina.IsExhausted;
                if (sprinting)
                    stamina.SprintFor(dt);

                float speed = sprinting ? tuning.sprintSpeed : tuning.walkSpeed;
                float acceleration = grounded ? tuning.groundAcceleration : tuning.airAcceleration;
                    horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, wish * speed, acceleration * dt);
                verticalSpeed -= tuning.gravity * dt;
            }

            CollisionFlags contact = motor.Move((horizontalVelocity + Vector3.up * verticalSpeed) * dt);
            if ((contact & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
                verticalSpeed = 0f;
            if ((contact & CollisionFlags.Below) != 0 && verticalSpeed <= 0f)
            {
                bool bounce=AbyssTrial.OnBounceDais(transform.position) && (!grounded || slamming || verticalSpeed<-3f);
                if (!grounded && verticalSpeed < -2.5f) GameJamPolish.For(this)?.LandSound();
                verticalSpeed = -2f;
                if (slamming)
                {
                    LastSlamTime=Time.time;
                    LastSlamPosition=transform.position;
                    reboundUntil=Time.time+.23f;
                    slamming=false;
                    combat?.LandSlam(transform.position);
                    if (!bounce && (reboundQueued || keyboard?.spaceKey.isPressed==true))
                    {
                        verticalSpeed=Mathf.Sqrt(2f*tuning.gravity*tuning.jumpHeight*3.15f);
                        reboundUntil=0;
                        jumped=true;
                        motor.Move(Vector3.up*.025f);
                    }
                    reboundQueued=false;
                }
                if(bounce)
                {
                    LastPlateBounceTime=Time.time;
                    verticalSpeed=Mathf.Sqrt(2f*tuning.gravity*AbyssTrial.BounceHeight);
                    reboundUntil=0f;jumped=true;
                    motor.Move(Vector3.up*.025f);
                    GameJamPolish.For(this)?.JumpSound();
                }
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (Mathf.Abs(hit.normal.y) > 0.2f)
                return;

            var wallNormal = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
            if (IsSliding && Vector3.Dot(slideDirection, wallNormal) < -0.6f)
                slideRemaining = 0f;
        }

        private bool CanStand()
        {
            float rise = standingHeight - motor.height;
            if (rise <= 0.001f)
                return true;

            float radius = motor.radius - motor.skinWidth;
            Vector3 top = transform.TransformPoint(motor.center) + Vector3.up * (motor.height * 0.5f - motor.radius);
            return !Physics.SphereCast(top, radius, Vector3.up, out _, rise, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void UpdateStance(float dt)
        {
            bool low = IsSliding || !CanStand();
            float height = low ? Mathf.Max(motor.radius * 2f, standingHeight * 0.56f) : standingHeight;
            float drop = standingHeight - height;
            if (!Mathf.Approximately(motor.height, height))
            {
                motor.height = height;
                motor.center = standingCenter - Vector3.up * (drop * 0.5f);
            }
            Vector3 desired = standingCamera - Vector3.up * drop;
            stanceCamera = Vector3.MoveTowards(stanceCamera, desired, 9f * dt);
        }

        private void UpdateStepBob(float distance, float dt, bool stepping)
        {
            float speed = dt > 0f ? distance / dt : 0f;
            Vector3 desired = Vector3.zero;
            if (stepping && speed > .10f && stepBobAmount > 0f)
            {
                stepPhase = Mathf.Repeat(stepPhase + distance * 1.9f, Mathf.PI * 2f);
                float amplitude = stepBobAmount * Mathf.Clamp(speed / tuning.walkSpeed, 0f, 1.30f);
                desired = new Vector3(Mathf.Sin(stepPhase) * amplitude * .55f, Mathf.Sin(2f * stepPhase) * amplitude, 0f);
            }

            stepOffset = Vector3.Lerp(stepOffset, desired, 1f - Mathf.Exp(-16f * dt));
            CameraBasePosition = stanceCamera + stepOffset;
            view.transform.localPosition = CameraBasePosition;
        }

        private void ClearStepBob()
        {
            stepPhase = 0f;
            stepOffset = Vector3.zero;
            CameraBasePosition = stanceCamera;
            if (view != null) view.transform.localPosition = CameraBasePosition;
        }

        public void Respawn(Vector3 position, Quaternion rotation, bool resetEncounter = true)
        {
            motor.enabled = false;
            motor.height = standingHeight;
            motor.center = standingCenter;
            transform.SetPositionAndRotation(position, rotation);
            motor.enabled = true;
            pitch = 0f;
            view.transform.localRotation = Quaternion.identity;
            view.fieldOfView = normalFieldOfView;
            stanceCamera = standingCamera;
            ClearStepBob();
            horizontalVelocity = Vector3.zero;
            verticalSpeed = 0f;
            dashRemaining = 0f;
            slideRemaining = 0f;
            slamming = false;
            jumped=false;
            reboundUntil=0;
            reboundQueued=false;
            slamInputFrame=-1;
            invulnerableUntil = 0f;
            LastSlamTime = float.NegativeInfinity;
            LastPlateBounceTime = float.NegativeInfinity;
            if (resetEncounter)
            {
                stamina.Refill();
                GetComponent<AssassinCombat>()?.ResetTraining();
            }
        }

        private static Vector2 ReadMovement(Keyboard keyboard)
        {
            if (keyboard == null)
                return Vector2.zero;

            float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            float y = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        }

        private static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
