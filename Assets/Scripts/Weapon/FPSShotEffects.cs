using UnityEngine;

public class FPSShotEffects : MonoBehaviour
{
    [SerializeField] private ParticleSystem[] muzzleFlash;
    [SerializeField] private ParticleSystem impactPrefab;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip fireClip;
    [SerializeField] private AudioClip impactClip;

    [SerializeField] private AudioClip emptyClip;
    [SerializeField] private AudioClip reloadClip;
    [SerializeField] private Animator reloadAnimator;


    public void PlayFireEffects()
    {
        for(int i=0; i<muzzleFlash.Length; i++)
        {
            if (muzzleFlash[i] != null)
            {
                muzzleFlash[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                muzzleFlash[i].Play(true);
            }
        }

        if(audioSource != null && fireClip != null)
        {
            audioSource.PlayOneShot(fireClip);
        }

        if(reloadAnimator != null)
        {
            reloadAnimator.SetTrigger("Fire");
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

    public void PlayEmptyEffects()
    {
        if(audioSource != null && emptyClip != null)
        {
            audioSource.PlayOneShot(emptyClip);
        }
    }

    public void PlayReloadEffects()
    {
        if(audioSource != null && reloadClip != null)
        {
            audioSource.PlayOneShot(reloadClip);
        }

        if(reloadAnimator != null)
        {
            reloadAnimator.SetTrigger("Reload");
        }
    }
}
