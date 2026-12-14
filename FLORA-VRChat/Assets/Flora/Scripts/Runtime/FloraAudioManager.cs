#if VRC_SDK_VRCSDK3 && UDONSHARP
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class FloraAudioManager : UdonSharpBehaviour
{
    [Header("01  /  Programme")]
    [Tooltip("Drag a music clip here. It is track zero; playlist entries are additional tracks.")]
    public AudioClip clip;
    public AudioClip[] playlist;
    public AudioSource source;
    [Tooltip("The backing UdonBehaviour of the AudioLink analyser. Uses the same source as playback.")]
    public UdonBehaviour audioLink;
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
    [Tooltip("The tiny feedback material. Select the channel profile in Flora/Settings to edit its controls.")]
    public Material analyser;
    public GameObject[] mediumDetails;
    public GameObject[] highDetails;
    public GameObject[] particleRoots;

    [UdonSynced] private int _track;
    [UdonSynced] private bool _playing;
    [UdonSynced] private double _epoch;
    [UdonSynced] private float _offset;
    [UdonSynced] private bool _ready;
    private bool _started;
    private float _nextCheck;
    private int _appliedQuality = -1;
    private int _appliedTrack = -1;
    private bool _appliedParticles;
    private bool _appliedReduced;
    private float _appliedVolume = -1f;
    private float _appliedSensitivity = -1f;
    private float _appliedReaction = -1f;
    private float _appliedSpeed = -1f;
    private float _appliedBrightness = -1f;
    private bool _appliedWaves;
    private float _nextObserver;
    [HideInInspector] public Material[] seedMaterials;

    private bool LocalOnly() { return !Utilities.IsValid(Networking.LocalPlayer); }
    private bool IsConductor() { return LocalOnly() || Networking.IsOwner(gameObject); }
    private double Now() { if (LocalOnly()) return (double)Time.time; return Networking.GetServerTimeInSeconds(); }
    private float Position()
    {
        if (!_playing) return _offset;
        double elapsed = LocalOnly() ? Now() - _epoch : Networking.CalculateServerDeltaTime(Now(), _epoch);
        return Mathf.Max(0f, _offset + (float)elapsed * Mathf.Clamp(playbackSpeed, 0.5f, 1.5f));
    }
    private int Count() { return 1 + (playlist == null ? 0 : playlist.Length); }
    private AudioClip At(int n)
    {
        if (n == 0) return clip;
        if (playlist == null || n < 1 || n > playlist.Length) return null;
        return playlist[n - 1];
    }
    private int FindTrack(int from, int step, bool wrap)
    {
        int n = Count();
        for (int k = 0; k < n; ++k)
        {
            int i = from + k * step;
            if (wrap) i = (i + n * 2) % n;
            if (i < 0 || i >= n) return -1;
            if (At(i) != null) return i;
        }
        return -1;
    }
    private void Start()
    {
        _started = true;
        if (source != null)
        {
            source.playOnAwake = false;
            source.spatialBlend = Mathf.Clamp01(spatialBlend);
            source.minDistance = Mathf.Max(0.1f, minDistance);
            source.maxDistance = Mathf.Max(source.minDistance + 0.1f, maxDistance);
            source.dopplerLevel = 0f;
            if (audioLink != null) audioLink.SetProgramVariable("audioSource", source);
        }
        RefreshLocal();
        if (!_ready && IsConductor()) Initialise();
        else if (_ready) ApplyTransport(true);
    }
    private void Initialise()
    {
        int valid = FindTrack(0, 1, false);
        _track = Mathf.Max(0, valid); _playing = playOnStart && valid >= 0;
        _offset = 0f; _epoch = Now(); _ready = true; Commit();
    }
    private bool TakeControl()
    {
        if (LocalOnly()) return true;
        if (!Networking.IsOwner(gameObject)) Networking.SetOwner(Networking.LocalPlayer, gameObject);
        return Networking.IsOwner(gameObject);
    }
    private void Commit()
    {
        ApplyTransport(true);
        if (!LocalOnly()) RequestSerialization();
    }
    public override void OnDeserialization()
    {
        if (_started && _ready) ApplyTransport(true);
    }
    public override void OnOwnershipTransferred(VRCPlayerApi player)
    {
        if (_started && !_ready && IsConductor()) Initialise();
    }
    private void ApplyTransport(bool force)
    {
        if (source == null || !_ready) return;
        AudioClip active = At(_track);
        if (active == null || active.length <= 0.01f) { source.Stop(); return; }
        float t = Position();
        if (loop) t = Mathf.Repeat(t, active.length);
        else if (t >= active.length)
        {
            source.Stop();
            if (IsConductor())
            {
                int next = FindTrack(_track + 1, 1, false);
                if (next >= 0) { _track = next; _offset = 0; _epoch = Now(); }
                else { _playing = false; _offset = 0; }
                if (!LocalOnly()) RequestSerialization();
                if (next < 0) return;
                active = At(_track); t = 0f; force = true;
            }
            else return;
        }
        if (source.clip != active || _appliedTrack != _track)
        {
            source.Stop(); source.clip = active; _appliedTrack = _track; force = true;
        }
        source.pitch = Mathf.Clamp(playbackSpeed, 0.5f, 1.5f);
        source.loop = loop;
        if (!_playing) { source.Pause(); return; }
        if (!source.isPlaying) { source.Play(); force = true; }
        float drift = Mathf.Abs(source.time - t);
        if (loop) drift = Mathf.Min(drift, Mathf.Abs(active.length - drift));
        if (force || drift > 0.28f) source.time = Mathf.Clamp(t, 0f, active.length - 0.005f);
    }
    private void Update()
    {
        if (Time.time >= _nextObserver && seedMaterials != null)
        {
            _nextObserver = Time.time + .075f;
            if (!LocalOnly())
            {
                Vector3 head = Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
                Vector4 observer = new Vector4(head.x, head.y, head.z, 1f);
                for (int s = 0; s < seedMaterials.Length; ++s)
                    if (seedMaterials[s] != null) seedMaterials[s].SetVector("_FloraLocalPlayerPos", observer);
            }
        }
        if (Time.time < _nextCheck) return;
        _nextCheck = Time.time + 1f;
        if (_ready) ApplyTransport(false);
        if (_appliedQuality != quality || _appliedReduced != reduceMotion || _appliedVolume != masterVolume ||
            _appliedParticles != particlesEnabled || _appliedReaction != reactionIntensity ||
            _appliedSensitivity != sensitivity || _appliedWaves != shockwaves ||
            _appliedSpeed != animationSpeed || _appliedBrightness != brightness) RefreshLocal();
    }
    public void PlayPause()
    {
        if (!TakeControl()) return;
        if (!_ready || At(_track) == null) { Initialise(); return; }
        _offset = Position();
        if (loop) _offset = Mathf.Repeat(_offset, Mathf.Max(0.01f, At(_track).length));
        _epoch = Now(); _playing = !_playing; Commit();
    }
    private void Skip(int step)
    {
        int n = FindTrack(_track + step, step, true);
        if (n < 0 || !TakeControl()) return;
        _ready = true; _track = n; _epoch = Now(); _offset = 0f; _playing = true; Commit();
    }
    public void NextTrack() { Skip(1); }
    public void PreviousTrack() { Skip(-1); }
    public void VolumeUp() { masterVolume = Mathf.Clamp01(masterVolume + 0.1f); RefreshLocal(); }
    public void VolumeDown() { masterVolume = Mathf.Clamp01(masterVolume - 0.1f); RefreshLocal(); }
    public void ReactionUp() { reactionIntensity = Mathf.Min(2f, reactionIntensity + 0.2f); RefreshLocal(); }
    public void ReactionDown() { reactionIntensity = Mathf.Max(0f, reactionIntensity - 0.2f); RefreshLocal(); }
    public void CycleQuality() { quality = (quality + 1) % 3; RefreshLocal(); }
    public void ToggleMotion() { reduceMotion = !reduceMotion; RefreshLocal(); }
    public void ToggleShockwaves() { shockwaves = !shockwaves; RefreshLocal(); }
    private void Show(GameObject[] items, bool value)
    {
        if (items == null) return;
        for (int i = 0; i < items.Length; ++i) if (items[i] != null) items[i].SetActive(value);
    }
    public void RefreshLocal()
    {
        quality = Mathf.Clamp(quality, 0, 2);
        if (source != null) source.volume = Mathf.Clamp01(masterVolume);
        if (analyser != null) analyser.SetFloat("_Sensitivity", Mathf.Clamp(sensitivity, 0f, 3f));
        Show(mediumDetails, quality > 0); Show(highDetails, quality > 1);
        Show(particleRoots, particlesEnabled && quality > 0 && !reduceMotion);
        if (targets != null)
        {
            for (int i = 0; i < targets.Length; ++i)
            {
                Material m = targets[i];
                if (m == null || !m.HasProperty("_FloraState")) continue;
                m.SetVector("_FloraState", new Vector4(Mathf.Clamp(reactionIntensity, 0f, 2f),
                    reduceMotion ? 0.14f : 1f, shockwaves && !reduceMotion && quality > 0 ? 1f : 0f, quality));
                m.SetFloat("_FloraSpeed", Mathf.Clamp(animationSpeed, 0f, 2f));
                m.SetFloat("_FloraBrightness", Mathf.Clamp(brightness, 0f, 2f));
            }
        }
        _appliedSensitivity = sensitivity; _appliedVolume = masterVolume; _appliedReaction = reactionIntensity;
        _appliedQuality = quality; _appliedReduced = reduceMotion; _appliedParticles = particlesEnabled;
        _appliedWaves = shockwaves; _appliedSpeed = animationSpeed; _appliedBrightness = brightness;
    }
}
#endif
