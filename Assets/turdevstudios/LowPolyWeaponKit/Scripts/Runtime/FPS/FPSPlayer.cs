using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>
    /// Minimal first-person controller for the demo range: mouse look, WASD, Shift sprint, Space jump, Q/E lean,
    /// recoil and camera shake. Replace it with your own controller by forwarding
    /// <see cref="AddRecoil"/> / <see cref="AddShake"/> calls from <see cref="WeaponManager"/>.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FPSPlayer : MonoBehaviour
    {
        [Tooltip("Found in children when empty.")]
        public Camera playerCamera;
        public float walkSpeed = 4.2f;
        public float sprintSpeed = 6.8f;
        public float jumpHeight = 1.0f;
        public float gravity = -18f;
        public float mouseSensitivity = 2.2f;
        [Tooltip("Scales move speed, e.g. from the weapon's Mobility stat.")]
        public float speedMultiplier = 1f;

        [HideInInspector] public float lookScale = 1f;      // set by WeaponAim (zoomed = slower)
        [HideInInspector] public float aimMoveScale = 1f;   // set by WeaponAim
        [HideInInspector] public bool allowSprint = true;   // set by WeaponAim

        /// <summary>False while a menu has the cursor (see <see cref="SetInputEnabled"/>).</summary>
        public bool InputEnabled { get; private set; } = true;
        /// <summary>True while there is movement input.</summary>
        public bool IsMoving { get; private set; }
        /// <summary>True while sprinting this frame.</summary>
        public bool IsSprinting { get; private set; }
        /// <summary>True while the sprint input is held (even if sprinting is blocked by aiming).</summary>
        public bool SprintHeld => InputEnabled && Input.GetKey(KeyCode.LeftShift) && Input.GetAxisRaw("Vertical") > 0f;

        [Tooltip("How fast the view returns after recoil, degrees per second (set per weapon by WeaponManager).")]
        public float recoilRecovery = 9f;
        [Tooltip("The view only starts returning this long after the last shot, so sustained fire really climbs.")]
        public float recoilRecoveryDelay = 0.13f;

        [Header("Camera shake (per shot)")]
        [Tooltip("Spring stiffness of the view punch.")]
        public float shakeStiffness = 220f;
        [Range(0.1f, 1.5f)] public float shakeDamping = 0.55f;
        public float shakeScale = 1f;

        [Header("Lean (hold)")]
        public KeyCode leanLeftKey = KeyCode.Q;
        public KeyCode leanRightKey = KeyCode.E;
        [Tooltip("Camera roll at full lean, degrees.")]
        public float leanAngle = 14f;
        [Tooltip("Sideways head travel at full lean, meters.")]
        public float leanDistance = 0.34f;
        [Tooltip("Seconds to reach full lean.")]
        public float leanTime = 0.18f;
        [Tooltip("Head radius used to stop the lean at walls.")]
        public float leanCollisionRadius = 0.16f;
        public LayerMask leanCollisionMask = ~0;
        [Range(0f, 1f)] public float leanMoveScale = 0.75f;

        /// <summary>Current lean, -1 full left .. 1 full right.</summary>
        public float Lean { get; private set; }

        CharacterController controller;
        float pitch, verticalVelocity, leanVelocity, lastRecoilTime = -10f;
        Vector2 recoil, recoilTarget, recoilVelocity;
        Vector3 cameraBase;
        Vector3 punch, punchVelocity;          // view punch, degrees (pitch, yaw, roll)
        Vector3 shakeOffset, shakeVelocity;    // positional jolt, meters

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
            cameraBase = playerCamera.transform.localPosition;
        }

        void UpdateLean()
        {
            float target = 0f;
            if (InputEnabled && !IsSprinting)
                target = (Input.GetKey(leanRightKey) ? 1f : 0f) - (Input.GetKey(leanLeftKey) ? 1f : 0f);

            // Stop short of walls: sweep the head sideways from the upright camera position.
            if (Mathf.Abs(target) > 0f)
            {
                var origin = transform.TransformPoint(cameraBase);
                var dir = transform.right * Mathf.Sign(target);
                if (Physics.SphereCast(origin, leanCollisionRadius, dir, out var hit, leanDistance, leanCollisionMask, QueryTriggerInteraction.Ignore))
                    target *= Mathf.Clamp01((hit.distance - 0.02f) / leanDistance);
            }
            Lean = Mathf.SmoothDamp(Lean, target, ref leanVelocity, leanTime * 0.5f);

            // The head swings around the hips: sideways travel plus a small drop.
            float a = Mathf.Abs(Lean);
            playerCamera.transform.localPosition = cameraBase + new Vector3(Lean * leanDistance, -0.05f * a * a, 0f);
        }

        void Start() => SetInputEnabled(true);

        /// <summary>Enables look/move input and locks the cursor, or disables both and frees the cursor for UI.</summary>
        public void SetInputEnabled(bool on)
        {
            InputEnabled = on;
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }

        /// <summary>Aim kick in degrees: moves the aim and only returns after firing stops.</summary>
        public void AddRecoil(float up, float side)
        {
            recoilTarget += new Vector2(side, up);
            lastRecoilTime = Time.time;
        }

        /// <summary>Visual-only jolt that springs back on its own: a sharp punch up with a random twist, plus a small shove.</summary>
        public void AddShake(float strength)
        {
            strength *= shakeScale;
            if (strength <= 0f) return;
            punchVelocity += new Vector3(-strength * 55f, Random.Range(-1f, 1f) * strength * 18f, Random.Range(-1f, 1f) * strength * 40f);
            shakeVelocity += new Vector3(Random.Range(-1f, 1f) * 0.12f, Random.Range(0.2f, 1f) * 0.1f, -0.35f) * strength;
        }

        static void Spring(ref Vector3 value, ref Vector3 velocity, float stiffness, float damping, float dt)
        {
            float c = 2f * Mathf.Sqrt(stiffness) * damping;
            velocity += (-stiffness * value - c * velocity) * dt;
            value += velocity * dt;
        }

        void Update()
        {
            if (InputEnabled)
            {
                float sens = mouseSensitivity * lookScale;
                transform.Rotate(0f, Input.GetAxisRaw("Mouse X") * sens, 0f);
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * sens, -85f, 85f);
            }

            // Recoil: the offset chases the target fast, the target recovers slowly; only the change is applied.
            if (Time.time - lastRecoilTime > recoilRecoveryDelay)
                recoilTarget = Vector2.MoveTowards(recoilTarget, Vector2.zero, recoilRecovery * Time.deltaTime);
            var previous = recoil;
            recoil = Vector2.SmoothDamp(recoil, recoilTarget, ref recoilVelocity, 0.04f);
            var applied = recoil - previous;
            transform.Rotate(0f, applied.x, 0f);
            pitch = Mathf.Clamp(pitch - applied.y, -85f, 85f);
            var input = InputEnabled ? new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")) : Vector2.zero;
            input = Vector2.ClampMagnitude(input, 1f);
            IsMoving = input.sqrMagnitude > 0.01f;
            bool leaning = InputEnabled && (Input.GetKey(leanLeftKey) || Input.GetKey(leanRightKey));
            IsSprinting = allowSprint && !leaning && InputEnabled && Input.GetKey(KeyCode.LeftShift) && input.y > 0;

            UpdateLean();
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            Spring(ref punch, ref punchVelocity, shakeStiffness, shakeDamping, dt);
            Spring(ref shakeOffset, ref shakeVelocity, shakeStiffness * 1.4f, shakeDamping, dt);
            playerCamera.transform.localPosition += shakeOffset;
            playerCamera.transform.localRotation = Quaternion.Euler(pitch + punch.x, punch.y, -Lean * leanAngle + punch.z);

            float leanScale = Mathf.Lerp(1f, leanMoveScale, Mathf.Abs(Lean));
            var move = (transform.right * input.x + transform.forward * input.y) * (IsSprinting ? sprintSpeed : walkSpeed) * speedMultiplier * aimMoveScale * leanScale;

            if (controller.isGrounded)
            {
                verticalVelocity = -2f;
                if (InputEnabled && Input.GetKeyDown(KeyCode.Space)) verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            verticalVelocity += gravity * Time.deltaTime;
            move.y = verticalVelocity;
            controller.Move(move * Time.deltaTime);
        }
    }
}
