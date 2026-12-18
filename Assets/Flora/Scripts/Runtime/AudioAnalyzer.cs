using System;
using UnityEngine;

// One mono window for both inputs. Microphone samples never enter the output mixer.
public sealed class AudioAnalyzer
{
    public const int Size=2048;
    public readonly float[] samples=new float[Size];
    readonly float[] real=new float[Size], imaginary=new float[Size], window=new float[Size];
    readonly float[] cos=new float[Size/2], sin=new float[Size/2], previous=new float[Size/2];
    readonly int[] reversed=new int[Size], edges=new int[9];
    readonly float[] peaks=new float[9], envelopes=new float[9];
    readonly Vector4[] bands=new Vector4[2];
    readonly float[] history=new float[12], hold=new float[12], refractory=new float[12], smooth=new float[12];
    float mean, variance, cooldown, beat;
    int rate;
    static readonly int Level=Shader.PropertyToID("_AudioLevel"), Bass=Shader.PropertyToID("_AudioBass"),
        Mid=Shader.PropertyToID("_AudioMid"), High=Shader.PropertyToID("_AudioHigh"),
        Beat=Shader.PropertyToID("_AudioBeat"), Bands=Shader.PropertyToID("_AudioBands");

    public AudioAnalyzer()
    {
        for(int i=0;i<Size;i++)
        {
            float x=2*Mathf.PI*i/(Size-1);
            window[i]=.35875f-.48829f*Mathf.Cos(x)+.14128f*Mathf.Cos(2*x)-.01168f*Mathf.Cos(3*x);
            for(int bit=1;bit<Size;bit<<=1)
                reversed[i]=2*reversed[i]+((i&bit)!=0?1:0);
            if(i>=Size/2)continue;
            cos[i]=Mathf.Cos(2*Mathf.PI*i/Size);
            sin[i]=-Mathf.Sin(2*Mathf.PI*i/Size);
        }
    }

    static void Clear(float[] values)=>Array.Clear(values,0,values.Length);
    public void Reset(float[] levels)
    {
        Clear(previous); Clear(peaks); Clear(envelopes); Clear(levels);
        Clear(history); Clear(hold); Clear(refractory); Clear(smooth);
        mean=variance=cooldown=beat=0;
    }

    // In-place radix-2 FFT with precomputed bit reversal and twiddle factors.
    void Transform()
    {
        Clear(imaginary);
        for(int i=0;i<Size;i++)real[reversed[i]]=samples[i]*window[i];
        for(int half=1;half<Size;half*=2)
        {
            int step=Size/(2*half);
            for(int start=0;start<Size;start+=2*half)
            for(int i=start,k=0;i<start+half;i++,k+=step)
            {
                int j=i+half;
                float r=real[j]*cos[k]-imaginary[j]*sin[k];
                float im=real[j]*sin[k]+imaginary[j]*cos[k];
                real[j]=real[i]-r; imaginary[j]=imaginary[i]-im;
                real[i]+=r; imaginary[i]+=im;
            }
        }
    }

    static float Follow(float previous,float value,float dt,float tau) =>
        Mathf.Lerp(previous,value,1-Mathf.Exp(-dt/Mathf.Max(.0001f,tau)));

    float Energy(int first,int end)
    {
        float sum=0;
        for(int i=first;i<end;i++)sum+=previous[i]*previous[i];
        return Mathf.Sqrt(sum);
    }

    void Normalize(int index,float value,float dt,AudioAnalysisPreset p)
    {
        if(value<p.silenceFloor)value=0;
        peaks[index]=Mathf.Clamp(Mathf.Max(value,peaks[index]*Mathf.Exp(-dt/p.peakRelease)),p.peakFloor,1);
        // A shared reference keeps leakage from normalizing as strongly as the main tone.
        float reference=index==8?peaks[index]:Mathf.Lerp(peaks[index],peaks[8],.6f);
        float target=Mathf.Clamp01(value/reference);
        envelopes[index]=Follow(envelopes[index],target,dt,target>envelopes[index]?p.attack:p.release);
    }

