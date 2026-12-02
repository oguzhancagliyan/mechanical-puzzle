using UnityEngine;

public sealed class ContactFeedback : MonoBehaviour
{
    public Vector3 Point { get; private set; }
    public float Strength => Mathf.Clamp01((until-Time.unscaledTime)/.42f);
    public uint Current { get; private set; }
    public bool Muted { get; private set; }

    float until, lastPulse = -1, lastSelect = -1, separatedSince;
    float slideTargetVol, slideTargetPitch = 1f, lastSlideTime = -1f;
    uint heldContact;
    StudioView studio;
    AudioSource speaker, slider;
    AudioClip contactClip, selectClip, releaseClip, winClip;

#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void GecmeContactTick();
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void GecmeSelectTick();
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void GecmeReleasePop();
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void GecmeWinPulse();
#endif

    public void Setup(StudioView view)
    {
        studio = view;
        if (view != null && view.Lens != null && view.Lens.GetComponent<AudioListener>() == null)
            view.Lens.gameObject.AddComponent<AudioListener>();
        else if (FindFirstObjectByType<AudioListener>() == null)
            gameObject.AddComponent<AudioListener>();
        Muted = PlayerPrefs.GetInt("gecme.muted", 0) == 1;

        contactClip = Resources.Load<AudioClip>("Audio/Contact");
        selectClip = Resources.Load<AudioClip>("Audio/Select");
        releaseClip = Resources.Load<AudioClip>("Audio/Release");
        winClip = Resources.Load<AudioClip>("Audio/Win");

        speaker = gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.spatialBlend = 0f;
        speaker.clip = contactClip;
        speaker.volume = 1f;

        slider = gameObject.AddComponent<AudioSource>();
        slider.playOnAwake = false;
        slider.spatialBlend = 0f;
        slider.loop = true;
        slider.clip = Resources.Load<AudioClip>("Audio/Slide");
        slider.volume = 0f;
    }

    public void ToggleMute()
    {
        Muted = !Muted;
        PlayerPrefs.SetInt("gecme.muted", Muted ? 1 : 0);
        PlayerPrefs.Save();
        if (Muted) StopSlide();
        else if (speaker != null && selectClip != null) speaker.PlayOneShot(selectClip, 0.42f);
    }

    public void PlaySelect()
    {
        if (Time.unscaledTime - lastSelect < .05f) return;
        lastSelect = Time.unscaledTime;
        if (!Muted && speaker != null && selectClip != null)
            speaker.PlayOneShot(selectClip, 0.48f);
#if UNITY_IOS && !UNITY_EDITOR
        GecmeSelectTick();
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidHaptic("KEYBOARD_TAP");
#endif
    }

    public void UpdateSlide(float deltaUnits, float dt)
    {
        if (Muted || slider == null || slider.clip == null) return;
        float speed = Mathf.Abs(deltaUnits) / Mathf.Max(0.004f, dt);
        if (speed < 0.05f) return;
        slideTargetVol = Mathf.Clamp01(speed * 0.14f) * 0.28f;
        slideTargetPitch = Mathf.Lerp(0.92f, 1.15f, Mathf.Clamp01(speed * 0.15f));
        lastSlideTime = Time.unscaledTime;
        if (!slider.isPlaying) slider.Play();
    }

    public void PlayRelease()
    {
        StopSlide();
        if (!Muted && speaker != null && releaseClip != null)
            speaker.PlayOneShot(releaseClip, 0.62f);
#if UNITY_IOS && !UNITY_EDITOR
        GecmeReleasePop();
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidHaptic("CONTEXT_CLICK");
#endif
    }

    public void PlayWin()
    {
        StopSlide();
        if (!Muted && speaker != null && winClip != null)
            speaker.PlayOneShot(winClip, 0.58f);
#if UNITY_IOS && !UNITY_EDITOR
        GecmeWinPulse();
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidHaptic("LONG_PRESS");
#endif
    }

    public void Observe(Motion.Contact contact)
    {
        if(contact.Blockers==0)
        {
            if(separatedSince==0f) separatedSince=Time.unscaledTime;
            if(Time.unscaledTime-separatedSince>.10f) heldContact=0;
            return;
        }
        StopSlide();
        separatedSince=0f;
        if(heldContact==contact.Blockers) return;
        heldContact=contact.Blockers;
        Point=new Vector3(contact.X,contact.Y,contact.Z);
        Current=contact.Blockers;
        until=Time.unscaledTime+.42f;
        studio.ShowContact(Current);
        if(Time.unscaledTime-lastPulse<.24f)return;
        lastPulse=Time.unscaledTime;
        if (!Muted && speaker != null && contactClip != null)
            speaker.PlayOneShot(contactClip, 0.44f);
#if UNITY_IOS && !UNITY_EDITOR
        GecmeContactTick();
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidHaptic("CLOCK_TICK");
#endif
    }

    void StopSlide()
    {
        slideTargetVol = 0f;
        if (slider != null)
        {
            slider.volume = 0f;
            if (slider.isPlaying) slider.Stop();
        }
    }

    public void Release()
    {
        heldContact=0;
        separatedSince=0f;
        slideTargetVol=0f;
    }

    public void Clear()
    {
        Release();
        StopSlide();
        Current=0;
        until=0;
        studio.ShowContact(0);
    }

    void Update()
    {
        if(Current!=0 && Strength==0f)
        {
            Current=0;
            studio.ShowContact(0);
        }
        if (slider != null && slider.clip != null)
        {
            if (Muted || Time.unscaledTime - lastSlideTime > 0.06f) slideTargetVol = 0f;
            float dt = Time.unscaledDeltaTime;
            slider.volume = Mathf.MoveTowards(slider.volume, slideTargetVol, dt * 1.8f);
            slider.pitch = Mathf.Lerp(slider.pitch, slideTargetPitch, Mathf.Clamp01(dt * 14f));
            if (slider.volume <= 0.001f && slideTargetVol == 0f && slider.isPlaying)
                slider.Stop();
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static void AndroidHaptic(string constantName)
    {
        using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
        using(var window=activity.Call<AndroidJavaObject>("getWindow"))
        using(var decor=window.Call<AndroidJavaObject>("getDecorView"))
        using(var constants=new AndroidJavaClass("android.view.HapticFeedbackConstants"))
            decor.Call<bool>("performHapticFeedback",constants.GetStatic<int>(constantName));
    }
#endif
}
