using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Flora
{
    /// Gallery-only grade, isolated from shared assets and project-wide RenderSettings.
    [DisallowMultipleComponent, DefaultExecutionOrder(310)]
    [AddComponentMenu("FLORA/NOIR · lighting and optics")]
    public sealed class FloraNoir : MonoBehaviour
    {
        [Header("01  /  Environmental lighting")]
        [Tooltip("Existing spectral conductor. This component reads its smoothed bands only.")]
        public FloraIris iris;
        public FloraNocturne practicals;
        public Light key;
        [Range(.1f,1.1f),Tooltip("Existing directional light; no new shadow casters.")] public float keyLevel=.46f;
        [Range(.35f,1.7f),Tooltip("Balance the entrance, two wall pools and the flower.")] public float bounce=.98f;
        [Range(.35f,1.6f)] public float softbox=1f;
        [Range(0,1)] public float contact=.71f;
        [Header("02  /  Cinematic exposure")]
        public Volume optics;
        public TonemappingMode tone=TonemappingMode.ACES;
        [Range(-.8f,.8f),Tooltip("Fixed exposure in stops. Never beat modulated.")] public float exposure=.17f;
        [Range(-10,15)] public float contrast=4;
        [Range(-15,15)] public float saturation=4;
        [Range(-12,12)] public float temperature=-2;
        [Header("03  /  Atmosphere")]
        [Range(0,.35f),Tooltip("Distance veil in the gallery surface passes. No full-screen pass.")] public float aerialPerspective=.147f;
        [Range(0,.3f)] public float levelHaze=.062f;
        [Header("04  /  Material properties")]
        [Range(.4f,1.6f)] public float pigment=1.12f;
        [Range(0,1.7f)] public float edgePolish=1.07f;
        [Header("05  /  Emission")]
        [Range(.3f,1.7f)] public float heart=1.14f;
        [Range(0,.8f)] public float bloom=.29f;
        [Range(.60f,1.45f)] public float threshold=.94f;
        [Range(.2f,.7f)] public float scatter=.46f;
        [Header("06  /  Audio reactivity")]
        [Range(0,1.5f)] public float harmony=.9f;
        [Range(.05f,.7f),Tooltip("Additional optical envelope time, seconds.")] public float attack=.125f;
        [Range(.14f,1.4f)] public float decay=.56f;
        [Range(.4f,1)] public float limit=.83f;
        [Header("07  /  Reflection")]
        [Tooltip("A single HDR capture of this installation, not a live render.")] public Cubemap room;
        public ReflectionProbe capture;
        [Range(0,1.2f)] public float reflection=.62f;
        [Header("08  /  Performance")]
        [Tooltip("Bypass the room lookup in Low.")] public bool skipLowReflections=true;
        [Tooltip("Optional desktop-only SMAA; disabled for stereo and Low.")] public bool smoothDesktopEdges;
        public bool postOnLow=true;
        public Vector4 OpticalBands {get; private set;}

        static readonly int Key=Shader.PropertyToID("_NoirFill");
        static readonly int Band=Shader.PropertyToID("_NoirBand");
        static readonly int Glass=Shader.PropertyToID("_NoirGlass");
        static readonly int Mix=Shader.PropertyToID("_NoirMix");
        static readonly int Map=Shader.PropertyToID("_NoirMap");
        Vector4 levels;
        float amplitude;
        Camera eye;
        FloraListeningWalk listening;
        UniversalAdditionalCameraData cameraData;
        AntialiasingMode originalAA;
        AntialiasingQuality originalQuality;
        bool originalPost;
        static readonly int Beat=Shader.PropertyToID("_AudioBeat");
        Vignette vignette;
        Bloom halo;
        Tonemapping tonemap;
        ColorAdjustments grade;
        WhiteBalance balance;
        float oldKey,oldCapture;
        bool bound,started;

        void OnEnable()
        {
            if(!iris||!iris.galleryCamera||!optics||!key)return;
            eye=iris.galleryCamera;
            eye.TryGetComponent(out listening);
            cameraData=eye.GetComponent<UniversalAdditionalCameraData>();
            if(!cameraData)return;
            originalAA=cameraData.antialiasing;originalQuality=cameraData.antialiasingQuality;
            originalPost=cameraData.renderPostProcessing;oldKey=key.intensity;
            oldCapture=capture?capture.intensity:0;
            // profile is Unity's local runtime instance, never the shared asset.
            var p=optics.profile;
            if(!p.TryGet(out halo)||!p.TryGet(out tonemap)||!p.TryGet(out grade)||!p.TryGet(out balance))return;
            if(!p.TryGet(out vignette))vignette=p.Add<Vignette>();
            vignette.intensity.Override(.16f);
            grade.active=balance.active=true;started=true;
            RenderPipelineManager.beginCameraRendering+=Begin;
            RenderPipelineManager.endCameraRendering+=End;
        }
        float Ease(float x,float y,float dt)
        {
            float time=Mathf.Max(.02f,y>x?attack:decay);
            return Mathf.Lerp(x,Mathf.Min(limit,y),1-Mathf.Exp(-dt/time));
        }
        void LateUpdate()
        {
            if(!started||!iris||!iris.manager||!eye)return;
            var m=iris.manager;
            bool low=m.quality==0;
            bool active=m.isActiveAndEnabled&&iris.isActiveAndEnabled&&m.source&&m.IsLive&&
                 !low&&!m.reduceMotion&&m.animationSpeed>0&&m.levels!=null&&m.levels.Length>=12;
            float dt=Mathf.Min(.08f,Time.deltaTime);
            float drive=active?m.reactionIntensity*harmony:0;
            if(active){
                var a=m.levels;
                levels.x=Ease(levels.x,(a[0]*.53f+a[1])*drive,dt);
                levels.y=Ease(levels.y,(a[2]*.78f+a[3]+a[4]*.4f)*drive,dt);
                levels.z=Ease(levels.z,(a[5]*2.3f+a[6]*2.9f+a[9]*.25f)*drive,dt*1.82f);
                levels.w=Ease(levels.w,m.shockwaves?a[7]*drive:0,dt*2.14f);
            }else levels=Vector4.zero;
            // Tint only the final optical signal. Do not feed this bias into
            // the spectral smoothing history, pulse timing or peak detector.
            var optic=levels;
            if(active&&listening)
            {
                float bias=listening.OpticalBias;
                optic.x=Mathf.Min(limit,optic.x*(1-bias));
                optic.z=Mathf.Min(limit,optic.z*(1+bias));
            }
            OpticalBands=optic;
            amplitude=Ease(amplitude,active?m.levels[10]*drive*2.8f:0,dt*.63f);
            float impulse=active&&m.shockwaves?Mathf.Clamp01(Shader.GetGlobalFloat(Beat)*drive):0;
            key.intensity=keyLevel*(1+.16f*impulse);
            vignette.active=!low;
            // Nocturne has already supplied new absolute values earlier this frame.
            if(practicals&&practicals.isActiveAndEnabled&&m.isActiveAndEnabled){
                Gain(practicals.entrance,bounce*.84f);
                Gain(practicals.west,bounce*(.77f+.26f*optic.x));
                Gain(practicals.east,bounce*(.84f+.17f*optic.x));
                Gain(practicals.pool,bounce*(1.10f+.16f*optic.x+.14f*levels.w));
            }
            bool useProbe=room&&(!low||!skipLowReflections);
            if(capture)capture.intensity=useProbe?reflection*.69f:0;
            bool color=iris.palette==FloraIris.Look.Spectrum;
            grade.postExposure.value=exposure;grade.contrast.value=contrast;grade.saturation.value=color?saturation:0;
            balance.temperature.value=color?temperature:0;tonemap.mode.value=tone;
            halo.intensity.value=low?0:bloom*(1+.32f*impulse);halo.scatter.value=scatter;halo.threshold.value=threshold;
            cameraData.renderPostProcessing=originalPost&&(!low||postOnLow);
            bool aa=smoothDesktopEdges&&!low&&!eye.stereoEnabled;
            cameraData.antialiasing=aa?AntialiasingMode.SubpixelMorphologicalAntiAliasing:originalAA;
            cameraData.antialiasingQuality=aa?AntialiasingQuality.Low:originalQuality;
        }
        static void Gain(Light l,float amount){if(l)l.intensity=Mathf.Clamp(l.intensity*amount,0,5.8f);}
        void Begin(ScriptableRenderContext ctx,Camera cam)
        {
            if(cam!=eye||!iris||!iris.manager)return;
            var m=iris.manager;
            bool low=m.quality==0;
            float c=iris.palette==FloraIris.Look.Spectrum?iris.colour:0;
            float env=room&&(!low||!skipLowReflections)?reflection:0;
            if(env>0)Shader.SetGlobalTexture(Map,room);
            Shader.SetGlobalVector(Key,new Vector4(softbox,bounce,edgePolish,1));
            Shader.SetGlobalVector(Band,OpticalBands);
            Shader.SetGlobalVector(Glass,new Vector4(pigment,edgePolish,heart,aerialPerspective+amplitude*levelHaze));
            Shader.SetGlobalVector(Mix,new Vector4(c,env,contact,m.brightness));
            bound=true;
        }
        void End(ScriptableRenderContext ctx,Camera cam){if(bound&&cam==eye)Clear();}
        void Clear()
        {
            Shader.SetGlobalVector(Key,Vector4.zero);Shader.SetGlobalVector(Band,Vector4.zero);
            Shader.SetGlobalVector(Mix,Vector4.zero);Shader.SetGlobalVector(Glass,Vector4.zero);
            Shader.SetGlobalTexture(Map,null);bound=false;
        }
        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering-=Begin;RenderPipelineManager.endCameraRendering-=End;
            if(bound)Clear();
            if(!started)return;
            if(cameraData){cameraData.renderPostProcessing=originalPost;cameraData.antialiasing=originalAA;cameraData.antialiasingQuality=originalQuality;}
            if(key)key.intensity=oldKey;if(capture)capture.intensity=oldCapture;
            if(vignette)vignette.active=false;
            if(halo)halo.intensity.value=0;if(grade)grade.active=false;if(balance)balance.active=false;
            if(tonemap)tonemap.mode.value=TonemappingMode.None;
            started=false;
        }
    }
}
