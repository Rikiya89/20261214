using UnityEngine;
using UnityEngine.Rendering;

namespace Flora
{
    /// Camera-scoped palette. A camera without this score always sees the original artwork.
    [DefaultExecutionOrder(210), DisallowMultipleComponent, AddComponentMenu("FLORA/Iris palette")]
    public sealed class FloraIris : MonoBehaviour
    {
        public enum Look { Spectrum, Monochrome }
        [Header("IRIS    /    gallery colour")]
        public Look palette = Look.Spectrum;
        [Range(0,1)] public float colour = 1;
        [Range(0,1.5f)] public float roseAccent = 1;
        public FloraAudioManager manager;
        public Camera galleryCamera;

        [Header("FOLIO    /    architectural finishes")]
        public bool detailedSurfaces = true;
        public Texture2D slateColour, slateNormal, slateRoughness;
        public Texture2D steelNormal, steelRoughness;
        static readonly int FinishId = Shader.PropertyToID("_FloraFinish");
        static readonly int SlateC = Shader.PropertyToID("_FloraSlateAlbedo");
        static readonly int SlateN = Shader.PropertyToID("_FloraSlateNormal");
        static readonly int SlateR = Shader.PropertyToID("_FloraSlateRough");
        static readonly int MetalN = Shader.PropertyToID("_FloraSteelNormal");
        static readonly int MetalR = Shader.PropertyToID("_FloraSteelRough");
        float reference, crest, crown;

        void BindFinish()
        {
            if (!detailedSurfaces || !slateColour || !slateNormal || !slateRoughness ||
                !steelNormal || !steelRoughness)
            {
                Shader.SetGlobalVector(FinishId, Vector4.zero);
                return;
            }
            bool active = manager && manager.isActiveAndEnabled && manager.quality>0 &&
                          !manager.reduceMotion && manager.animationSpeed>0 && manager.reactionIntensity>0;
            Shader.SetGlobalTexture(SlateC, slateColour);
            Shader.SetGlobalTexture(SlateN, slateNormal);
            Shader.SetGlobalTexture(SlateR, slateRoughness);
            Shader.SetGlobalTexture(MetalN, steelNormal);
            Shader.SetGlobalTexture(MetalR, steelRoughness);
            Shader.SetGlobalVector(FinishId,new Vector4(1,active ? crown : 0,
                active ? air : 0,active ? density : 0));
        }

        [Header("CORRESPONDENCE    /    architectural echoes")]
        [Range(0,1.5f)] public float wallGain = 1;
        [Range(0,1.5f)] public float relayGain = 1;
        [Range(1.2f,3)] public float approach = 2.05f;
        public enum Phrase { Quiet, Build, Peak, Release }
        public Phrase Section { get; private set; }
        public Vector4 Transit { get; private set; }
        static readonly int TransitId = Shader.PropertyToID("_FloraTransit");
        float energy, density, timeSinceBeat=4, beat=.49f, wallAge=5, duration, force;
        float wait, after=5, gap=.44f, voice;
        int visiting=-1, pending=-1, singer=-1, step;
        bool audible;
        AudioClip track;

