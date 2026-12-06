using UnityEngine;

// Theme-aware procedural acoustic Foley + native iOS haptics.
// Mechanism = crisp horological brass/steel detents & harmonic chime
// SecretBox = resonant hollow walnut knocks & smooth joinery glide
// AncientSeal = honed travertine weight & glazed ceramic / bronze resonance
public class ConceptAudio : MonoBehaviour
{
#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void GecmeSelectTick();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void GecmeSettleTick();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void GecmeFixedThud();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void GecmeReleasePop();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void GecmeWinPulse();
#endif

    AudioSource oneShot;
    AudioSource slideSrc;

    AudioClip clipSelect, clipStop, clipFixed, clipExit, clipWin, clipSlide;
    float slideGain;

    void Awake()
    {
        if (FindFirstObjectByType<AudioListener>() == null)
            gameObject.AddComponent<AudioListener>();
        oneShot = gameObject.AddComponent<AudioSource>();
        oneShot.playOnAwake = false;
        oneShot.spatialBlend = 0f;

        slideSrc = gameObject.AddComponent<AudioSource>();
        slideSrc.playOnAwake = false;
        slideSrc.loop = true;
        slideSrc.spatialBlend = 0f;
        slideSrc.volume = 0f;
    }

    public void SetTheme(ConceptMaterials.Theme t)
    {
        string prefix = t == ConceptMaterials.Theme.Mechanism ? "mech"
            : (t == ConceptMaterials.Theme.SecretBox ? "wood" : "stone");
        clipSelect = Resources.Load<AudioClip>("Audio/" + prefix + "_select");
        clipStop = Resources.Load<AudioClip>("Audio/" + prefix + "_stop");
        clipFixed = Resources.Load<AudioClip>("Audio/" + prefix + "_fixed");
        clipExit = Resources.Load<AudioClip>("Audio/" + prefix + "_exit");
        clipWin = Resources.Load<AudioClip>("Audio/" + prefix + "_win");
        clipSlide = Resources.Load<AudioClip>("Audio/" + prefix + "_slide");
        if (slideSrc != null && clipSlide != null)
        {
            slideSrc.clip = clipSlide;
            if (!slideSrc.isPlaying) slideSrc.Play();
        }
    }

    public void UpdateSlide(float speed)
    {
        float target = Mathf.Clamp01(speed * 0.22f) * 0.22f;
        slideGain = Mathf.MoveTowards(slideGain, target, Time.deltaTime * 2.4f);
        if (slideSrc != null)
        {
            slideSrc.volume = slideGain;
            slideSrc.pitch = 0.90f + Mathf.Clamp01(speed * 0.14f) * 0.22f;
        }
    }

    public void PlaySelect()
    {
        Play(clipSelect, 0.50f, Random.Range(0.97f, 1.04f));
#if UNITY_IOS && !UNITY_EDITOR
        GecmeSelectTick();
#endif
    }

    public void PlayStop()
    {
        Play(clipStop, 0.62f, Random.Range(0.96f, 1.04f));
#if UNITY_IOS && !UNITY_EDITOR
        GecmeSettleTick();
#endif
    }

    public void PlayFixedTap()
    {
        Play(clipFixed, 0.65f, Random.Range(0.95f, 1.02f));
#if UNITY_IOS && !UNITY_EDITOR
        GecmeFixedThud();
#endif
    }

    public void PlayExit()
    {
        Play(clipExit, 0.68f, Random.Range(0.98f, 1.03f));
#if UNITY_IOS && !UNITY_EDITOR
        GecmeReleasePop();
#endif
    }

    public void PlayWin()
    {
        Play(clipWin, 0.78f, 1f);
#if UNITY_IOS && !UNITY_EDITOR
        GecmeWinPulse();
#endif
    }

    void Play(AudioClip clip, float vol, float pitch)
    {
        if (clip == null || oneShot == null) return;
        oneShot.pitch = pitch;
        oneShot.PlayOneShot(clip, vol);
    }
}
