using System;
using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>
    /// Drives one first-person weapon: fire, reload, inspect, holster/draw, ammo, sounds and muzzle flash.
    /// Reads its own input by default; a <see cref="WeaponManager"/> turns that off and calls the public methods instead.
    /// Expects an Animator with the triggers Fire, FireAlt, FireLast, Reload, ReloadEmpty, Inspect, Holster and Draw,
    /// and a "Muzzle_Point" transform ("Muzzle_Point_L" for the second gun when dual wielding).
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class FPSWeaponController : MonoBehaviour
    {
        [Tooltip("Used when there is no WeaponCustomizer or it reports no capacity.")]
        public int magazineSize = 15;
        [Tooltip("Seconds between shots.")]
        public float fireInterval = 0.15f;
        [Tooltip("Keep firing while the button is held.")]
        public bool fullAuto;
        [Tooltip("Optional. When empty a built-in procedural flash is used.")]
        public GameObject muzzleFlashPrefab;
        public float muzzleFlashLifetime = 0.05f;
        [Tooltip("Read mouse/keyboard input directly. Disabled by WeaponManager.")]
        public bool handleInput = true;
        [Tooltip("Dual wield: shots alternate between 'Fire' (Muzzle_Point) and 'FireAlt' (Muzzle_Point_L).")]
        public bool alternateFire;

        /// <summary>Rounds left in the magazine.</summary>
        public int Ammo { get; private set; }
        /// <summary>Current magazine size (depends on the equipped magazine attachment).</summary>
        public int Capacity => customizer != null && customizer.MagazineCapacity > 0 ? customizer.MagazineCapacity : magazineSize;
        /// <summary>True during reload, holster and draw; firing and other actions are ignored meanwhile.</summary>
        public bool IsBusy => Time.time < busyUntil;
        /// <summary>True after <see cref="Holster"/> until <see cref="Draw"/>.</summary>
        public bool IsHolstered { get; private set; }
        /// <summary>The customizer on the same GameObject, if any.</summary>
        public WeaponCustomizer Customizer => customizer;
        /// <summary>The "Muzzle_Point" transform (bullet origin / flash position).</summary>
        public Transform Muzzle => muzzle;

        /// <summary>Raised for every shot fired (hook up hit scans, projectiles, recoil).</summary>
        public event Action<FPSWeaponController> Fired;
        /// <summary>Raised whenever <see cref="Ammo"/> or <see cref="Capacity"/> changes.</summary>
        public event Action AmmoChanged;

        static readonly int FireHash = Animator.StringToHash("Fire");
        static readonly int FireAltHash = Animator.StringToHash("FireAlt");
        static readonly int FireLastHash = Animator.StringToHash("FireLast");
        static readonly int ReloadHash = Animator.StringToHash("Reload");
        static readonly int ReloadEmptyHash = Animator.StringToHash("ReloadEmpty");
        static readonly int InspectHash = Animator.StringToHash("Inspect");
        static readonly int HolsterHash = Animator.StringToHash("Holster");
        static readonly int DrawHash = Animator.StringToHash("Draw");

        Animator animator;
        Transform muzzle, muzzleAlt;
        WeaponCustomizer customizer;
        MuzzleFlash builtInFlash, builtInFlashAlt;
        bool nextIsAlt;
        AudioSource audioSource;
        float nextFireTime, busyUntil;
        int lastShotClip = -1;
        bool started;

        WeaponDefinition Definition => customizer != null ? customizer.Weapon : null;

        void Awake()
        {
            animator = GetComponent<Animator>();
            muzzle = FindDeep(transform, "Muzzle_Point");
            muzzleAlt = FindDeep(transform, "Muzzle_Point_L");
            TryGetComponent(out customizer);
            if (customizer != null) customizer.Changed += ClampAmmo;
            if (!TryGetComponent(out audioSource)) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;   // first person: always "in your ears"
        }

        // After WeaponCustomizer.Start has applied the saved loadout (it may change the magazine).
        void Start()
        {
            Ammo = Capacity;
            started = true;
            AmmoChanged?.Invoke();
        }

        // Animator state resets when the object is re-enabled; whoever enables it calls Draw().
        void OnEnable() => IsHolstered = false;

        void Update()
        {
            if (!handleInput) return;
            if (Input.GetKeyDown(KeyCode.H)) { if (IsHolstered) Draw(); else Holster(); }
            if (IsHolstered) return;
            if (fullAuto ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0)) TryFire();
            if (Input.GetKeyDown(KeyCode.R)) Reload();
            if (Input.GetKeyDown(KeyCode.F)) Inspect();
        }

        /// <summary>Fires one round if possible; plays the dry-fire click when empty. Returns true if a shot was fired.</summary>
        public bool TryFire()
        {
            if (IsHolstered || IsBusy || Time.time < nextFireTime) return false;
            if (Ammo <= 0)
            {
                nextFireTime = Time.time + 0.35f;
                PlayOneShot(Definition != null ? Definition.dryFireSound : null, 0.8f, 0.04f);
                return false;
            }
            nextFireTime = Time.time + fireInterval;
            Ammo--;
            bool alt = alternateFire && nextIsAlt;
            nextIsAlt = alternateFire && !nextIsAlt;
            animator.SetTrigger(Ammo == 0 ? FireLastHash : alt ? FireAltHash : FireHash);
            if (alt) SpawnMuzzleFlash(muzzleAlt, ref builtInFlashAlt);
            else SpawnMuzzleFlash(muzzle, ref builtInFlash);
            PlayFireSound();
            Fired?.Invoke(this);
            AmmoChanged?.Invoke();
            return true;
        }

        /// <summary>Starts a tactical or empty reload (ammo is refilled immediately). Returns false if not possible now.</summary>
        public bool Reload()
        {
            if (IsHolstered || IsBusy || Ammo >= Capacity) return false;
            bool empty = Ammo == 0;
            animator.SetTrigger(empty ? ReloadEmptyHash : ReloadHash);
            busyUntil = Time.time + ClipLength(empty ? "Reload_Empty" : "Reload", 2f) * 0.9f;
            Ammo = Capacity;
            nextIsAlt = false;   // a fresh pair of magazines starts on the right gun
            AmmoChanged?.Invoke();
            StartCoroutine(ReloadSounds(empty));
            return true;
        }

        // ------------------------------------------------------------------ audio

        void PlayFireSound()
        {
            var def = Definition;
            if (def == null) return;
            bool suppressed = IsSuppressed;
            var clips = suppressed && def.suppressedFireSounds.Length > 0 ? def.suppressedFireSounds : def.fireSounds;
            if (clips.Length == 0) return;
            // Never the same variation twice in a row.
            int i = UnityEngine.Random.Range(0, clips.Length);
            if (clips.Length > 1 && i == lastShotClip) i = (i + 1) % clips.Length;
            lastShotClip = i;
            PlayOneShot(clips[i], suppressed ? def.suppressedVolume : def.fireVolume, 0.015f);
        }

        System.Collections.IEnumerator ReloadSounds(bool empty)
        {
            var def = Definition;
            if (def == null) yield break;
            float start = Time.time;
            yield return WaitUntil(start + def.magOutTime);
            PlayRepeated(def.magOutSound, 0.8f, def.reloadSoundCount);
            yield return WaitUntil(start + def.magInTime);
            PlayRepeated(def.magInSound, 0.9f, def.reloadSoundCount);
            if (!empty) yield break;
            yield return WaitUntil(start + def.boltReleaseTime);
            PlayRepeated(def.boltReleaseSound, 0.9f, def.reloadSoundCount);
        }

        // Dual wield: the second gun's copy lands a few hundredths of a second later, slightly detuned.
        void PlayRepeated(AudioClip clip, float volume, int count)
        {
            PlayOneShot(clip, volume, 0.03f);
            if (count > 1) StartCoroutine(PlayLater(clip, volume * 0.9f, 0.045f));
        }

        System.Collections.IEnumerator PlayLater(AudioClip clip, float volume, float delay)
        {
            yield return new WaitForSeconds(delay);
            PlayOneShot(clip, volume, 0.05f);
        }

        static System.Collections.IEnumerator WaitUntil(float time)
        {
            while (Time.time < time) yield return null;
        }

        // A few voices so per-shot pitch changes never retune the tails of earlier shots.
        void PlayOneShot(AudioClip clip, float volume, float pitchJitter)
        {
            if (clip == null || audioSource == null) return;
            if (voices == null)
            {
                voices = new AudioSource[6];
                voices[0] = audioSource;
                for (int i = 1; i < voices.Length; i++)
                {
                    voices[i] = gameObject.AddComponent<AudioSource>();
                    voices[i].playOnAwake = false;
                    voices[i].spatialBlend = audioSource.spatialBlend;
                    voices[i].outputAudioMixerGroup = audioSource.outputAudioMixerGroup;
                }
            }
            var v = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            v.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            v.PlayOneShot(clip, volume);
        }

        AudioSource[] voices;
        int nextVoice;

        /// <summary>Plays the inspect animation.</summary>
        public void Inspect()
        {
            if (IsHolstered || IsBusy) return;
            animator.SetTrigger(InspectHash);
        }

        /// <summary>Lowers the weapon out of view. Returns the holster animation length in seconds.</summary>
        public float Holster()
        {
            if (IsHolstered) return 0f;
            IsHolstered = true;
            animator.ResetTrigger(DrawHash);
            animator.SetTrigger(HolsterHash);
            float t = ClipLength("Holster", 0.5f);
            busyUntil = Time.time + t;
            return t;
        }

        /// <summary>Brings the weapon up (also call after enabling the GameObject).</summary>
        public void Draw()
        {
            IsHolstered = false;
            animator.ResetTrigger(HolsterHash);
            animator.SetTrigger(DrawHash);
            busyUntil = Time.time + ClipLength("Draw", 0.6f) * 0.8f;
        }

        /// <summary>True when the equipped muzzle attachment is a suppressor (no flash, suppressed sounds).</summary>
        public bool IsSuppressed
        {
            get
            {
                var m = customizer != null ? customizer.GetEquipped(WeaponSlot.Muzzle) : null;
                return m != null && m.suppressor;
            }
        }

        void ClampAmmo()
        {
            if (!started) return;
            Ammo = Mathf.Min(Ammo, Capacity);
            AmmoChanged?.Invoke();
        }

        float ClipLength(string clipName, float fallback)
        {
            var rac = animator.runtimeAnimatorController;
            if (rac == null) return fallback;
            foreach (var c in rac.animationClips)
                if (c != null && c.name == clipName) return c.length;
            return fallback;
        }

        // ------------------------------------------------------------------ dual wield stance

        Transform[] dualGuns, dualHands, dualSlides, dualMuzzles;

        /// <summary>
        /// Cants each dual-wielded gun (and the hand holding it) further over, tops toward the screen centre.
        /// Call after the Animator each frame (LateUpdate); the roll axis runs along the barrel through the grip,
        /// so the grip stays in the hand. No effect unless <see cref="alternateFire"/> is on.
        /// </summary>
        public void ApplyDualTilt(float degrees)
        {
            if (degrees <= 0.01f || !alternateFire) return;
            if (dualGuns == null)
            {
                dualGuns = new[] { FindDeep(transform, "LPWK_Pistol_R"), FindDeep(transform, "LPWK_Pistol_L") };
                dualHands = new[] { FindDeep(transform, "Hand_R"), FindDeep(transform, "Hand_L") };
                dualSlides = new[] { FindDeep(transform, "Slide"), FindDeep(transform, "Slide_L") };
                dualMuzzles = new[] { muzzle, muzzleAlt };
            }
            var cam = Camera.main;
            if (cam == null) return;
            for (int i = 0; i < 2; i++)
            {
                var gun = dualGuns[i];
                if (gun == null || dualSlides[i] == null || dualMuzzles[i] == null) continue;
                var pivot = gun.position;
                var axis = (dualMuzzles[i].position - dualSlides[i].position).normalized;
                var up = Vector3.ProjectOnPlane(dualSlides[i].position - pivot, axis).normalized;
                var inward = -Mathf.Sign(Vector3.Dot(pivot - cam.transform.position, cam.transform.right)) * cam.transform.right;
                float sign = Mathf.Sign(Vector3.Dot(Vector3.Cross(axis, up), inward));
                gun.RotateAround(pivot, axis, sign * degrees);
                if (dualHands[i] != null) dualHands[i].RotateAround(pivot, axis, sign * degrees);
            }
        }

        void SpawnMuzzleFlash(Transform at, ref MuzzleFlash cache)
        {
            if (at == null) at = muzzle;
            if (at == null || IsSuppressed) return;
            if (muzzleFlashPrefab != null)
            {
                var flash = Instantiate(muzzleFlashPrefab, at.position, at.rotation, at);
                Destroy(flash, muzzleFlashLifetime);
                return;
            }
            if (cache == null) cache = MuzzleFlash.Create(at);
            cache.Play();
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
