using UnityEngine;

namespace Flora
{
    // A scene-local performance strip. The Audio Manager remains the single song/FFT source.
    [DisallowMultipleComponent, AddComponentMenu("FLORA/Live mix")]
    public sealed class FloraLiveMix : MonoBehaviour
    {
        public FloraAudioManager manager;
        [Header("Silver motes / treble • hi-hat • bass")]
        [Range(0f,2f)] public float air = 1.25f;
        [Range(0f,2f)] public float accent = 1f;
        [Range(0f,2f)] public float drift = .8f;
        [Range(0,12)] public float idle = 4f;
        [Range(0,110)] public float rate = 76f;
        ParticleSystem[] clouds;
        float high, bass, hit, cooldown;

        void Awake()
        {
            if(!manager || manager.particleRoots==null) return;
            clouds=new ParticleSystem[manager.particleRoots.Length];
            for(int i=0;i<clouds.Length;i++)
                if(manager.particleRoots[i]) clouds[i]=manager.particleRoots[i].GetComponent<ParticleSystem>();
        }

        void LateUpdate()
        {
            var m=manager;
            if(!m || clouds==null || m.levels==null || m.levels.Length<12)return;
            bool live=m.isActiveAndEnabled && m.particlesEnabled && !m.reduceMotion && m.quality>0;
            if(!live){ high=bass=hit=cooldown=0;return; }
            var bands=m.levels;
            float dt=Mathf.Min(.08f,Time.deltaTime);
            float energy=Mathf.Clamp01((bands[5]+bands[6]*1.3f+.38f*bands[4])*air*m.reactionIntensity);
            high=Mathf.Lerp(high,energy,1-Mathf.Exp(-dt*(energy>high?16:4)));
            bass=Mathf.Lerp(bass,Mathf.Clamp01(bands[1]*m.reactionIntensity),1-Mathf.Exp(-dt*4));
            float transient=Mathf.Clamp01((bands[9]+bands[8]*.5f+bands[7]*.35f)*accent*m.reactionIntensity);
            cooldown-=dt;
            bool sprinkle=transient>.17f && hit<.17f && cooldown<=0 && m.animationSpeed>0;
            if(sprinkle)cooldown=.28f;
            hit=Mathf.Max(transient,hit*Mathf.Exp(-dt*6));
            float density=m.quality==2?1f:.72f;
            for(int i=0;i<clouds.Length;i++)
            {
                var ps=clouds[i];if(!ps || !ps.gameObject.activeInHierarchy)continue;
                var emission=ps.emission;
                emission.rateOverTimeMultiplier=density*(idle+rate*high+14*hit);
                var main=ps.main;
                main.simulationSpeed=m.animationSpeed*(.76f+.36f*bass);
                var v=ps.velocityOverLifetime;
                v.orbitalYMultiplier=.055f+drift*bass*.16f;
                v.yMultiplier=.032f+drift*bass*.09f;
                if(sprinkle)ps.Emit(m.quality==2?10:6);
            }
        }
    }
}

