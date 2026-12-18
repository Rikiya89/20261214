using UnityEngine;
[RequireComponent(typeof(AudioSource))]
public sealed class FloraAudioManager : MonoBehaviour
{
    [Header("01  /  Programme")]
    [Tooltip("Drag a music clip here. It is track zero; playlist entries are additional tracks.")]
    public AudioClip clip;
    public AudioClip[] playlist;
    public AudioSource source;
    public bool playOnStart = true;
    [Tooltip("Repeat the current track. Off: advance to the next track, then stop at the last.")]
    public bool loop = true;
    [Range(0f,1f)] public float masterVolume = 0.6f;
    [Range(0.5f,1.5f)] public float playbackSpeed = 1f;
    [Range(0f,1f)] public float spatialBlend;
    [Min(0.1f)] public float minDistance = 2f;
    [Min(1f)] public float maxDistance = 80f;

    [Header("02  /  Local visual response")]
    [Range(0f,3f)] public float sensitivity = 1f;
    [Range(0f,2f)] public float reactionIntensity = 1f;
    [Range(0f,2f)] public float animationSpeed = 1f;
    [Range(0f,2f)] public float brightness = 1f;
    [Tooltip("0 Low, 1 Medium, 2 High")] [Range(0,2)] public int quality = 1;
    public bool reduceMotion;
    public bool shockwaves = true;
    public bool particlesEnabled = true;
    public Material[] targets;
    public GameObject[] mediumDetails;
    public GameObject[] highDetails;
    public GameObject[] particleRoots;
    public void VolumeUp() { masterVolume = Mathf.Clamp01(masterVolume + 0.1f); RefreshLocal(); }
    public void VolumeDown() { masterVolume = Mathf.Clamp01(masterVolume - 0.1f); RefreshLocal(); }
    public void ReactionUp() { reactionIntensity = Mathf.Min(2f, reactionIntensity + 0.2f); RefreshLocal(); }
    public void ReactionDown() { reactionIntensity = Mathf.Max(0f, reactionIntensity - 0.2f); RefreshLocal(); }
    public void CycleQuality() { quality = (quality + 1) % 3; RefreshLocal(); }
    public void ToggleMotion() { reduceMotion = !reduceMotion; RefreshLocal(); }
    public void ToggleShockwaves() { shockwaves = !shockwaves; RefreshLocal(); }
    public FloraChannelProfile profile;
    [HideInInspector] public float[] levels=new float[12];
    public enum InputMode { Clip, Microphone }
    [Header("03  /  Analysis")]
    public AudioAnalysisPreset preset;
    public InputMode input;
    [Tooltip("Empty selects the default device. Input is never played through speakers.")]
    public string microphoneDevice;
    readonly AudioAnalyzer analyzer=new AudioAnalyzer();
    AudioAnalysisPreset fallback;
    AudioClip recording;
    AsyncOperation permission;
    string device;
    float[] interleaved;
    int cursor;
    float lastAdvance;
    bool microphone, ready, cleared, micPaused;
#if UNITY_EDITOR
    // Batch export reads the same mono PCM that is muxed into the movie.
    [System.NonSerialized] public float[] exportPcm;
    [System.NonSerialized] public int exportSample;
#endif
    public bool IsLive
    {
        get
        {
#if UNITY_EDITOR
            if(exportPcm!=null)return isActiveAndEnabled;
#endif
            return isActiveAndEnabled && !AudioListener.pause &&
                (microphone ? ready && !micPaused : source && source.isPlaying);
        }
    }
    public AudioClip ActiveClip => microphone ? recording : source.clip;
    readonly Color[] pixels=new Color[12];
    Texture2D bus;
    MaterialPropertyBlock block;
    Renderer[] surfaces;
    bool playing, paused, dirty=true;
    int track;
    int Count => (playlist?.Length??0)+1;
    AudioClip At(int i) => i==0?clip:playlist[i-1];

