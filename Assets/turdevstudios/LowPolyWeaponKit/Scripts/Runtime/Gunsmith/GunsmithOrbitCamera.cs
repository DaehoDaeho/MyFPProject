using UnityEngine;
using UnityEngine.EventSystems;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>Orbit / zoom camera for the gunsmith stage: drag to rotate, scroll to zoom, smooth focus on a point.</summary>
    [RequireComponent(typeof(Camera))]
    public class GunsmithOrbitCamera : MonoBehaviour
    {
        public float rotateSpeed = 0.25f;
        public float zoomSpeed = 0.15f;
        public Vector2 pitchLimits = new Vector2(-35f, 60f);
        public float smoothTime = 0.25f;
        [Tooltip("Slow turntable rotation while the user is idle (degrees/second).")]
        public float idleSpin = 4f;
        /// <summary>Seconds without input before the idle spin starts.</summary>
        public float idleDelay = 6f;

        /// <summary>The camera on this GameObject.</summary>
        public Camera Camera { get; private set; }

        Vector3 pivot, pivotTarget, pivotVelocity;
        float yaw = -125f, pitch = 12f, yawTarget = -125f, pitchTarget = 12f;
        float distance = 1f, distanceTarget = 1f, distanceVelocity;
        float minDistance = 0.2f, maxDistance = 3f;
        float lastInputTime;
        bool dragging;

        void Awake()
        {
            Camera = GetComponent<Camera>();
            lastInputTime = Time.unscaledTime;
        }

        /// <summary>Frame the whole weapon; distance limits scale with its size.</summary>
        public void Frame(Bounds bounds, bool instant = false)
        {
            float size = bounds.extents.magnitude;
            float fit = size / Mathf.Sin(Camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            minDistance = size * 0.45f;
            maxDistance = fit * 1.8f;
            Focus(bounds.center, fit * 1.05f, instant);
        }

        /// <summary>Smoothly moves the orbit center to <paramref name="point"/> at distance <paramref name="dist"/>.</summary>
        public void Focus(Vector3 point, float dist, bool instant = false)
        {
            pivotTarget = point;
            distanceTarget = Mathf.Clamp(dist, minDistance, maxDistance);
            if (instant)
            {
                pivot = pivotTarget;
                distance = distanceTarget;
                Apply();
            }
        }

        /// <summary>Sets the target yaw / pitch in degrees (pitch is clamped to <see cref="pitchLimits"/>).</summary>
        public void SetAngles(float newYaw, float newPitch)
        {
            yawTarget = newYaw;
            pitchTarget = Mathf.Clamp(newPitch, pitchLimits.x, pitchLimits.y);
        }

        void LateUpdate()
        {
            HandleInput();
            if (Time.unscaledTime - lastInputTime > idleDelay) yawTarget += idleSpin * Time.unscaledDeltaTime;

            float t = 1f - Mathf.Exp(-Time.unscaledDeltaTime / Mathf.Max(0.01f, smoothTime) * 3f);
            yaw = Mathf.LerpAngle(yaw, yawTarget, t);
            pitch = Mathf.Lerp(pitch, pitchTarget, t);
            pivot = Vector3.SmoothDamp(pivot, pivotTarget, ref pivotVelocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            distance = Mathf.SmoothDamp(distance, distanceTarget, ref distanceVelocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            Apply();
        }

        void Apply()
        {
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(pivot - rot * Vector3.forward * distance, rot);
        }

        void HandleInput()
        {
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if ((Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) && !overUI) dragging = true;
            if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1)) dragging = false;

            if (dragging)
            {
                var d = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
                if (d.sqrMagnitude > 0f)
                {
                    yawTarget += d.x * rotateSpeed * 20f;
                    pitchTarget = Mathf.Clamp(pitchTarget - d.y * rotateSpeed * 20f, pitchLimits.x, pitchLimits.y);
                    lastInputTime = Time.unscaledTime;
                }
            }

            float scroll = Input.mouseScrollDelta.y;
            if (!overUI && Mathf.Abs(scroll) > 0.01f)
            {
                distanceTarget = Mathf.Clamp(distanceTarget * (1f - scroll * zoomSpeed), minDistance, maxDistance);
                lastInputTime = Time.unscaledTime;
            }
        }

        /// <summary>Resets the idle timer (stops the turntable spin for a while).</summary>
        public void NotifyInteraction() => lastInputTime = Time.unscaledTime;
    }
}
