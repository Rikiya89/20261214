#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Flora;
using Stopwatch = System.Diagnostics.Stopwatch;

// Batch-only preset. Run with -executeMethod FloraPortrait.Run, without -quit.
[InitializeOnLoad, DefaultExecutionOrder(500)]
public sealed class FloraPortrait : MonoBehaviour
{
    const string Pending="Flora.Portrait";
    const int Width=1080, Height=1920, Frames=960, Overlap=24;
    static FloraPortrait(){ EditorApplication.update+=Begin; }

    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Batch mode only");
        EditorApplication.delayCall+=()=>{
            EditorSceneManager.OpenScene("Assets/Flora/Scenes/Flora_World_Exhibition_Textured.unity");
            SessionState.SetBool(Pending,true);
            EditorApplication.EnterPlaymode();
        };
    }

    static void Begin()
    {
        if(!SessionState.GetBool(Pending,false)||!EditorApplication.isPlaying||Time.frameCount<8)return;
        SessionState.SetBool(Pending,false);
        try { Camera.main.gameObject.AddComponent<FloraPortrait>().Prepare(); }
        catch(Exception e){ Debug.LogException(e); EditorApplication.Exit(1); }
    }

    Camera eye;
    FloraWalk walk;
    FloraAudioManager manager;
    RenderTexture target;
    Texture2D pixels;
    FileStream output;
    byte[] bytes;
    int frame=-120;
    readonly Stopwatch clock=new Stopwatch();
    double renderMs,readMs;
    long gc;
    int previous;

    void Prepare()
    {
        eye=GetComponent<Camera>();
        walk=FindAnyObjectByType<FloraWalk>();
        manager=FindAnyObjectByType<FloraAudioManager>();
        string path=AssetDatabase.GetAssetPath(manager.clip);
        if(path!="Assets/Flora/Audio/Flora - First Light.wav")throw new InvalidDataException(path);
        var wav=File.ReadAllBytes(path);
        if(wav.Length!=44+Frames*800*2||BitConverter.ToInt32(wav,24)!=48000||
           BitConverter.ToInt16(wav,22)!=1||BitConverter.ToInt16(wav,34)!=16||
           BitConverter.ToInt16(wav,20)!=1||BitConverter.ToInt32(wav,36)!=0x61746164)
            throw new InvalidDataException("Expected 16s mono 48k PCM16");
        manager.source.Stop();
        manager.exportPcm=new float[Frames*800];
        for(int i=0;i<manager.exportPcm.Length;i++)
            manager.exportPcm[i]=BitConverter.ToInt16(wav,44+i*2)/32768f;
        Time.captureFramerate=60;
        walk.ToggleCapture();
        eye.enabled=false;
        target=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32);
        eye.targetTexture=target;
        pixels=new Texture2D(Width,Height,TextureFormat.RGB24,false);
        bytes=new byte[Width*Height*3];
        Directory.CreateDirectory("Recordings");
        output=new FileStream("Recordings/FirstLight.rgb",FileMode.CreateNew,FileAccess.Write);
        manager.exportSample=(frame+Frames)*800;
        previous=Time.frameCount;
    }

    void LateUpdate()
    {
        if(output==null||previous==Time.frameCount)return;
        try
        {
            if(Time.frameCount!=previous+1)throw new InvalidOperationException("Skipped frame");
            previous=Time.frameCount;
            walk.FrameCapture(frame/60f,!manager.reduceMotion&&manager.quality>0);
            if(frame>=-Overlap)RenderFrame();
            if(++frame==Frames)
            {
                output.Dispose();
                output=null;
                Debug.Log($"PORTRAIT done frames={Frames} submit={renderMs/Frames:F3}ms read={readMs/Frames:F3}ms captureGC={gc}");
                EditorApplication.Exit(0);
                return;
            }
            manager.exportSample=((frame+Frames)%Frames)*800;
        }
        catch(Exception e){ Debug.LogException(e); EditorApplication.Exit(1); }
    }

    void RenderFrame()
    {
        var old=RenderTexture.active;
        long before=GC.GetAllocatedBytesForCurrentThread();
        clock.Restart();
        eye.Render();
        double submit=clock.Elapsed.TotalMilliseconds;
        RenderTexture.active=target;
        pixels.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
        RenderTexture.active=old;
        pixels.GetRawTextureData<byte>().CopyTo(bytes);
        if(frame>=0)
        {
            renderMs+=submit;
            readMs+=clock.Elapsed.TotalMilliseconds-submit;
            gc+=GC.GetAllocatedBytesForCurrentThread()-before;
        }
        output.Write(bytes,0,bytes.Length);
        if(frame%120==0)Debug.Log($"PORTRAIT frame={frame} sample={manager.exportSample} level={Shader.GetGlobalFloat("_AudioLevel")}");
    }

    void OnDestroy()
    {
        output?.Dispose();
        if(target)target.Release();
        if(pixels)Destroy(pixels);
    }
}
#endif
