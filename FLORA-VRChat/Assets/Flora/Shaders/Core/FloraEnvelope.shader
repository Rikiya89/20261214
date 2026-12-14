Shader "Hidden/Flora/Envelope"
{
    Properties
    {
        _Profile("Channel profile", 2D) = "black" {}
        _Sensitivity("Global sensitivity", Range(0,3)) = 1
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex CustomRenderTextureVertexShader
            #pragma fragment frag
            #pragma target 4.5
            #include "UnityCustomRenderTexture.cginc"
            // Intentionally not a Material property: the AudioLink prefab publishes it globally.
            // AudioLink 3.x: 128-wide texture, 4 native band rows; DFT starts on row four.
            Texture2D<float4> _AudioTexture;
            Texture2D<float4> _Profile;
            float _Sensitivity;
            float Band(uint n) { return max(0.0, _AudioTexture.Load(int3(0,n,0)).r); }
            float Energy(float lo, float hi)
            {
                // 24 bins per octave. AudioLink's 24 kHz DFT input cannot resolve >12 kHz.
                float p0=clamp(24.0*log2(max(lo,13.75)/13.75),0.0,234.0);
                float p1=clamp(24.0*log2(max(hi,13.75)/13.75),p0,234.0);
                float peak=0.0, sum=0.0;
                [unroll] for (int s=0; s<12; ++s)
                {
                    int n=(int)round(lerp(p0,p1,(s+.5)/12.0));
                    float raw=max(0.0,_AudioTexture.Load(int3(n%128,4+n/128,0)).g);
                    peak=max(peak,raw); sum+=raw;
                }
                return 0.55*peak+0.45*sum/12.0;
            }
            float4 frag(v2f_customrendertexture i):SV_Target
            {
                int c=min(11,(int)(saturate(i.globalTexcoord.x)*12.0));
                float4 a=_Profile.Load(int3(c,0,0)); // gain, sensitivity, threshold, response
                float4 b=_Profile.Load(int3(c,1,0)); // attack, release, smoothing, min
                float4 d=_Profile.Load(int3(c,2,0)); // max, power, low Hz, high Hz
                float4 f=_Profile.Load(int3(c,3,0)); // enabled, invert, cooldown, transient decay
                if(f.x < .5) return 0;
                float4 prev=tex2Dlod(_SelfTexture2D,float4((c+.5)/12.0,.5,0,0));
                float dt=clamp(unity_DeltaTime.x, .001, .1);
                uint w,h; _AudioTexture.GetDimensions(w,h);
                float energy=0;
                if(w==128 && h>=6)
                {
                    if(c>=10) energy=dot(float4(Band(0),Band(1),Band(2),Band(3)),float4(.34,.28,.23,.15));
                    else energy=Energy(d.z,d.w);
                }
                float raw=saturate(1-exp2(-max(0.0,energy*a.x*a.y*_Sensitivity)));
                bool hit=(c>=7 && c<=9) || c==11;
                float baseline=lerp(prev.b,raw,1-exp(-dt/.095));
                float cooldown=max(0,prev.a-dt);
                float target=saturate((raw-a.z)/max(.001,1-a.z));
                float env=prev.g;
                if(hit)
                {
                    float onset=raw-prev.b;
                    bool gate=onset>a.z && cooldown<=0;
                    target=gate?saturate((onset-a.z)*5.0):0;
                    if(gate) cooldown=f.z;
                }
                // Attack/release envelope then a second one-pole smoothing stage on output.
                float tau=target>env?b.x:(hit?b.y+f.w:b.y);
                env=lerp(env,target,1-exp(-dt/max(.001,tau)));
                float shaped=pow(saturate(env),max(.1,d.y));
                shaped=lerp(shaped,1.0-shaped,saturate(f.y));
                float outValue=lerp(b.w,d.x,saturate(shaped*a.w));
                // Silence removes bias/inversion, too; a stopped sender returns to the idle artwork.
                if(w!=128 || h<6 || (raw<.0001 && env<.0001)) outValue=0;
                float shown=lerp(prev.r,outValue,1-exp(-dt/max(.001,b.z)));
                return float4(saturate(shown),env,baseline,cooldown);
            }
            ENDCG
        }
    }
    Fallback Off
}
