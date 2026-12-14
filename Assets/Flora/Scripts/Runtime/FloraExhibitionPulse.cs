using UnityEngine;

namespace Flora
{
    // One moving physical ribbon; no feedback passes, no post-process flash.
    public sealed class FloraExhibitionPulse : MonoBehaviour
    {
        public FloraAudioManager audioManager;
        public Transform ribbon;
        public Renderer stroke;
        public Transform[] petals;
        [Range(.15f,2)] public float lifespan=.92f;
        [Range(1,9)] public float radius=7.4f;
        [Range(.01f,1)] public float trigger=.22f;
        [Range(0,.2f)] public float growth=.082f;
        [Range(0,1)] public float silver=.24f;
        Vector3[] rest;
        MaterialPropertyBlock block;
        float age=9,previous,bass;

        void Awake()
        {
            block=new MaterialPropertyBlock();
            rest=new Vector3[petals.Length];
            for(int i=0;i<rest.Length;i++) rest[i]=petals[i].localScale;
            stroke.enabled=false;
        }

        void LateUpdate()
        {
            var m=audioManager;
            if(!m || !m.enabled || m.levels.Length<8)return;
            float dt=Mathf.Min(.08f,Time.deltaTime);
            float target=m.levels[1]*m.reactionIntensity*(m.reduceMotion?.12f:1);
            bass=Mathf.Lerp(bass,target,1-Mathf.Exp(-dt*(target>bass?2.4f:1.42f)*m.animationSpeed));
            for(int i=0;i<rest.Length;i++)
            {
                float s=growth*bass/(1+i*.35f);
                petals[i].localScale=Vector3.Scale(rest[i],new Vector3(1+s,1-.4f*s,1+s));
            }
            float kick=m.levels[7];
            bool enabledWave=m.shockwaves && m.quality>0 && !m.reduceMotion && m.reactionIntensity>.01f;
            age+=dt;
            if(enabledWave && age>=lifespan && previous<trigger && kick>=trigger)age=0;
            if(!enabledWave)age=lifespan;
            previous=kick;
            stroke.enabled=age<lifespan;
            if(!stroke.enabled)return;
            float t=age/lifespan;
            ribbon.localScale=Vector3.one*Mathf.Lerp(.45f,radius,1-(1-t)*(1-t));
            float v=silver*Mathf.Sin(Mathf.PI*t)*Mathf.Clamp01(m.reactionIntensity)*m.brightness;
            block.SetColor("_BaseColor",new Color(v,v,v,1));
            stroke.SetPropertyBlock(block);
        }
    }
}
