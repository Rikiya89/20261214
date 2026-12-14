using UnityEngine;

namespace Flora
{
    /// Listener insert, downstream of the programme's FFT. In this gallery the
    /// programme is the sole source. Set Bypass Listener Effects on any future
    /// source (UI, voice, etc.) which should not share the room's timbre.
    [DisallowMultipleComponent, RequireComponent(typeof(AudioListener))]
    [AddComponentMenu("FLORA/Listening Walk"), DefaultExecutionOrder(290)]
    public sealed class FloraListeningWalk : MonoBehaviour
    {
        public enum ListeningMode { Walk, Bypass }
        [Header("01  /  Sound   ·   left bass, centre dry, right detail")]
        [Tooltip("Walk with A / D in room 4. Bypass fades back to the original mix.")]
        public ListeningMode mode;
        [Range(0,12), Tooltip("Maximum attenuation of the opposite frequency range in dB. No gain boost.")]
        public float depthDb=8;
        [Range(240,1100), Tooltip("Crossover frequency shared by the two complementary shelves.")]
        public float pivotHz=520;
        [Range(.045f,.35f), Tooltip("Time constant in seconds for sample-by-sample transitions.")]
        public float glide=.095f;

        [Header("02  /  Resonance Core   ·   gallery metres")]
        [Tooltip("Static gallery frame, not the rotating head or player.")] public Transform gallery;
        [Range(.25f,3)] public float neutralRadius=1.15f;
        [Range(3.25f,11)] public float fullAt=5.6f;
        [Tooltip("Start / end of the listening room on the gallery's Z axis.")] public Vector2 limits=new Vector2(32,59);
        [Range(.5f,5)] public float doorwayFade=3;
        [Header("03  /  Light")]
        [Range(0,.45f), Tooltip("Optional bias on low light and silver reflections only. The source FFT and choreography stay dry.")]
        public float lightAccent=.34f;

        // Main thread publishes only scalar targets. Histories and mix belong
        // to the audio thread. Never touch transforms or allocate in the callback.
        readonly float[] history=new float[8];
        volatile float target, coefficient, slew, heard;
        volatile int reset;
        int processedReset, previousChannels;
        float mix, filter;
        public float Side => heard;
        public float OpticalBias => isActiveAndEnabled ? heard*lightAccent : 0;

        void OnEnable()
        {
            Configure();
            target=0;
            reset++;
            AudioSettings.OnAudioConfigurationChanged+=AudioChanged;
        }

        void OnDisable()
        {
            target=0;
            AudioSettings.OnAudioConfigurationChanged-=AudioChanged;
        }

        void AudioChanged(bool changed) { Configure(); reset++; }

        void Configure()
        {
            int rate=Mathf.Max(8000,AudioSettings.outputSampleRate);
            float g=Mathf.Tan(Mathf.PI*Mathf.Clamp(pivotHz,240,1100)/rate);
            coefficient=g/(1+g);
            slew=1-Mathf.Exp(-1/(rate*Mathf.Clamp(glide,.045f,.35f)));
        }

        void LateUpdate()
        {
#if UNITY_EDITOR
            Configure(); // Live tuning, including while paused.
#endif
            if(mode!=ListeningMode.Walk||!gallery||depthDb<=0) { target=0;return; }
            Vector3 p=gallery.InverseTransformPoint(transform.position);
            float reach=Mathf.InverseLerp(neutralRadius,Mathf.Max(fullAt,neutralRadius+.1f),Mathf.Abs(p.x));
            float edge=Mathf.Clamp01(Mathf.Min(p.z-limits.x,limits.y-p.z)/Mathf.Max(doorwayFade,.1f));
            float cut=1-Mathf.Pow(10,-Mathf.Clamp(depthDb,0,12)/20f);
            target=Mathf.Sign(p.x)*cut*reach*reach*(3-2*reach)*edge*edge*(3-2*edge);
        }

        void OnAudioFilterRead(float[] data,int channels)
        {
            if(channels<1||channels>history.Length)return;
            float goal=target, step=slew, pole=coefficient;
            int revision=reset;
            if(previousChannels!=channels || processedReset!=revision)
            {
                previousChannels=channels; processedReset=revision;
                for(int c=0;c<history.Length;c++)history[c]=0;
                mix=0; filter=pole;
            }
            if(goal==0 && mix==0) { heard=0; filter=pole;return; }
            for(int i=0;i<data.Length;i+=channels)
            {
                mix+=(goal-mix)*step;
                filter+=(pole-filter)*step;
                // TPT one-pole lowpass and its complementary highpass. Subtract
                // only the unwanted component: either side never adds band gain.
                float lowCut=mix>0?mix:0, highCut=mix<0?-mix:0;
                for(int c=0;c<channels;c++)
                {
                    float dry=data[i+c];
                    float d=(dry-history[c])*filter;
                    float low=history[c]+d;
                    history[c]=low+d;
                    float wet=dry-lowCut*low-highCut*(dry-low);
                    // A phase shift can change instantaneous peaks despite gain <= 1.
                    data[i+c]=wet>1?1:wet< -1?-1:wet;
                }
            }
            if(goal==0 && mix<.00001f && mix>-.00001f)mix=0;
            for(int c=0;c<channels;c++)
                if(history[c]<1e-20f&&history[c]>-1e-20f || mix==0)history[c]=0;
            heard=mix;
        }
    }
}

