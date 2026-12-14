#if UNITY_EDITOR && VRC_SDK_VRCSDK3 && UDONSHARP
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UdonSharp;
using UdonSharpEditor;
using VRC.Udon;

public static class FloraAudioSetup
{
    const string Root = "Assets/Flora/";
    const string Settings = Root+"Settings/";
    public const string ProfilePath = Settings+"Flora Channels.asset";
    const string PrefabPath = "Packages/com.llealloo.audiolink/Runtime/AudioLink.prefab";
    public static UdonBehaviour Backing(FloraAudioManager manager) => UdonSharpEditorUtility.GetBackingUdonBehaviour(manager);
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
    static FloraChannelProfile PrepareBus()
    {
        EnsureFolder(Settings);
        var profile=Asset(ProfilePath,()=>ScriptableObject.CreateInstance<FloraChannelProfile>());
        if (profile.channels==null || profile.channels.Length!=12) profile.Defaults();
        profile.parameters=Asset(Settings+"Channel LUT.asset",()=>new Texture2D(12,4,TextureFormat.RGBAFloat,false,true));
        profile.parameters.wrapMode=TextureWrapMode.Clamp; profile.parameters.filterMode=FilterMode.Point;
        var shader=Shader.Find("Hidden/Flora/Envelope");
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Envelope shader unavailable or failed to compile.");
        var material=Asset(Settings+"Envelope.mat",()=>new Material(shader));
        material.shader=shader; material.SetTexture("_Profile",profile.parameters); EditorUtility.SetDirty(material);
        var rt=Asset(Settings+"Audio Bus.renderTexture",()=>new CustomRenderTexture(12,1,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear));
        rt.material=material; rt.doubleBuffered=true; rt.updateMode=CustomRenderTextureUpdateMode.Realtime;
        rt.initializationMode=CustomRenderTextureUpdateMode.OnLoad;
        rt.initializationSource=CustomRenderTextureInitializationSource.TextureAndColor;
        rt.initializationColor=Color.clear; rt.filterMode=FilterMode.Point; rt.wrapMode=TextureWrapMode.Clamp;
        rt.useMipMap=false; rt.autoGenerateMips=false; rt.updatePeriod=0; EditorUtility.SetDirty(rt);
        profile.envelope=rt; profile.Bake(); return profile;
    }
    static UdonSharpBehaviour FindLink(GameObject root)
    {
        foreach (var x in root.GetComponentsInChildren<UdonSharpBehaviour>(true))
            if (x && x.GetType().FullName=="AudioLink.AudioLink") return x;
        return null;
    }
    public static FloraAudioManager Wire(GameObject manager, Material[] targets, AudioClip clip)
    {
        if (!manager) throw new ArgumentNullException(nameof(manager));
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if(!prefab) throw new InvalidOperationException("Install AudioLink via VCC first. Expected " + PrefabPath);
        var bus=PrepareBus();
        var m=manager.GetComponent<FloraAudioManager>();
        if(!m) m=manager.AddUdonSharpComponent<FloraAudioManager>();
        if(!m || !Backing(m)) throw new InvalidOperationException("Compile FloraAudioManager with UdonSharp before building. Check that its UdonSharp Program Asset exists.");
        var src=manager.GetComponent<AudioSource>(); if(!src) src=manager.AddComponent<AudioSource>();
        src.playOnAwake=false; src.dopplerLevel=0; src.volume=m.masterVolume; src.loop=m.loop;
        src.spatialBlend=m.spatialBlend; src.pitch=m.playbackSpeed; src.minDistance=m.minDistance; src.maxDistance=m.maxDistance;
        m.source=src; m.clip=clip ? clip : m.clip ? m.clip : MakeDemo(); src.clip=m.clip;
        m.targets=targets ?? Array.Empty<Material>(); m.analyser=bus.envelope.material;
        if(m.playlist==null) m.playlist=Array.Empty<AudioClip>();
        var link=FindLink(manager);
        if(!link)
        {
            foreach(var other in manager.scene.GetRootGameObjects())
            {
                if(FindLink(other)) throw new InvalidOperationException("This scene already contains AudioLink outside the manager. Move its prefab under Audio Manager before wiring to avoid two global analysers.");
            }
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(prefab,manager.scene);
            obj.transform.SetParent(manager.transform,true); link=FindLink(obj);
        }
        if(!link) throw new InvalidOperationException("No AudioLink.AudioLink proxy found. Check the AudioLink Worlds package and UdonSharp compilation.");
        var serialized=new SerializedObject(link);
        var field=serialized.FindProperty("audioSource");
        if (field==null) throw new InvalidOperationException("Installed AudioLink has no audioSource property.");
        field.objectReferenceValue=src; serialized.ApplyModifiedPropertiesWithoutUndo();
        UdonSharpEditorUtility.CopyProxyToUdon(link);
        PrefabUtility.RecordPrefabInstancePropertyModifications(link);
        m.audioLink=UdonSharpEditorUtility.GetBackingUdonBehaviour(link);
        if(!m.audioLink) throw new InvalidOperationException("AudioLink Udon backing missing.");
        var seeds = new System.Collections.Generic.List<Material>();
        foreach(var material in m.targets)
        {
            if(!material || !material.HasProperty("_FloraBus")) continue;
            int mode = Mathf.RoundToInt(material.GetFloat("_Mode"));
            if(mode==4) seeds.Add(material);
            if(!material.GetTexture("_FloraBus"))
            {
                if(mode==1) Routes(material,0,13,4,6,6,9,7,14);
                if(mode==2) Routes(material,2,6,10,9,7,14,11,14);
                if(mode==3) Routes(material,6,12,9,12,5,9,10,10);
                if(mode==4) Routes(material,1,0,3,4,6,9,5,11);
            }
            material.SetFloat("_ZWrite",mode==2?1:0);
            if(mode==2) material.renderQueue=2001;
            material.SetTexture("_FloraBus",bus.envelope); EditorUtility.SetDirty(material);
        }
        m.seedMaterials=seeds.ToArray();
        EditorUtility.SetDirty(src); EditorUtility.SetDirty(m);
        UdonSharpEditorUtility.CopyProxyToUdon(m); EditorUtility.SetDirty(Backing(m));
        AssetDatabase.SaveAssets(); return m;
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
        var manager=UnityEngine.Object.FindObjectOfType<FloraAudioManager>();
        if(!manager) throw new InvalidOperationException("No active FloraAudioManager in scene.");
        var link = FindLink(manager.gameObject);
        var profile=AssetDatabase.LoadAssetAtPath<FloraChannelProfile>(ProfilePath);
        if(!manager.source || !manager.audioLink || !link || !Backing(manager) || !manager.analyser ||
           !profile || !profile.envelope || !profile.parameters || !profile.envelope.doubleBuffered ||
           profile.envelope.width!=12 || profile.envelope.height!=1 || profile.envelope.material!=manager.analyser ||
           manager.analyser.GetTexture("_Profile")!=profile.parameters ||
           new SerializedObject(link).FindProperty("audioSource").objectReferenceValue!=manager.source)
           throw new InvalidOperationException("Audio wiring, profile or envelope failed inspection.");
        if(!manager.clip) Debug.LogWarning("No primary clip. Playlist or idle behaviour only.");
        if(manager.targets==null || manager.targets.Length==0) throw new InvalidOperationException("No audio targets.");
        foreach(var m in manager.targets)
            if(!m || !m.HasProperty("_FloraBus") || m.GetTexture("_FloraBus")!=profile.envelope || ShaderUtil.ShaderHasError(m.shader))
                throw new InvalidOperationException("Invalid FLORA target material or shader.");
        Debug.Log("FLORA: Audio references pass static inspection. Test Play Mode, SDK Build & Test, and a second client separately.");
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
#endif
