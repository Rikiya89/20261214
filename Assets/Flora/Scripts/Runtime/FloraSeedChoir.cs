using UnityEngine;

namespace Flora
{
    [DisallowMultipleComponent,AddComponentMenu("FLORA/Seed choir")]
    public sealed class FloraSeedChoir : MonoBehaviour
    {
        public FloraAudioManager manager;
        public Transform observer;
        public MeshRenderer[] seeds;
        [Range(1.5f,6)] public float reach=4.25f;
        [Range(0,2)] public float response=1.35f;
        [Range(0,1.5f)] public float glow=1f;
        [Range(0,1)] public float opening=.9f;
        static readonly int Score=Shader.PropertyToID("_Score");
        static readonly int Power=Shader.PropertyToID("_Power");
        static readonly int Relay = Shader.PropertyToID("_Relay");
        FloraIris conductor;
        float[] envelope;
        float phase;
        MaterialPropertyBlock block;

        void Awake()
        {
            conductor=GetComponentInParent<FloraIris>();
            block=new MaterialPropertyBlock();
            envelope=new float[seeds.Length];
        }
        void OnDisable()
        {
            if(seeds!=null)foreach(var r in seeds)if(r)r.SetPropertyBlock(null);
        }
        void LateUpdate()
        {
            var m=manager;
            if(!observer || !m || m.levels==null || m.levels.Length<12)return;
            var a=m.levels;
            float dt=Mathf.Min(Time.deltaTime,.08f);
            bool still=m.reduceMotion || m.quality==0;
            if(!still)phase+=dt*m.animationSpeed;
            var eye=observer.position;
            for(int i=0;i<seeds.Length && i<envelope.Length;i++)
            {
                var r=seeds[i]; if(!r)continue;
                var t=r.transform;
                float dist=Vector3.Distance(t.TransformPoint(0,1.12f,0),eye)/Mathf.Max(.01f,t.lossyScale.y);
                float near=Mathf.SmoothStep(0,1,Mathf.InverseLerp(reach,.9f,dist));
                // Alternating mid, upper mid and high voices, softened independently.
                float band=a[3+i%3]*1.61f+a[4]*.69f+a[8]*.23f;
                float target=m.isActiveAndEnabled?Mathf.Clamp01(band*response*m.reactionIntensity):0;
                float speed=target>envelope[i]?10f:2.8f;
                envelope[i]=Mathf.Lerp(envelope[i],target,1-Mathf.Exp(-dt*speed));
                float energy=envelope[i]*(still?.16f:1f);
                if(conductor && conductor.isActiveAndEnabled)
                    conductor.Listen(i,seeds.Length,dist);
                float note=conductor && !still ? conductor.Echo(i) : 0;
                float lift=still?0:opening*Mathf.Min(1,.12f+.48f*near+.4f*energy+.32f*note);
                block.SetFloat(Relay,note);
                block.SetVector(Score,new Vector4(near,energy,lift,phase*.43f+i*2.39996f));
                block.SetFloat(Power,glow*m.brightness);
                r.SetPropertyBlock(block);
            }
        }
    }
}

