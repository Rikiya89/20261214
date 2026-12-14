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
    readonly float[] spectrum=new float[2048], samples=new float[512], history=new float[12], hold=new float[12],
        refractory=new float[12], smooth=new float[12];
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
        Seek(0,1,playOnStart);
    }
    void OnDestroy(){if(bus)Destroy(bus);}
    void OnValidate(){dirty=true;}
    void OnDisable(){if(source && playing)source.Pause();}
    void OnEnable(){if(source && playing)source.UnPause();}
    void Seek(int candidate,int step,bool start)
    {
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
        if(!source || !song)return;
        clip=song;
        Seek(0,1,true);
    }
    public void PlayPause()
    {
        if(source.isPlaying){source.Pause();paused=true;playing=false;}
        else if(paused){source.UnPause();playing=true;paused=false;}
        else Seek(track,1,true);
    }
    public void NextTrack()=>Seek(track+1,1,true);
    public void PreviousTrack()=>Seek(track-1,-1,true);
    void Update()
    {
        if(dirty) RefreshLocal();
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
    static float Follow(float previous,float value,float dt,float tau) =>
        Mathf.Lerp(previous,value,1-Mathf.Exp(-dt/Mathf.Max(.0001f,tau)));
    void Analyse()
    {
        float dt=Mathf.Clamp(Time.unscaledDeltaTime,.0001f,.1f);
        bool live=source.isPlaying;
        float rms=0;
        if(live)
        {
            source.GetSpectrumData(spectrum,0,FFTWindow.BlackmanHarris);
            source.GetOutputData(samples,0);
            for(int i=0;i<samples.Length;i++)rms+=samples[i]*samples[i];
            rms=Mathf.Sqrt(rms/samples.Length);
        }
        float bins=2f*spectrum.Length/Mathf.Max(1,AudioSettings.outputSampleRate);
        for(int i=0;i<12;i++)
        {
            var c=profile.channels[i];
            float raw=rms;
            if(i<10)
            {
                int first=Mathf.Clamp(Mathf.RoundToInt(c.fromHz*bins),1,spectrum.Length-1);
                int end=Mathf.Clamp(Mathf.CeilToInt(c.toHz*bins),first+1,spectrum.Length);
                float energy=0;
                if(live)for(int j=first;j<end;j++)energy+=spectrum[j]*spectrum[j];
                raw=Mathf.Sqrt(energy)*3f;
            }
            raw*=c.gain*c.sensitivity*sensitivity;
            if(i>=7 && i!=10)
            {
                // Positive short-term spectral energy flux over a moving noise floor.
                float transient=Mathf.Max(0,raw-history[i]*1.18f);
                history[i]=Follow(history[i],raw,dt,.145f);
                refractory[i]-=dt;
                hold[i]*=Mathf.Exp(-dt/Mathf.Max(.001f,c.decaySeconds));
                if(transient>c.threshold && refractory[i]<=0)
                {
                    hold[i]=Mathf.Clamp01((transient-c.threshold)*3f);
                    refractory[i]=c.cooldownSeconds;
                }
                raw=hold[i];
            }
            else raw=Mathf.Max(0,raw-c.threshold);
            float target=Mathf.Pow(Mathf.Clamp01(raw),c.responseExponent);
            if(c.invert)target=1-target;
            target=Mathf.Clamp01(Mathf.Lerp(c.minimum,Mathf.Max(c.minimum,c.maximum),target)*c.responseIntensity);
            smooth[i]=Follow(smooth[i],target,dt,target>smooth[i]?c.attackSeconds:c.releaseSeconds);
            levels[i]=c.enabled?Follow(levels[i],smooth[i],dt,c.smoothingSeconds):0;
            pixels[i]=new Color(levels[i],0,0,1);
        }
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