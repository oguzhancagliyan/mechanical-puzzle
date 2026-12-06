using UnityEngine;

public sealed class ContactFeedback : MonoBehaviour
{
    public Vector3 Point { get; private set; }
    public float Strength => Mathf.Clamp01((until - Time.unscaledTime) / .42f);
    public uint Current { get; private set; }
    public bool Muted { get; private set; }

    float until, lastPulse = -1, lastSelect = -1, lastFixed = -1, lastSettle = -1, separatedSince;
    float slideTargetVol, slideTargetPitch = 1f, lastSlideTime = -1f;
    uint heldContact;
    StudioView studio;
    AudioSource speaker, chordSpeaker, slider;
    AudioClip contactClip, selectClip, settleClip, anchorThudClip, uiTapClip, releaseClip, winClip;

#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void GecmeContactTick();
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void GecmeSelectTick();
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void GecmeSettleTick();
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void GecmeFixedThud();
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
        settleClip = Resources.Load<AudioClip>("Audio/Settle");
        anchorThudClip = Resources.Load<AudioClip>("Audio/AnchorThud");
        uiTapClip = Resources.Load<AudioClip>("Audio/UiTap");
        releaseClip = Resources.Load<AudioClip>("Audio/Release");
        winClip = Resources.Load<AudioClip>("Audio/Win");

        speaker = gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.spatialBlend = 0f;
        speaker.clip = contactClip;
        speaker.volume = 1f;

