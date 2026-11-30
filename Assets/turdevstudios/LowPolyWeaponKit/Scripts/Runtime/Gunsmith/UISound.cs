using UnityEngine;

namespace turdevstudios.LowPolyWeaponKit
{
    /// <summary>2D one-shots for menus (attachment mount/remove, hover ticks). Survives scene loads.</summary>
    public static class UISound
    {
        static AudioSource source;

        // Fast Enter Play Mode (no domain reload) keeps statics alive between sessions: start clean every time.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => source = null;

        /// <summary>Plays a 2D one-shot with slight pitch variation; null clips are ignored.</summary>
        public static void Play(AudioClip clip, float volume = 1f, float pitchJitter = 0.03f)
        {
            if (clip == null) return;
            if (source == null)
            {
                // HideInHierarchy (not DontSave): the object is destroyed with the play session instead of leaking in the editor.
                var go = new GameObject("LPWK UI Sound") { hideFlags = HideFlags.HideInHierarchy };
                Object.DontDestroyOnLoad(go);
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.ignoreListenerPause = true;
            }
            source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            source.PlayOneShot(clip, volume);
        }

        /// <summary>Mount sound of the attachment, or the weapon's remove sound when the slot was cleared.</summary>
        public static void PlayAttachment(WeaponDefinition weapon, AttachmentDefinition attachment, AudioClip fallback = null)
        {
            if (attachment != null) Play(attachment.equipSound != null ? attachment.equipSound : fallback, 0.9f);
            else if (weapon != null) Play(weapon.attachmentRemoveSound != null ? weapon.attachmentRemoveSound : fallback, 0.8f);
        }
    }
}