        // One conductor drives the wall, the delayed laser echo and a 3-note cadence.
        // Estimate a short subdivision, not a fixed BPM. No autonomous metronome.
        void Conduct(float dt, bool still, float kick, float level)
        {
            var m=manager;
            bool running=m && m.source && m.source.isPlaying && !AudioListener.pause;
            if(!running || track!=m.source.clip)
            {
                track=running ? m.source.clip : null;
                timeSinceBeat=4; beat=.49f; wallAge=5; pending=singer=-1;
            }
            energy=Ease(energy,running ? level : 0,dt,1.08f,.78f);
            // The sustained energy of the supplied recording reaches 0.46, not
            // the former 0.51. A slow reference keeps hot, compressed songs
            // from pinning Peak while brief drum hits fail the dwell test.
            reference = Ease(reference,energy,dt,.23f,.48f);
            float floorLift = Mathf.Max(0,reference-.39f);
            float enter = Mathf.Min(1.02f,.418f+1.09f*floorLift);
            float leave = .348f+1.04f*floorLift;
            crest = energy>=enter && running ? crest+dt : 0;
            switch(Section)
            {
                case Phrase.Quiet: if(energy>.14f) Section=Phrase.Build; break;
                case Phrase.Build:
                    if(crest>.14f) Section=Phrase.Peak;
                    else if(energy<.09f) Section=Phrase.Release;
                    break;
                case Phrase.Peak:
                    if(energy<leave || !running || (reference>.41f && energy<reference+.006f))
                        Section=Phrase.Release;
                    break;
                case Phrase.Release:
                    if(energy<.052f) Section=Phrase.Quiet;
                    else if(energy>.365f && running) Section=Phrase.Build;
                    break;
            }
            crown=Ease(crown,Section==Phrase.Peak && running ? 1 : 0,dt,3.5f,1.8f);
            float weight=Section==Phrase.Peak ? 1 : Section==Phrase.Build ? .68f :
                         Section==Phrase.Release ? .28f : .13f;
            density=Ease(density,weight,dt,1.9f,1.1f);
            audible=running && !still && m.reactionIntensity>.001f &&
                    m.brightness>.001f && (level>.012f || energy>.055f || kick>.17f);
            if(!audible)
            {
                pending=singer=-1; wallAge=5; Transit=Vector4.zero; return;
            }
            timeSinceBeat+=dt;
            bool beatNow=kick>=.18f && previousKick<.18f && timeSinceBeat>.24f;
            if(beatNow)
            {
                float interval=timeSinceBeat;
                if(interval>.74f && interval<1.5f) interval*=.5f;
                if(interval>=.30f && interval<=.74f) beat=Mathf.Lerp(beat,interval,.37f);
                timeSinceBeat=0;
            }
            wallAge+=dt*m.animationSpeed;
            if(!m.shockwaves || wallGain<=0) wallAge=5;
            else if(beatNow && wallAge>=duration)
            {
                wallAge=0;
                duration=Mathf.Clamp(beat*3.25f,1.28f,1.97f);
                force=Mathf.Clamp01(.67f+kick)*(.44f+.69f*density+.22f*crown);
            }
            float u=Mathf.Clamp01(wallAge/Mathf.Max(.1f,duration));
            float gain=force*wallGain;
            float edge=Mathf.SmoothStep(0,1,Mathf.Clamp01(u/.13f))*
                        Mathf.SmoothStep(1,0,Mathf.InverseLerp(.44f,.68f,u));
            float z=Mathf.Lerp(56.8f,43.3f,Mathf.Clamp01(u/.68f));
            float tail=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.59f,1,u));
            Transit=u<1 ? new Vector4(z,gain*edge,gain*Mathf.Max(0,tail),u) : Vector4.zero;

