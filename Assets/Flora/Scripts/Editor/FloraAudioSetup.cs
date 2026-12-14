using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
public static class FloraAudioSetup
{
    const string Root = "Assets/Flora/";
    const string Settings = Root+"Settings/";
    public const string ProfilePath = Settings+"Flora Channels.asset";
    static T Asset<T>(string path, Func<T> create) where T : UnityEngine.Object
    {
        T a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a) return a;
        if (File.Exists(path)) throw new InvalidOperationException("Asset type mismatch: " + path);
        a = create(); a.name=Path.GetFileNameWithoutExtension(path); AssetDatabase.CreateAsset(a,path); return a;
    }
    static void EnsureFolder(string folder)
    {
        string[] parts=folder.TrimEnd('/').Split('/');
        string parent=parts[0];
        for (int i=1;i<parts.Length;++i)
        {
            if(!AssetDatabase.IsValidFolder(parent+"/"+parts[i])) AssetDatabase.CreateFolder(parent,parts[i]);
            parent+="/"+parts[i];
        }
    }

    public static FloraAudioManager Wire(GameObject manager,Material[] targets,AudioClip clip)
    {
        EnsureFolder(Settings);
        var profile=Asset(ProfilePath,()=>ScriptableObject.CreateInstance<FloraChannelProfile>());
        if(profile.channels==null || profile.channels.Length!=12){profile.Defaults();EditorUtility.SetDirty(profile);}
        AssetDatabase.SaveAssetIfDirty(profile);
        var m=manager.AddComponent<FloraAudioManager>();
        m.profile=profile;
        var src=manager.GetComponent<AudioSource>(); if(!src) src=manager.AddComponent<AudioSource>();
        src.playOnAwake=false; src.dopplerLevel=0; src.volume=m.masterVolume; src.loop=m.loop;
        src.spatialBlend=m.spatialBlend; src.pitch=m.playbackSpeed; src.minDistance=m.minDistance; src.maxDistance=m.maxDistance;
        m.source=src; m.clip=clip ? clip : m.clip ? m.clip : MakeDemo(); src.clip=m.clip;

        m.targets=targets;
        m.playlist=Array.Empty<AudioClip>();
        foreach(var material in m.targets)
        {
            if(!material || !material.HasProperty("_FloraBus")) continue;
            int mode = Mathf.RoundToInt(material.GetFloat("_Mode"));
                if(mode==1) Routes(material,0,13,4,6,6,9,7,14);
                if(mode==2) Routes(material,2,6,10,9,7,14,11,14);
                if(mode==3) Routes(material,6,12,9,12,5,9,10,10);
                if(mode==4) Routes(material,1,0,3,4,6,9,5,11);
            material.SetFloat("_ZWrite",mode==2?1:0);
            if(mode==2) material.renderQueue=2001;

            EditorUtility.SetDirty(material);
        }
        return m;
    }
    static void Routes(Material material,params int[] pairs)
    {
        for(int slot=0;slot<4;slot++)
            material.SetVector("_Route"+slot,new Vector4(pairs[slot*2],pairs[slot*2+1],slot==0?.94f:.62f,0));
    }
    [MenuItem("Tools/FLORA/Audio/Channel meters and settings")]
    public static void OpenChannels()
    {
        Selection.activeObject=AssetDatabase.LoadAssetAtPath<FloraChannelProfile>(ProfilePath);
        if (!Selection.activeObject) Debug.LogWarning("Generate the FLORA world first.");
    }

    [MenuItem("Tools/FLORA/Audio/Check active scene")]
    public static void Validate()
    {
        var m=UnityEngine.Object.FindAnyObjectByType<FloraAudioManager>();
        if(!m || !m.source || !m.profile || m.profile.channels.Length!=12 || m.targets.Length==0)
            throw new InvalidOperationException("Missing FLORA audio components.");
        foreach(var x in m.targets)if(!x || !x.HasProperty("_FloraBus") || ShaderUtil.ShaderHasError(x.shader))
            throw new InvalidOperationException("Missing audio surface or invalid shader.");
        Debug.Log("FLORA audio references OK");
    }
    public static AudioClip MakeDemo()
    {
        EnsureFolder(Root+"Audio");
        const string path=Root+"Audio/Flora - First Light.wav";
        if (!File.Exists(path))
        {
            const int rate=48000, count=rate*16;
            double tau=2.0*Math.PI;
            double[] notes={293.6648,440,587.3295,659.2551,880,659.2551,493.8833,440};
            using(var w=new BinaryWriter(File.Create(path)))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36+count*2);
                w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(rate); w.Write(rate*2); w.Write((short)2); w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write(count*2);
                var rng=new System.Random(1701); double previous=0;
                for(int n=0;n<count;n++)
                {
                    double t=(double)n/rate, beat=t%.5, bar=t%4, hat=t%.25, mid=t%1;
                    double freq=notes[(int)(t*2)%notes.Length];
                    double chime=(Math.Sin(tau*freq*beat)+.25*Math.Sin(tau*freq*2.002*beat)) * Math.Exp(-beat*7) * (1-Math.Exp(-beat*160));
                    double bloom=Math.Sin(tau*73.4162*bar)*Math.Pow(Math.Sin(Math.PI*bar/4),2);
                    double kick=Math.Sin(tau*(48*beat+2.1*(1-Math.Exp(-beat*43))))*Math.Exp(-beat*14);
                    double noise=rng.NextDouble()*2-1, air=(noise-previous)*.5; previous=noise;
                    double v=.19*chime+.20*bloom+.33*kick+.042*air*Math.Exp(-hat*82);
                    if(mid>.5) v+=.07*noise*Math.Exp(-(mid-.5)*31);
                    v*=Math.Min(1,Math.Min(t,16-t)*40);
                    w.Write((short)(Math.Max(-1,Math.Min(1,v))*32767));
                }
            }
        }
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if(!clip) throw new InvalidOperationException("Cannot import "+path);
        return clip;
    }
}
