using UnityEngine;

namespace Flora
{
    [DisallowMultipleComponent, DefaultExecutionOrder(260)]
    public sealed class FloraMainstage : MonoBehaviour
    {
        public FloraIris conductor;
        public Renderer[] wings;
        public Renderer shafts;
        [Header("IRIS / stage score")]
        [Range(0,1.5f)] public float footlights=1;
        [Range(0,1.5f)] public float bloom=1;
        [Range(0,1.5f)] public float beams=1;
        [Header("EQUINOX / suspended armillaries")]
        public Renderer[] armillaries;
        [Range(0,1)] public float orbitMotion=.82f;
        [Range(0,1.4f)] public float silverRim=.85f;
        public Vector4 Suspension { get; private set; }
        static readonly int Orbit=Shader.PropertyToID("_OrbitSignal");
        float opening, drift, sheen, turn;
        public Vector4 Score { get; private set; }
        static readonly int Signal=Shader.PropertyToID("_StageSignal");
        static readonly int Trim=Shader.PropertyToID("_StageTrim");
        MaterialPropertyBlock state;
        float rise, pulse, air, angle;

        void Awake()=>state=new MaterialPropertyBlock();
        static float Flow(float from,float to,float dt,float attack,float decay)
            => Mathf.Lerp(from,to,1-Mathf.Exp(-dt*(to>from?attack:decay)));
        // Bass opens the cage; mid-register energy advances its shaft. Only the
        // narrow inner bevel collects the highs. Keep still poses in comfort mode.
        void Equinox(FloraAudioManager m,float dt,bool live,float drive)
        {
            if(armillaries==null || armillaries.Length==0)return;
            float[] a=m.levels;
            if(live && orbitMotion>0)
            {
                opening=Flow(opening,Mathf.Clamp01((a[0]*.55f+a[1]*1.44f)*drive),dt,1.75f,1.05f);
                drift=Flow(drift,Mathf.Clamp01((a[2]+a[3]*1.3f+a[4]*.6f)*drive),dt,1.35f,.94f);
                sheen=Flow(sheen,Mathf.Clamp01((a[5]*3.6f+a[6]*1.8f+a[9]*.31f)*drive),dt,6,2.3f);
                turn=Mathf.Repeat(turn+dt*Mathf.Min(1.4f,m.animationSpeed)*orbitMotion*(.21f*drift+.12f*opening),Mathf.PI*2);
            }
            Suspension=new Vector4(opening*orbitMotion,turn,live ? sheen*silverRim : 0,drift*orbitMotion);
            state.SetVector(Orbit,Suspension);
            foreach(var body in armillaries) if(body) body.SetPropertyBlock(state);
        }
        void OnDisable()
        {
            if(shafts) shafts.enabled=false;
            if(armillaries!=null) foreach(var r in armillaries) if(r) r.SetPropertyBlock(null);
            if(wings!=null)foreach(var r in wings) if(r) r.SetPropertyBlock(null);
        }

        void LateUpdate()
        {
            var m=conductor ? conductor.manager : null;
            if(!m||m.levels==null||m.levels.Length<12)return;
            float dt=Mathf.Min(.08f,Time.deltaTime);
            bool playing=conductor.isActiveAndEnabled && m.isActiveAndEnabled && m.source &&
                         m.source.isPlaying && !AudioListener.pause && m.reactionIntensity>.001f;
            bool travel=playing && !m.reduceMotion && m.quality>0 && m.animationSpeed>.001f;
            var s=conductor.Section;
            float strength=s==FloraIris.Phrase.Peak ? 1 : s==FloraIris.Phrase.Build ? .32f :
                s==FloraIris.Phrase.Release ? .09f : 0;
            float drive=playing ? Mathf.Clamp01(m.reactionIntensity*1.24f) : 0;
            rise=Flow(rise,strength*drive,dt,3.1f,1.93f);
            pulse=Flow(pulse,m.shockwaves?drive*m.levels[7]:0,dt,10,4.2f);
            air=Flow(air,drive*Mathf.Clamp01(m.levels[5]*3+m.levels[9]*.62f),dt,11,3);
            if(travel) angle=Mathf.Repeat(angle+dt*m.animationSpeed*(.37f+.36f*rise+.25f*m.levels[1]),Mathf.PI*2);
            Score=new Vector4(travel ? rise : 0,travel ? pulse : 0,travel ? air : 0,angle);
            state.SetVector(Signal,Score);
            state.SetVector(Trim,new Vector4(footlights,bloom,beams,Mathf.Max(0,m.brightness)));
            foreach(var r in wings) if(r)r.SetPropertyBlock(state);
            Equinox(m,dt,travel,drive);
            if(shafts)
            {
                shafts.enabled=travel && beams>0 && rise>.04f;
                if(shafts.enabled)shafts.SetPropertyBlock(state);
            }
        }
    }
}