            after+=dt*m.animationSpeed;
            wait+=dt;
            if(pending>=0 && (beatNow || timeSinceBeat<.11f || wait>.31f))
            {
                singer=pending; pending=-1; after=0; gap=Mathf.Clamp(beat,.36f,.59f);
                voice=(.66f+.34f*density)*Mathf.Clamp01(.58f+level+.26f*kick);
            }
        }

        internal void Listen(int i, int count, float distance)
        {
            if(visiting==i && distance>approach+.65f) visiting=-1;
            if(visiting>=0 || distance>approach || count<3) return;
            visiting=i;
            if(!audible || relayGain<=0) return;
            pending=i; wait=0;
            // Follow the order of the walk; the last pair sends the phrase back.
            step=i+2<count ? 1 : -1;
            singer=-1;
        }

        internal float Echo(int index)
        {
            if(!isActiveAndEnabled || !audible || singer<0) return 0;
            int note=(index-singer)*step;
            if(note<0 || note>2) return 0;
            float u=Mathf.Clamp01((after-note*gap)/(gap*1.29f));
            float x=Mathf.Sin(Mathf.PI*u);
            return Mathf.Clamp01(voice*relayGain*(1-.16f*note)*x*x);
        }

        static readonly int Index = Shader.PropertyToID("_FloraIris");
        Vector4 score;
        Color original;
        bool rendering;
        float low, air, rose, previousKick, hit, delay;

        void OnEnable()
        {
            if (!galleryCamera) galleryCamera = Camera.main;
            if (galleryCamera) original = galleryCamera.backgroundColor;
            RenderPipelineManager.beginCameraRendering += BeforeView;
            RenderPipelineManager.endCameraRendering += AfterView;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeView;
            RenderPipelineManager.endCameraRendering -= AfterView;
            if (rendering) ClearView();
            rendering = false;
            if (galleryCamera) galleryCamera.backgroundColor = original;
        }

        static float Ease(float from, float to, float dt, float attack, float release)
            => Mathf.Lerp(from, to, 1 - Mathf.Exp(-dt * (to > from ? attack : release)));

        // After the manager's Update and before the seed choir's LateUpdate.
        void Update()
        {
            var m = manager;
            float dt = Mathf.Min(.08f, Time.deltaTime);
            bool alive = m && m.isActiveAndEnabled && m.levels != null && m.levels.Length >= 12;
            float gain = alive ? m.reactionIntensity : 0;
            bool still = !alive || m.reduceMotion || m.quality == 0 || m.animationSpeed <= 0;
            var a = alive ? m.levels : null;
            float bass = alive ? Mathf.Clamp01((a[0]*.52f + a[1]*1.2f)*gain) : 0;
            float high = alive ? Mathf.Clamp01((a[5]*2 + a[6]*2.7f + a[9]*.27f)*gain) : 0;
            float kick = alive ? Mathf.Clamp01(a[7]*gain) : 0;
            float rms = alive ? Mathf.Clamp01(a[10]*gain*1.04f + .38f*bass + .08f*high) : 0;
            Conduct(dt, still, kick, rms);
            low = Ease(low, bass, dt, 3.8f, 1.35f);
            air = Ease(air, high, dt, 13f, 3.7f);
            delay -= dt;
            // Short warm silver reflection, never a frame-wide flash or continuous hue cycle.
            if (!still && m.shockwaves && delay <= 0 && previousKick < .18f && kick >= .18f)
            {
                hit = Mathf.Clamp01(.65f + kick);
                delay = 1.36f;
            }
            previousKick = kick;
            hit = still ? 0 : hit * Mathf.Exp(-dt * 4.5f);
            rose = still ? 0 : Ease(rose, hit, dt, 15, 4);
            float amt = palette == Look.Spectrum ? colour : 0;
            score = new Vector4(amt, low * (still ? .18f : 1), air * (still ? .12f : 1),
                Mathf.Clamp01(rose * roseAccent * (.91f+.62f*density+.42f*crown)));
            if (galleryCamera)
                galleryCamera.backgroundColor = Color.Lerp(original, new Color32(8,14,17,255), amt);
        }

        void BeforeView(ScriptableRenderContext context, Camera view)
        {
            if (view != galleryCamera) return;
            rendering = true;
            BindFinish();
            Shader.SetGlobalVector(Index, score);
            Shader.SetGlobalVector(TransitId,wallGain>0 ? Transit : Vector4.zero);
        }

        static void ClearView()
        {
            Shader.SetGlobalVector(Index, Vector4.zero);
            Shader.SetGlobalVector(TransitId, Vector4.zero);
            Shader.SetGlobalVector(FinishId, Vector4.zero);
        }

        void AfterView(ScriptableRenderContext context, Camera view)
        {
            if (view != galleryCamera || !rendering) return;
            ClearView();
            rendering = false;
        }
    }
}
