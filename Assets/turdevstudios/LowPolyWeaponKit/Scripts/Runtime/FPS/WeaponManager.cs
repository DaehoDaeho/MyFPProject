using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>
    /// Owns the first-person weapons of the player: spawns every <see cref="WeaponDefinition.fpsPrefab"/> of the
    /// library under a "Weapon Pivot" (with <see cref="WeaponAim"/>), handles input and switching (holster → draw),
    /// and fires hitscan shots with stat-driven spread, recoil and camera shake.
    /// Input: LMB fire, RMB aim, R reload, F inspect, 1-9 / mouse wheel switch.
    /// </summary>
    public class WeaponManager : MonoBehaviour
    {
        [Tooltip("Weapons to spawn, in key order (1, 2, 3...).")]
        public WeaponLibrary library;
        [Tooltip("Receives recoil/shake and provides movement state. Found in parents when empty.")]
        public FPSPlayer player;
        [Tooltip("Weapons are parented here (usually the player camera).")]
        public Transform weaponHolder;
        [Tooltip("Hitscan distance, meters.")]
        public float range = 250f;
        public LayerMask hitMask = ~0;

        /// <summary>Spawned weapons, in library order.</summary>
        public IReadOnlyList<FPSWeaponController> Weapons => weapons;
        /// <summary>The weapon in hand, or null.</summary>
        public FPSWeaponController Current => index >= 0 && index < weapons.Count ? weapons[index] : null;
        /// <summary>Definition of the weapon in hand, or null.</summary>
        public WeaponDefinition CurrentDefinition => index >= 0 && index < definitions.Count ? definitions[index] : null;
        /// <summary>Index of the weapon in hand in <see cref="Weapons"/>.</summary>
        public int CurrentIndex => index;
        /// <summary>True while a holster → draw switch is in progress.</summary>
        public bool IsSwitching { get; private set; }
        /// <summary>Aim component on the weapon pivot (aim weight, active optic, magnification).</summary>
        public WeaponAim Aim { get; private set; }
        /// <summary>Set false to block weapon input (menus, cutscenes).</summary>
        public bool InputEnabled { get; set; } = true;

        /// <summary>Current cone half-angle in degrees (for the crosshair).</summary>
        public float CurrentSpread { get; private set; }

        /// <summary>Raised after a weapon is drawn.</summary>
        public event Action WeaponChanged;
        /// <summary>Raised for every hitscan hit; apply damage or spawn impact effects here.</summary>
        public event Action<RaycastHit> Hit;

        readonly List<FPSWeaponController> weapons = new List<FPSWeaponController>();
        readonly List<WeaponDefinition> definitions = new List<WeaponDefinition>();
        int index = -1;
        float bloom;

        void Start()
        {
            if (weaponHolder == null) weaponHolder = Camera.main != null ? Camera.main.transform : transform;
            if (player == null) player = GetComponentInParent<FPSPlayer>();

            // Weapons hang off a pivot so aiming can move them without touching the animated hierarchy.
            var pivot = new GameObject("Weapon Pivot").transform;
            pivot.SetParent(weaponHolder, false);
            Aim = pivot.gameObject.AddComponent<WeaponAim>();
            Aim.targetCamera = weaponHolder.GetComponent<Camera>();
            Aim.player = player;

            foreach (var def in library != null ? library.weapons : new List<WeaponDefinition>())
            {
                if (def == null || def.fpsPrefab == null) continue;
                var go = Instantiate(def.fpsPrefab, pivot, false);
                go.name = def.fpsPrefab.name;
                var ctrl = go.GetComponent<FPSWeaponController>();
                if (ctrl == null) { Destroy(go); continue; }
                ctrl.handleInput = false;
                ctrl.Fired += OnFired;
                go.SetActive(false);
                weapons.Add(ctrl);
                definitions.Add(def);
            }
            if (weapons.Count > 0) Equip(0, true);
        }

        void Update()
        {
            var w = Current;
            UpdateSpread();
            bool input = w != null && InputEnabled && (player == null || player.InputEnabled);
            // Hold RMB to aim; sprinting (Shift while already moving at hip) wins over aiming.
            Aim.WantsAim = input && !IsSwitching && Input.GetMouseButton(1) && (player == null || !player.IsSprinting);
            if (!input) return;

            for (int i = 0; i < weapons.Count && i < 9; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Switch(i);
            float scroll = Input.mouseScrollDelta.y;
            if (scroll > 0.1f) Switch((index + weapons.Count - 1) % weapons.Count);
            else if (scroll < -0.1f) Switch((index + 1) % weapons.Count);

            if (IsSwitching) return;
            if (w.fullAuto ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0)) w.TryFire();
            if (Input.GetKeyDown(KeyCode.R)) w.Reload();
            if (Input.GetKeyDown(KeyCode.F) && Aim.Weight < 0.05f) w.Inspect();
        }

        /// <summary>Holsters the current weapon and draws weapon <paramref name="newIndex"/>.</summary>
        public void Switch(int newIndex)
        {
            if (IsSwitching || newIndex == index || newIndex < 0 || newIndex >= weapons.Count) return;
            StartCoroutine(SwitchRoutine(newIndex));
        }

        IEnumerator SwitchRoutine(int newIndex)
        {
            IsSwitching = true;
            var old = Current;
            if (old != null)
            {
                float t = old.Holster();
                yield return new WaitForSeconds(t * 0.9f);
                old.gameObject.SetActive(false);
            }
            Equip(newIndex, false);
            IsSwitching = false;
        }

        void Equip(int newIndex, bool instant)
        {
            index = newIndex;
            var w = weapons[index];
            w.gameObject.SetActive(true);
            w.Draw();
            Aim.SetWeapon(w);
            ApplyMobility();
            WeaponChanged?.Invoke();
        }

        /// <summary>Re-applies the Mobility stat to the player's speed (call after changing attachments).</summary>
        public void ApplyMobility()
        {
            if (player == null || Current == null || Current.Customizer == null) return;
            player.speedMultiplier = Mathf.Lerp(0.8f, 1.1f, Current.Customizer.GetStats().mobility / 100f);
        }

        /// <summary>Combined stats of the weapon in hand.</summary>
        public WeaponStats CurrentStats =>
            Current != null && Current.Customizer != null ? Current.Customizer.GetStats() :
            CurrentDefinition != null ? CurrentDefinition.baseStats : default;

        void UpdateSpread()
        {
            var stats = CurrentStats;
            float baseSpread = Mathf.Lerp(3.5f, 0.25f, stats.accuracy / 100f);
            float moving = player != null && player.IsMoving ? 1.7f : 1f;
            bloom = Mathf.MoveTowards(bloom, 0f, Time.deltaTime * Mathf.Lerp(3f, 8f, stats.handling / 100f));
            float aimMul = CurrentDefinition != null ? CurrentDefinition.aimSpreadMultiplier : 0.12f;
            float aimed = Aim != null ? Mathf.Lerp(1f, aimMul, Aim.Weight) : 1f;
            CurrentSpread = (baseSpread * moving + bloom) * aimed;
        }

        void OnFired(FPSWeaponController w)
        {
            var stats = CurrentStats;
            var origin = weaponHolder.TryGetComponent<Camera>(out var cam) ? cam.transform
                : Camera.main != null ? Camera.main.transform : weaponHolder;

            // Random direction inside the current cone.
            var circle = UnityEngine.Random.insideUnitCircle * Mathf.Tan(CurrentSpread * Mathf.Deg2Rad);
            var dir = (origin.forward + origin.right * circle.x + origin.up * circle.y).normalized;
            if (Physics.Raycast(origin.position, dir, out var hit, range, hitMask, QueryTriggerInteraction.Ignore))
            {
                var target = hit.collider.GetComponentInParent<DemoTarget>();
                if (target != null) target.Hit();
                if (hit.rigidbody != null) hit.rigidbody.AddForceAtPosition(dir * 4f, hit.point, ForceMode.Impulse);
                Hit?.Invoke(hit);
            }

            float control = stats.recoilControl / 100f;
            var recoil = ComputeRecoil(w, control);
            float shake = ComputeShake(w);
            if (player != null)
            {
                player.recoilRecovery = CurrentDefinition != null ? CurrentDefinition.recoilRecovery : 9f;
                player.AddRecoil(recoil.y, recoil.x);
                player.AddShake(shake);
            }
            if (Aim != null) Aim.Kick(Mathf.Max(recoil.y, shake * 1.6f));
            bloom = Mathf.Min(bloom + Mathf.Lerp(0.9f, 0.25f, control), 4f);
        }

        // Recoil pattern: steady climb for consecutive shots plus a smooth left/right drift (Perlin), shaped by
        // the weapon, the Recoil Control stat, per-attachment multipliers and, while aiming, the optic.
        // Returns (horizontal, vertical) in degrees.
        Vector2 ComputeRecoil(FPSWeaponController w, float control)
        {
            var def = CurrentDefinition;
            float vertical = def != null ? def.verticalKick : 1.2f;
            float horizontal = def != null ? def.horizontalKick : 0.4f;

            if (Time.time - lastShotTime > Mathf.Max(0.3f, w.fireInterval * 2.5f)) { shotIndex = 0; patternSeed = UnityEngine.Random.value * 100f; }
            lastShotTime = Time.time;
            float climb = 1f + Mathf.Min(shotIndex, 10) * (def != null ? def.climbPerShot : 0.05f);
            float drift = (Mathf.PerlinNoise(patternSeed, shotIndex * 0.45f) - 0.5f) * 2f;
            shotIndex++;

            float vMul = 1f, hMul = 1f;
            var c = w.Customizer;
            if (c != null && def != null)
            {
                foreach (var slot in def.slots)
                {
                    var a = c.GetEquipped(slot.slot);
                    if (a == null) continue;
                    vMul *= a.verticalRecoil;
                    hMul *= a.horizontalRecoil;
                }
            }

            float statScale = Mathf.Lerp(1.5f, 0.55f, control);
            float aimScale = 1f;
            if (Aim != null && Aim.Weight > 0f)
            {
                float aimed = (def != null ? def.aimRecoilMultiplier : 0.8f) * (Aim.ActiveOptic != null ? Aim.ActiveOptic.aimRecoilScale : 1f);
                aimScale = Mathf.Lerp(1f, aimed, Aim.Weight);
            }
            float scale = statScale * aimScale;
            return new Vector2(horizontal * hMul * drift * scale, vertical * vMul * climb * scale);
        }

        // Camera shake per shot: weapon strength, softer when suppressed, and scaled down by the zoom while aimed
        // (the same angular jolt looks N times bigger through an Nx optic).
        float ComputeShake(FPSWeaponController w)
        {
            var def = CurrentDefinition;
            float s = def != null ? def.shakeStrength : 0.6f;
            if (w.IsSuppressed) s *= 0.7f;
            if (Aim != null && Aim.Weight > 0f)
            {
                float zoom = Mathf.Max(1f, Aim.Magnification);
                s *= Mathf.Lerp(1f, 0.75f / Mathf.Sqrt(zoom), Aim.Weight);
            }
            return s;
        }

        int shotIndex;
        float lastShotTime = -10f, patternSeed;
    }
}
