using UnityEngine;

namespace Flora
{
    // Four practicals and one deterministic particle score; no extra cameras,
    // no full-screen exposure pulse and no post-processing changes.
    [DisallowMultipleComponent, AddComponentMenu("FLORA/Nocturne")]
    public sealed class FloraNocturne : MonoBehaviour
    {
        public FloraAudioManager manager;
        public Transform[] petals;
        public Light entrance, west, pool, east;
        public ParticleSystem filaments;
        [Header("01  /  Low breath and travelling strike")]
        [Range(0,1.5f)] public float lightGain=1f;
        [Range(.55f,2.5f)] public float travelSeconds=1.12f;
        [Range(.01f,.7f)] public float threshold=.13f;
        [Header("02  /  Ninefold filaments")]
        [Range(.0f,1.6f)] public float threadGain=1f;
        [Range(0,1.5f)] public float turn=.76f;
        [Range(.65f,1.15f)] public float span=1f;
        const int Arms=9, PerArm=64;
        ParticleSystem.Particle[] dots;
        Quaternion[] rest;
        float breath, air, dust, volume, angle, lastKick, age=5f, strength;
        bool reverse, visible;

        void Awake()
        {
            dots=new ParticleSystem.Particle[Arms*PerArm];
            rest=new Quaternion[petals.Length];
            for(int i=0;i<petals.Length;i++)rest[i]=petals[i].localRotation;
        }
        static float Approach(float current,float target,float dt,float attack,float decay)
        {
            return Mathf.Lerp(current,target,1-Mathf.Exp(-dt*(target>current?attack:decay)));
        }
        static float Bell(float d)
        {
            return Mathf.Exp(-d*d);
        }
        static void Set(Light lamp,float target)
        {
            if(lamp) lamp.intensity=Mathf.Clamp(target,0f,5.8f);
        }
        void OnDisable()
        {
            if(filaments)filaments.Clear();
            if(rest!=null)for(int i=0;i<rest.Length;i++)if(petals[i])petals[i].localRotation=rest[i];
            Set(entrance,0);Set(west,0);Set(pool,0);Set(east,0);
        }
        void LateUpdate()
        {
            var m=manager;
            if(!m || m.levels==null || m.levels.Length<12)return;
            var a=m.levels;
            float dt=Mathf.Min(.075f,Time.deltaTime);
            float gain=m.isActiveAndEnabled?m.reactionIntensity:0;
            bool motion=!m.reduceMotion && m.animationSpeed>0;
            bool detail=motion && m.quality>0;
            float low=Mathf.Clamp01((a[0]*.56f+a[1]*1.06f)*gain);
            float high=Mathf.Clamp01((a[5]*1.7f+a[6]*2.5f)*gain);
            breath=Approach(breath,low,dt,4.2f,1.45f);
            volume=Approach(volume,Mathf.Clamp01(a[10]*gain*2.4f),dt,7,2);
            air=Approach(air,high,dt,17,4.2f);
            dust=Approach(dust,Mathf.Clamp01((a[9]+a[8]*.65f)*gain),dt,21,7.8f);
            float kick=Mathf.Clamp01(Mathf.Max(a[7],a[11]*.54f)*gain);
            age+=dt*m.animationSpeed;
            if(!detail || !m.shockwaves || gain<.001f)age=5;
            else if(age>=travelSeconds && lastKick<threshold && kick>=threshold)
            {
                reverse=!reverse;age=0;strength=Mathf.Clamp01(.48f+kick);
            }
            lastKick=kick;
            float q=Mathf.Clamp01(age/Mathf.Max(.5f,travelSeconds));
            float arc=Mathf.Sin(Mathf.PI*q)*strength;
            float left=arc*Bell((q-.23f)*5.2f);
            float right=arc*Bell((q-.77f)*5.2f);
            float central=arc*Bell((q-.5f)*5.2f);
            float active=m.reduceMotion?.14f:1f;
            float multiplier=lightGain*m.brightness;
            Set(entrance,multiplier*(.09f+.3f*breath*active));
            Set(west,multiplier*(.18f+.83f*breath*active+4.2f*(reverse?right:left)));
            Set(pool,multiplier*(.54f+2.8f*breath*active+1.6f*central));
            Set(east,multiplier*(.18f+.83f*breath*active+4.2f*(reverse?left:right)));
            if(motion)angle+=dt*m.animationSpeed*turn*(.018f*volume+.09f*breath+.08f*air);
            for(int i=0;i<rest.Length;i++)
                if(petals[i])petals[i].localRotation=rest[i]*Quaternion.AngleAxis(Mathf.Rad2Deg*angle*(i==1?-.85f:i==2?1.22f:.35f),Vector3.up);
            if(!filaments)return;
            if(!detail || !m.particlesEnabled || threadGain<=0 || m.brightness<=0)
            {
                if(visible)filaments.Clear();
                visible=false;
                return;
            }
            int steps=m.quality==2?PerArm:44;
            int count=0;
            // Time-separated glissandi along nine logarithmic curls, not a random box emitter.
            float envelope=threadGain*m.brightness;
            for(int j=0;j<Arms;j++)
            {
                float ray=j*(Mathf.PI*2/Arms)+angle+.22f;
                float accent=.5f+.5f*Mathf.Sin(angle*9+j*(Mathf.PI*2/3));
                for(int i=0;i<steps;i++)
                {
                    float t=(i+.5f)/steps;
                    float approach=Bell((t-q)*11f)*arc;
                    float bend=ray-.5f+1.37f*t+.28f*breath*Mathf.Sin(t*3.14f);
                    float r=(1.55f+4.85f*t+.29f*approach+.23f*breath)*span;
                    float lift=.54f+.35f*Mathf.Sin(5*t+ray*3)+.6f*approach;
                    float tail=Mathf.Sin(Mathf.PI*t);
                    float spark=(i%7==j%7)?1f:.28f;
                    float v=(.005f+volume*.32f+air*(.36f+.64f*accent)+dust*.76f*spark+approach*.84f)*tail;
                    float alpha=Mathf.Clamp01(v*envelope*(.68f+.32f*spark));
                    if(alpha<.025f)continue;
                    ref var dot=ref dots[count++];
                    dot.position=new Vector3(r*Mathf.Sin(bend),lift,r*Mathf.Cos(bend));
                    dot.startSize=.048f+.052f*spark+.055f*air+.072f*approach+.042f*dust;
                    dot.startColor=new Color32(255,255,255,(byte)(alpha*255));
                    dot.startLifetime=dot.remainingLifetime=10;
                    dot.randomSeed=(uint)(1+j*PerArm+i);
                }
            }
            filaments.SetParticles(dots,count);
            visible=true;
        }
    }
}