    public void Process(int sampleRate,float dt,AudioAnalysisPreset p,FloraChannelProfile profile,float sensitivity,float[] levels)
    {
        float bins=(float)Size/sampleRate;
        if(rate!=sampleRate)
        {
            Reset(levels);
            rate=sampleRate;
            float top=Mathf.Min(20000,sampleRate*.5f);
            for(int i=0;i<=8;i++)
                edges[i]=Mathf.Clamp(Mathf.CeilToInt(20*bins*Mathf.Pow(top/20,i/8f)),1,Size/2);
        }
        float rms=0;
        for(int i=Size-512;i<Size;i++)rms+=samples[i]*samples[i];
        rms=Mathf.Sqrt(rms/512);
        Transform();
        float flux=0;
        for(int i=1;i<Size/2;i++)
        {
            float magnitude=Mathf.Sqrt(real[i]*real[i]+imaginary[i]*imaginary[i])/Size;
            float rise=Mathf.Max(0,magnitude-previous[i]);
            flux+=rise*rise;
            previous[i]=magnitude;
        }
        Normalize(8,rms*sensitivity,dt,p);
        for(int i=0;i<8;i++)Normalize(i,3*Energy(edges[i],edges[i+1])*sensitivity,dt,p);

        flux=Mathf.Sqrt(flux)*3*sensitivity;
        float threshold=Mathf.Max(p.fluxFloor,mean+p.deviations*Mathf.Sqrt(variance));
        cooldown-=dt;
        beat*=Mathf.Exp(-dt/p.decay);
        if(rms>p.silenceFloor && flux>threshold && cooldown<=0)
        {
            beat=1;
            cooldown=p.cooldown;
        }
        float delta=flux-mean;
        mean=Follow(mean,flux,dt,p.historySeconds);
        variance=Follow(variance,delta*delta,dt,p.historySeconds);
        // Keep authored ranges, percussion and the legacy RMS beat independent.
        for(int i=0;i<12;i++)
        {
            var c=profile.channels[i];
            float raw=rms;
            if(i<10)
            {
                int first=Mathf.Clamp(Mathf.RoundToInt(c.fromHz*bins),1,Size/2-1);
                int end=Mathf.Clamp(Mathf.CeilToInt(c.toHz*bins),first+1,Size/2);
                raw=3*Energy(first,end);
            }
            raw*=c.gain*c.sensitivity*sensitivity;
            if(i>=7 && i!=10)
            {
                float transient=Mathf.Max(0,raw-history[i]*1.18f);
                history[i]=Follow(history[i],raw,dt,.145f);
                refractory[i]-=dt;
                hold[i]*=Mathf.Exp(-dt/Mathf.Max(.001f,c.decaySeconds));
                if(transient>c.threshold && refractory[i]<=0)
                {
                    hold[i]=Mathf.Clamp01((transient-c.threshold)*3f);
                    refractory[i]=c.cooldownSeconds;
                }
                raw=hold[i];
            }
            else raw=Mathf.Max(0,raw-c.threshold);
            float target=Mathf.Pow(Mathf.Clamp01(raw),c.responseExponent);
            if(c.invert)target=1-target;
            target=Mathf.Clamp01(Mathf.Lerp(c.minimum,Mathf.Max(c.minimum,c.maximum),target)*c.responseIntensity);
            smooth[i]=Follow(smooth[i],target,dt,target>smooth[i]?c.attackSeconds:c.releaseSeconds);
            levels[i]=c.enabled?Follow(levels[i],smooth[i],dt,c.smoothingSeconds):0;
        }
    }

    public void Publish()
    {
        var e=envelopes;
        bands[0]=new Vector4(e[0],e[1],e[2],e[3]);
        bands[1]=new Vector4(e[4],e[5],e[6],e[7]);
        Shader.SetGlobalVectorArray(Bands,bands);
        Shader.SetGlobalFloat(Level,e[8]);
        Shader.SetGlobalFloat(Bass,Mathf.Max(e[0],Mathf.Max(e[1],e[2])));
        Shader.SetGlobalFloat(Mid,Mathf.Max(e[3],Mathf.Max(e[4],e[5])));
        Shader.SetGlobalFloat(High,Mathf.Max(e[6],e[7]));
        Shader.SetGlobalFloat(Beat,beat);
    }
}