    void Start()
    {
        if(!source || !profile || profile.channels==null || profile.channels.Length!=12)
        {Debug.LogError("FLORA needs its AudioSource and 12-channel profile.",this);enabled=false;return;}
        bus=new Texture2D(12,1,TextureFormat.RGBAHalf,false,true)
            {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name="FLORA · live envelopes"};
        block=new MaterialPropertyBlock();
        var renderers=new System.Collections.Generic.List<Renderer>();
        foreach(var item in transform.root.GetComponentsInChildren<Renderer>(true))
            if(item.sharedMaterial && System.Array.IndexOf(targets,item.sharedMaterial)>=0)renderers.Add(item);
        surfaces=renderers.ToArray();
        RefreshLocal();
        fallback=ScriptableObject.CreateInstance<AudioAnalysisPreset>();
        if(input==InputMode.Microphone)BeginMicrophone();
        else Seek(0,1,playOnStart);
    }
    void OnDestroy(){if(bus)Destroy(bus);if(fallback)Destroy(fallback);}
    void OnValidate(){dirty=true;}
    void OnDisable()
    {
        if(!bus)return;
        if(microphone)StopMicrophone();
        else if(source && playing)source.Pause();
        ClearSignals();
    }
    void OnEnable()
    {
        if(bus && input==InputMode.Clip && source && playing)source.UnPause();
    }
    void BeginMicrophone()
    {
        source.Stop();
        playing=false;
        microphone=true;
        device=microphoneDevice;
        ClearSignals();
        if(!Application.HasUserAuthorization(UserAuthorization.Microphone))
            permission=Application.RequestUserAuthorization(UserAuthorization.Microphone);
    }
    void StopMicrophone()
    {
        if(recording)
        {
            Microphone.End(device);
            Destroy(recording);
            recording=null;
        }
        permission=null;
        ready=microphone=false;
        cursor=0;
    }
    void InputFailed()
    {
        Debug.LogWarning("FLORA microphone unavailable. Check permission and device. Clip playback stopped.",this);
        Seek(track,1,false);
    }
    void ReadMicrophone()
    {
        if(micPaused)return;
        if(permission!=null && !permission.isDone)return;
        permission=null;
        if(!recording)
        {
            if(!Application.HasUserAuthorization(UserAuthorization.Microphone) ||
                Microphone.devices.Length==0 ||
                (!string.IsNullOrEmpty(device) && System.Array.IndexOf(Microphone.devices,device)<0))
            { InputFailed(); return; }
            recording=Microphone.Start(device,true,2,AudioSettings.outputSampleRate);
            if(!recording){InputFailed();return;}
            interleaved=new float[AudioAnalyzer.Size*recording.channels];
            lastAdvance=Time.realtimeSinceStartup;
        }
        int position=Microphone.GetPosition(device);
        if(position<0 || Time.realtimeSinceStartup-lastAdvance>2f)
        { InputFailed(); return; }
        if(position!=cursor){cursor=position;lastAdvance=Time.realtimeSinceStartup;}
        if(!ready && position<AudioAnalyzer.Size)return;
        int offset=(position+recording.samples-AudioAnalyzer.Size)%recording.samples;
        if(!recording.GetData(interleaved,offset)){InputFailed();return;}
        for(int i=0;i<AudioAnalyzer.Size;i++)analyzer.samples[i]=interleaved[i*recording.channels];
        ready=true;
    }
    void Seek(int candidate,int step,bool start)
    {
        input=InputMode.Clip;
        micPaused=false;
        if(microphone)StopMicrophone();
        ClearSignals();
        source.Stop(); playing=paused=false;
        for(int i=0;i<Count;i++)
        {
            track=((candidate+i*step)%Count+Count)%Count;
            if(!At(track))continue;
            source.clip=At(track);
            if(start){source.Play();playing=true;}
            return;
        }
        source.clip=null;
    }
    public void PlaySelected(AudioClip song)
    {
        if(!source)return;
        clip=song;
        Seek(0,1,song!=null);
    }
    public void PlayPause()
    {
        if(input==InputMode.Microphone)
        {
            micPaused=!micPaused;
            if(micPaused){StopMicrophone();ClearSignals();}
            return;
        }
        if(source.isPlaying){source.Pause();ClearSignals();paused=true;playing=false;}
        else if(paused){source.UnPause();playing=true;paused=false;}
        else Seek(track,1,true);
    }
    public void NextTrack()=>Seek(track+1,1,true);
    public void PreviousTrack()=>Seek(track-1,-1,true);
    void Update()
    {
        if(dirty) RefreshLocal();
#if UNITY_EDITOR
        if(exportPcm!=null)
        {
            int start=exportSample-AudioAnalyzer.Size/2+exportPcm.Length;
            for(int i=0;i<AudioAnalyzer.Size;i++)
                analyzer.samples[i]=exportPcm[(start+i)%exportPcm.Length]*masterVolume;
            analyzer.Process(48000,1f/60,preset?preset:fallback,profile,sensitivity,levels);
            Publish();
            return;
        }
#endif
        if(input==InputMode.Microphone)
        {
            if(microphone && device!=microphoneDevice)StopMicrophone();
            if(!microphone && !micPaused)BeginMicrophone();
            if(microphone)ReadMicrophone();
            Analyse();
            return;
        }
        if(microphone || micPaused)Seek(track,1,true);
        if(track>=Count || source.clip!=At(track))Seek(0,1,playing);
        if(playing && !source.isPlaying && !AudioListener.pause && !loop)
        {
            int next=track+1;
            while(next<Count && !At(next))next++;
            if(next<Count)Seek(next,1,true);
            else playing=false;
        }
        Analyse();
    }
    void ClearSignals()
    {
        analyzer.Reset(levels);
        Publish();
        cleared=true;
    }
    void Analyse()
    {
        if(!IsLive)
        {
            if(!cleared)ClearSignals();
            return;
        }
        cleared=false;
        if(!microphone)source.GetOutputData(analyzer.samples,0);
        analyzer.Process(microphone?recording.frequency:AudioSettings.outputSampleRate,
            Mathf.Clamp(Time.unscaledDeltaTime,.0001f,.1f),preset?preset:fallback,profile,sensitivity,levels);
        Publish();
    }
    void Publish()
    {
        analyzer.Publish();
        for(int i=0;i<12;i++)pixels[i]=new Color(levels[i],0,0,1);
        bus.SetPixels(pixels);bus.Apply(false,false);
    }
    static void Show(GameObject[] items,bool enabled)
    {
        if(items!=null)foreach(var go in items)if(go && go.activeSelf!=enabled)go.SetActive(enabled);
    }
    public void RefreshLocal()
    {
        if(!source || !bus)return;
        dirty=false;
        quality=Mathf.Clamp(quality,0,2);
        source.volume=masterVolume;source.loop=loop;source.pitch=playbackSpeed;
        source.spatialBlend=spatialBlend;source.minDistance=minDistance;source.maxDistance=Mathf.Max(minDistance,maxDistance);
        Show(mediumDetails,quality>0);Show(highDetails,quality>1);
        Show(particleRoots,particlesEnabled && quality>0 && !reduceMotion);
        block.SetTexture("_FloraBus",bus);
        block.SetVector("_FloraState",new Vector4(reactionIntensity,reduceMotion?.14f:1,shockwaves && !reduceMotion && quality>0?1:0,quality));
        block.SetFloat("_FloraSpeed",animationSpeed);block.SetFloat("_FloraBrightness",brightness);
        // W = 0 selects the live camera position in the proximity shader.
        block.SetVector("_FloraLocalPlayerPos",Vector4.zero);
        foreach(var x in surfaces)if(x)x.SetPropertyBlock(block);
    }
}