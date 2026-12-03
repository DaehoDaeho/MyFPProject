using UnityEngine;

public class FPSShotEffects : MonoBehaviour
{
    [SerializeField] private ParticleSystem muzzleFlash;
    [SerializeField] private ParticleSystem impactPrefab;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip fireClip;
    [SerializeField] private AudioClip impactClip;

    public void PlayFireEffects()
    {
        if(muzzleFlash != null)
        {
            muzzleFlash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            muzzleFlash.Play(true);
        }

        if(audioSource != null && fireClip != null)
        {
            audioSource.PlayOneShot(fireClip);
        }
    }

    public void PlayHitEffects(RaycastHit hit)
    {
        Vector3 position = hit.point + hit.normal * 0.02f;
        Quaternion rotation = Quaternion.FromToRotation(Vector3.forward, hit.normal);

        if(impactPrefab != null)
        {
            Instantiate(impactPrefab, position, rotation);
        }

        if(impactClip != null)
        {
            AudioSource.PlayClipAtPoint(impactClip, position, 0.8f);
        }
    }
}
