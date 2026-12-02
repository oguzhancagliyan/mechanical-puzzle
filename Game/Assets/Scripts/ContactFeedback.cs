using UnityEngine;

public sealed class ContactFeedback : MonoBehaviour
{
    public Vector3 Point { get; private set; }
    public float Strength => Mathf.Clamp01((until-Time.unscaledTime)/.42f);
    public uint Current { get; private set; }
    float until, lastPulse = -1, separatedSince;
    uint heldContact;
    StudioView studio;
    AudioSource speaker;

#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void GecmeContactTick();
#endif

    public void Setup(StudioView view)
    {
        studio=view;
        speaker=gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake=false;
        speaker.clip=Resources.Load<AudioClip>("Audio/Contact");
        speaker.volume=.16f;
    }

    public void Observe(Motion.Contact contact)
    {
        if(contact.Blockers==0)
        {
            if(separatedSince==0f) separatedSince=Time.unscaledTime;
            if(Time.unscaledTime-separatedSince>.10f) heldContact=0;
            return;
        }
        separatedSince=0f;
        if(heldContact==contact.Blockers) return;
        heldContact=contact.Blockers;
        Point=new Vector3(contact.X,contact.Y,contact.Z);
        Current=contact.Blockers;
        until=Time.unscaledTime+.42f;
        studio.ShowContact(Current);
        if(Time.unscaledTime-lastPulse<.24f)return;
        lastPulse=Time.unscaledTime;
        speaker.Stop();
        speaker.Play();
#if UNITY_IOS && !UNITY_EDITOR
        GecmeContactTick();
#elif UNITY_ANDROID && !UNITY_EDITOR
        AndroidTick();
#endif
    }

    public void Release() { heldContact=0; separatedSince=0f; }

    public void Clear()
    {
        Release();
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
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static void AndroidTick()
    {
        using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
        using(var window=activity.Call<AndroidJavaObject>("getWindow"))
        using(var decor=window.Call<AndroidJavaObject>("getDecorView"))
        using(var constants=new AndroidJavaClass("android.view.HapticFeedbackConstants"))
            decor.Call<bool>("performHapticFeedback",constants.GetStatic<int>("CLOCK_TICK"));
    }
#endif
}