        // Dedicated chord/release voice so pitch jitter on short taps never bends a ringing chord.
        chordSpeaker = gameObject.AddComponent<AudioSource>();
        chordSpeaker.playOnAwake = false;
        chordSpeaker.spatialBlend = 0f;
        chordSpeaker.volume = 1f;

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
        else PlayUiTap();
    }

    public void PlayUiTap()
    {
        if (Time.unscaledTime - lastSelect < .04f) return;
        lastSelect = Time.unscaledTime;
        AudioClip clip = uiTapClip != null ? uiTapClip : selectClip;
        if (!Muted && speaker != null && clip != null)
        {
            speaker.pitch = Random.Range(0.98f, 1.03f);
            speaker.PlayOneShot(clip, 0.36f);
        }
#if UNITY_IOS && !UNITY_EDITOR
        GecmeSelectTick();
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidHaptic("KEYBOARD_TAP");
#endif
    }

    public void PlaySelect()
    {
        if (Time.unscaledTime - lastSelect < .05f) return;
        lastSelect = Time.unscaledTime;
        if (!Muted && speaker != null && selectClip != null)
        {
            speaker.pitch = Random.Range(0.96f, 1.05f);
            speaker.PlayOneShot(selectClip, 0.44f);
        }
#if UNITY_IOS && !UNITY_EDITOR
        GecmeSelectTick();
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidHaptic("KEYBOARD_TAP");
#endif
    }

    public void PlaySettle()
    {
        if (Time.unscaledTime - lastSettle < .08f) return;
        lastSettle = Time.unscaledTime;
        AudioClip clip = settleClip != null ? settleClip : selectClip;
        if (!Muted && speaker != null && clip != null)
        {
            speaker.pitch = Random.Range(0.95f, 1.04f);
            speaker.PlayOneShot(clip, 0.34f);
        }
#if UNITY_IOS && !UNITY_EDITOR
        GecmeSettleTick();
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidHaptic("KEYBOARD_TAP");
#endif
    }

    public void PlayFixedThud()
    {
        if (Time.unscaledTime - lastFixed < .14f) return;
        lastFixed = Time.unscaledTime;
        AudioClip clip = anchorThudClip != null ? anchorThudClip : contactClip;
        if (!Muted && speaker != null && clip != null)
        {
            speaker.pitch = Random.Range(0.95f, 1.03f);
            speaker.PlayOneShot(clip, 0.56f);
        }
#if UNITY_IOS && !UNITY_EDITOR
        GecmeFixedThud();
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidHaptic("CLOCK_TICK");
#endif
    }

    public void UpdateSlide(float deltaUnits, float dt)
    {
        if (Muted || slider == null || slider.clip == null) return;
        float speed = Mathf.Abs(deltaUnits) / Mathf.Max(0.004f, dt);
        if (speed < 0.06f) return;
        slideTargetVol = Mathf.Clamp01(speed * 0.12f) * 0.22f;
        slideTargetPitch = Mathf.Lerp(0.90f, 1.14f, Mathf.Clamp01(speed * 0.14f));
        lastSlideTime = Time.unscaledTime;
        if (!slider.isPlaying) slider.Play();
    }

    public void PlayRelease() => PlayRelease(0);

    public void PlayRelease(int freedIndex)
    {
        StopSlide();
        if (!Muted && chordSpeaker != null && releaseClip != null)
        {
            chordSpeaker.pitch = Mathf.Clamp(1.0f + freedIndex * 0.032f, 0.98f, 1.18f);
            chordSpeaker.PlayOneShot(releaseClip, 0.62f);
        }
#if UNITY_IOS && !UNITY_EDITOR
        GecmeReleasePop();
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidHaptic("CONTEXT_CLICK");
#endif
    }

    public void PlayWin()
    {
        StopSlide();
        if (!Muted && chordSpeaker != null && winClip != null)
        {
            chordSpeaker.pitch = 1f;
            chordSpeaker.PlayOneShot(winClip, 0.60f);
        }
#if UNITY_IOS && !UNITY_EDITOR
        GecmeWinPulse();
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidHaptic("LONG_PRESS");
#endif
    }

    public void Observe(Motion.Contact contact)
    {
        if (contact.Blockers == 0)
        {
            if (separatedSince == 0f) separatedSince = Time.unscaledTime;
            if (Time.unscaledTime - separatedSince > .10f) heldContact = 0;
            return;
        }
        StopSlide();
        separatedSince = 0f;
        if (heldContact == contact.Blockers) return;
        heldContact = contact.Blockers;
        Point = new Vector3(contact.X, contact.Y, contact.Z);
        Current = contact.Blockers;
        until = Time.unscaledTime + .42f;
        studio.ShowContact(Current);
        if (Time.unscaledTime - lastPulse < .22f) return;
        lastPulse = Time.unscaledTime;
        if (!Muted && speaker != null && contactClip != null)
        {
            speaker.pitch = Random.Range(0.95f, 1.05f);
            speaker.PlayOneShot(contactClip, 0.44f);
        }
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
        heldContact = 0;
        separatedSince = 0f;
        slideTargetVol = 0f;
    }

    public void Clear()
    {
        Release();
        StopSlide();
        Current = 0;
        until = 0;
        studio.ShowContact(0);
    }

    void Update()
    {
        if (Current != 0 && Strength == 0f)
        {
            Current = 0;
            studio.ShowContact(0);
        }
        if (slider != null && slider.clip != null)
        {
            if (Muted || Time.unscaledTime - lastSlideTime > 0.06f) slideTargetVol = 0f;
            float dt = Time.unscaledDeltaTime;
            slider.volume = Mathf.MoveTowards(slider.volume, slideTargetVol, dt * 2.0f);
            slider.pitch = Mathf.Lerp(slider.pitch, slideTargetPitch, Mathf.Clamp01(dt * 14f));
            if (slider.volume <= 0.001f && slideTargetVol == 0f && slider.isPlaying)
                slider.Stop();
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static void AndroidHaptic(string constantName)
    {
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
        using (var window = activity.Call<AndroidJavaObject>("getWindow"))
        using (var decor = window.Call<AndroidJavaObject>("getDecorView"))
        using (var constants = new AndroidJavaClass("android.view.HapticFeedbackConstants"))
            decor.Call<bool>("performHapticFeedback", constants.GetStatic<int>(constantName));
    }
#endif
}
