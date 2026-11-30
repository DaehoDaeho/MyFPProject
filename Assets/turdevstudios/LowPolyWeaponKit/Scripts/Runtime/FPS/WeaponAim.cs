using System.Collections.Generic;
using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>
    /// Aim down sights. Lives on the pivot between the camera and the first-person weapon and moves that pivot
    /// so the active sight line (optic "Sight_Point", or the weapon's "Sight_Default") lands on the screen center,
    /// parallel to the view. The bore direction comes from the weapon's "Bore_Rear", "Bore_Up" and "Muzzle_Point".
    /// Also drives camera zoom, look sensitivity, move speed and the scope overlay. Created by <see cref="WeaponManager"/>.
    /// </summary>
    public class WeaponAim : MonoBehaviour
    {
        [Tooltip("Camera whose field of view is zoomed.")]
        public Camera targetCamera;
        public FPSPlayer player;
        [Tooltip("Subtle breathing sway while aimed, in degrees.")]
        public float aimSway = 0.08f;
        [Tooltip("Aimed move speed multiplier.")]
        public float aimMoveScale = 0.55f;

        /// <summary>Aim request (held RMB). Aiming still waits for reloads, draws etc. to finish.</summary>
        public bool WantsAim { get; set; }
        /// <summary>Eased blend from hip (0) to fully aimed (1).</summary>
        public float Weight { get; private set; }
        /// <summary>True when more than halfway aimed.</summary>
        public bool IsAiming => Weight > 0.5f;
        /// <summary>True while the full-screen scope overlay is shown (weapon hidden).</summary>
        public bool ScopeActive { get; private set; }
        /// <summary>Optic used for the current aim, or null for iron sights.</summary>
        public AttachmentDefinition ActiveOptic { get; private set; }
        /// <summary>Zoom factor of the current aim.</summary>
        public float Magnification { get; private set; } = 1f;

        FPSWeaponController weapon;
        float baseFov;
        float rawWeight;
        bool hasTarget, dirty = true;
        Vector3 targetPosition;
        Quaternion targetRotation = Quaternion.identity;
        float eyeRelief;
        bool overlayOptic;
        readonly List<Renderer> hiddenRenderers = new List<Renderer>();

        void Start()
        {
            if (targetCamera == null) targetCamera = GetComponentInParent<Camera>();
            if (player == null) player = GetComponentInParent<FPSPlayer>();
            baseFov = targetCamera != null ? targetCamera.fieldOfView : 60f;
        }

        /// <summary>0..1, how much the aimed weapon is currently kicked (also shakes the scope overlay).</summary>
        public float KickAmount => Mathf.Clamp01(kick);

        float kick, kickVelocity;

        /// <summary>Visual kick of the aimed weapon (the fire animation's root motion is aligned away while aimed).</summary>
        public void Kick(float degrees) => kick = Mathf.Min(kick + degrees * 0.45f, 1.5f);

        /// <summary>Switches to a new weapon and resets the aim to hip.</summary>
        public void SetWeapon(FPSWeaponController newWeapon)
        {
            if (weapon != null && weapon.Customizer != null) weapon.Customizer.Changed -= MarkDirty;
            SetWeaponHidden(false);
            weapon = newWeapon;
            if (weapon != null && weapon.Customizer != null) weapon.Customizer.Changed += MarkDirty;
            rawWeight = 0f;
            Weight = 0f;
            hasTarget = false;
            zoomMode = false;
            dirty = true;
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        void MarkDirty() => dirty = true;

        void OnDestroy()
        {
            if (weapon != null && weapon.Customizer != null) weapon.Customizer.Changed -= MarkDirty;
        }

        void LateUpdate()
        {
            var def = weapon != null && weapon.Customizer != null ? weapon.Customizer.Weapon : null;
            bool canAim = weapon != null && weapon.gameObject.activeInHierarchy && !weapon.IsHolstered && !weapon.IsBusy;
            bool desired = WantsAim && canAim && (def == null || def.allowAim);

            // Resolve which sight to use when aiming starts or the loadout changed...
            if (desired && (!hasTarget || dirty || rawWeight <= 0f)) hasTarget = ResolveSight(def);
            // ...then re-align every frame from the current animated pose. Fire / idle animations move the weapon
            // root, so a one-off sample would leave the reticle off-center after the first shot. The procedural
            // kick below replaces the animated recoil while aimed and always settles back on center.
            if (hasTarget && !zoomMode && (desired || rawWeight > 0f)) UpdateTarget();

            float aimTime = def != null ? Mathf.Max(0.05f, def.aimTime) : 0.2f;
            rawWeight = Mathf.MoveTowards(rawWeight, desired && hasTarget ? 1f : 0f, Time.deltaTime / aimTime);
            Weight = rawWeight * rawWeight * (3f - 2f * rawWeight);

            var pos = Vector3.Lerp(Vector3.zero, targetPosition, Weight);
            var rot = Quaternion.Slerp(Quaternion.identity, targetRotation, Weight);
            if (Weight > 0f && aimSway > 0f)
            {
                float t = Time.time;
                float moving = player != null && player.IsMoving ? 2.5f : 1f;
                var sway = new Vector3(Mathf.Sin(t * 1.1f) * 0.6f, Mathf.Sin(t * 0.7f + 1.3f), 0f) * aimSway * moving * Weight / Mathf.Max(1f, Magnification * 0.5f);
                rot = Quaternion.Euler(sway.y, sway.x, 0f) * rot;
            }
            kick = Mathf.SmoothDamp(kick, 0f, ref kickVelocity, 0.07f);
            if (kick > 0.0001f && !zoomMode)   // zoom stance keeps the animated per-gun recoil
            {
                // Back and muzzle up, scaled down for magnified optics so the sight picture stays usable.
                float k = kick * Weight / Mathf.Max(1f, Magnification * 0.6f);
                pos += new Vector3(0f, 0.002f, -0.018f) * k;
                rot = Quaternion.Euler(-2.2f * k, 0f, 0.6f * k) * rot;
            }
            transform.localPosition = pos;
            transform.localRotation = rot;

            if (targetCamera != null)
            {
                float zoomed = baseFov / Mathf.Max(1f, Magnification);
                targetCamera.fieldOfView = Mathf.Lerp(baseFov, zoomed, Weight);
            }
            if (player != null)
            {
                player.lookScale = targetCamera != null ? targetCamera.fieldOfView / baseFov : 1f;
                player.aimMoveScale = Mathf.Lerp(1f, aimMoveScale, Weight);
                player.allowSprint = Weight < 0.05f;
            }

            bool scope = overlayOptic && rawWeight >= 0.98f;
            if (scope != ScopeActive)
            {
                ScopeActive = scope;
                SetWeaponHidden(scope);
            }

            if (zoomMode && weapon != null && def != null) weapon.ApplyDualTilt(def.zoomTilt * Weight);
        }

        /// <summary>Sights mode hides the crosshair while aimed; zoom mode keeps it (there is no sight picture).</summary>
        public bool HidesCrosshair => !zoomMode;

        bool zoomMode;

        Transform sightPoint, boreRearPoint, boreUpPoint, muzzlePoint;

        bool ResolveSight(WeaponDefinition def)
        {
            dirty = false;
            zoomMode = def != null && def.aimMode == AimMode.Zoom;
            if (zoomMode)
            {
                // Hip stance: guns come up and in a touch, the camera zooms lightly. No sight alignment.
                ActiveOptic = null; overlayOptic = false;
                Magnification = Mathf.Max(1f, def.zoomMagnification);
                targetRotation = Quaternion.identity;
                targetPosition = new Vector3(0f, 0.012f, 0.03f);
                return true;
            }
            var customizer = weapon.Customizer;
            ActiveOptic = customizer != null ? customizer.GetEquipped(WeaponSlot.Optic) : null;
            Transform sight = null;
            if (ActiveOptic != null)
            {
                var instance = customizer.GetInstance(WeaponSlot.Optic);
                if (instance != null) sight = FindDeep(instance.transform, "Sight_Point");
            }
            if (sight == null)
            {
                // No optic (or an optic without a Sight_Point): use the weapon's own sights.
                sight = FindDeep(weapon.transform, "Sight_Default");
                ActiveOptic = null;
            }

            var boreRear = FindDeep(weapon.transform, "Bore_Rear");
            var boreUp = FindDeep(weapon.transform, "Bore_Up");
            var muzzle = FindDeep(weapon.transform, "Muzzle_Point");
            if (sight == null || boreRear == null || boreUp == null || muzzle == null)
            {
                Debug.LogWarning("[LPWK] Aiming needs Sight_Default/Sight_Point, Bore_Rear, Bore_Up and Muzzle_Point on the weapon.", weapon);
                return false;
            }

            Magnification = ActiveOptic != null ? ActiveOptic.magnification : def != null ? def.ironMagnification : 1f;
            eyeRelief = ActiveOptic != null ? ActiveOptic.eyeRelief : def != null ? def.ironEyeRelief : 0.15f;
            overlayOptic = ActiveOptic != null && ActiveOptic.scopeOverlay;

            sightPoint = sight; boreRearPoint = boreRear; boreUpPoint = boreUp; muzzlePoint = muzzle;
            UpdateTarget();
            return true;
        }

        // Pivot pose that puts the sight line on the camera axis, eyeRelief in front of the eye.
        // Computed in pivot space, so the pivot's own current offset does not feed back into it.
        void UpdateTarget()
        {
            if (sightPoint == null || boreRearPoint == null || boreUpPoint == null || muzzlePoint == null) { hasTarget = false; return; }
            var rear = transform.InverseTransformPoint(boreRearPoint.position);
            var fwd = (transform.InverseTransformPoint(muzzlePoint.position) - rear).normalized;
            var up = Vector3.ProjectOnPlane(transform.InverseTransformPoint(boreUpPoint.position) - rear, fwd).normalized;
            var sightRotation = Quaternion.LookRotation(fwd, up);
            var sightPosition = transform.InverseTransformPoint(sightPoint.position);

            targetRotation = Quaternion.Inverse(sightRotation);
            targetPosition = new Vector3(0f, 0f, eyeRelief) - targetRotation * sightPosition;
        }

        void SetWeaponHidden(bool hidden)
        {
            foreach (var r in hiddenRenderers) if (r != null) r.forceRenderingOff = false;
            hiddenRenderers.Clear();
            if (!hidden || weapon == null) return;
            weapon.GetComponentsInChildren(true, hiddenRenderers);
            foreach (var r in hiddenRenderers) r.forceRenderingOff = true;
        }

        static Transform FindDeep(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name) return child;
                var found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
