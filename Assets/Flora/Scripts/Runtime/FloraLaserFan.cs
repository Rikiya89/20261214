using UnityEngine;

namespace Flora
{
    // Drive the whole stage from one property block. No scene lights, renderer features,
    // per-beam objects or managed per-frame arrays are required.
    [DisallowMultipleComponent, RequireComponent(typeof(MeshRenderer),typeof(MeshFilter))]
    public sealed class FloraLaserFan : MonoBehaviour
    {
        public FloraAudioManager manager;
        [Header("Silver fans / theatrical light")]
        [Range(0,1.5f)] public float intensity=.94f;
        [Range(0,1)] public float idle=.18f;
        [Range(0,1)] public float sweep=.83f;
        [Range(.65f,2)] public float width=1f;
        [Range(.5f,1.8f)] public float travel=.86f;
        [Range(.05f,.55f)] public float trigger=.15f;
        [Range(0,1.5f)] public float treble=1.08f;
        MeshRenderer fan;
        MaterialPropertyBlock block;
        static readonly int Trace=Shader.PropertyToID("_Trace");
        static readonly int Mix=Shader.PropertyToID("_Mix");
        static readonly int Cue=Shader.PropertyToID("_Cue");
        static readonly int Gain=Shader.PropertyToID("_Gain");
        float bass, high, attack, age=4f, previous, pending;
        bool flip;
        void Awake(){fan=GetComponent<MeshRenderer>();block=new MaterialPropertyBlock();}
        void OnDisable(){if(fan){fan.enabled=false;fan.SetPropertyBlock(null);}}

        void LateUpdate()
        {
            var m=manager;
            bool enabledShow=m && m.enabled && !m.reduceMotion && m.quality>0 && m.brightness>.001f && intensity>.001f;
            if(!enabledShow || m.levels==null || m.levels.Length<12)
            {
                if(fan.enabled)fan.enabled=false;
                age=4; bass=high=attack=previous=0;return;
            }
            float dt=Mathf.Min(Time.deltaTime,.075f)*m.animationSpeed;
            var a=m.levels;
            float low=Mathf.Clamp01((a[1]*.91f+a[0]*.45f)*m.reactionIntensity);
            float air=Mathf.Clamp01((a[5]+1.94f*a[6]+1.1f*a[9])*treble*m.reactionIntensity);
            bass=Mathf.Lerp(bass,low,1-Mathf.Exp(-dt*(low>bass?4.3f:2.5f)));
            high=Mathf.Lerp(high,air,1-Mathf.Exp(-dt*(air>high?15:5.2f)));
            float kick=Mathf.Clamp01(Mathf.Max(a[7],.58f*a[11])*m.reactionIntensity);
            age+=dt;
            bool live=m.shockwaves && m.animationSpeed>.001f && m.reactionIntensity>.001f;
            if(!live)age=4;
            else if(age>=travel && kick>=trigger && previous<trigger)
            {
                age=0;flip=!flip;pending=Mathf.Clamp01(.55f+kick);
            }
            previous=kick;
            float t=Mathf.Clamp01(age/Mathf.Max(.5f,travel));
            attack=Mathf.Max(0,Mathf.Sin(t*Mathf.PI))*pending;
            // Soft left/right delay: the fans never turn on across the whole frame at once.
            float offset=(t-.5f)*(flip?-1:1);
            float left=attack*Mathf.Exp(-13*(offset+.17f)*(offset+.17f));
            float right=attack*Mathf.Exp(-13*(offset-.17f)*(offset-.17f));
            block.SetVector(Trace,new Vector4(t,flip?1:-1,pending,attack));
            block.SetVector(Mix,new Vector4(bass,high,left,right));
            block.SetVector(Cue,new Vector4(sweep,width,idle,m.quality));
            block.SetFloat(Gain,intensity*m.brightness);
            fan.SetPropertyBlock(block);
            if(!fan.enabled)fan.enabled=true;
        }
    }
}

