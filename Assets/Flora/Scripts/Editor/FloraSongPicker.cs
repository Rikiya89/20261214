using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

[CustomEditor(typeof(FloraAudioManager))]
// Clean must abort and dispose the preview request before clearing its static reference.
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
public sealed class FloraSongPicker : Editor
{
    const string Menu = "Tools/FLORA/04 - 音源ファイルを選ぶ _F8";
    const string Folder = "Assets/Flora/Audio/User";
    static UnityWebRequest pending;
    static AudioClip preview;
    static string status;

    public override bool RequiresConstantRepaint() => pending != null;

    public override void OnInspectorGUI()
    {
        var m=(FloraAudioManager)target;
        DrawSong(m);
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject,"m_Script","clip");
        serializedObject.ApplyModifiedProperties();
    }

    [MenuItem("Tools/FLORA/Select Audio Manager")]
    static void SelectManager()
    {
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            var m=root.GetComponentInChildren<FloraAudioManager>(true);
            if(m){Selection.activeGameObject=m.gameObject;EditorGUIUtility.PingObject(m.gameObject);return;}
        }
    }

    public static void DrawSong(FloraAudioManager m)
    {
        if(!m)return;
        EditorGUILayout.LabelField("FLORA   /   AUDIO",EditorStyles.boldLabel);
        using(new EditorGUI.DisabledScope(!m.source || EditorUtility.IsPersistent(m) || pending!=null))
        {
            using(var so=new SerializedObject(m))
            {
                var prop=so.FindProperty("clip");
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(prop,new GUIContent("Audio Clip","Project からクリップをドロップ"));
                if(EditorGUI.EndChangeCheck())Assign(m,(AudioClip)prop.objectReferenceValue);
            }
            var area=GUILayoutUtility.GetRect(0,41,GUILayout.ExpandWidth(true));
            GUI.Box(area,"Drop audio here  /  WAV · MP3 · OGG",EditorStyles.helpBox);
            var ev=Event.current;
            if(GUI.enabled && area.Contains(ev.mousePosition) &&
                (ev.type==EventType.DragUpdated || ev.type==EventType.DragPerform))
            {
                var refs=DragAndDrop.objectReferences;
                var clip=refs.Length==1 ? refs[0] as AudioClip : null;
                var paths=DragAndDrop.paths;
                string file=paths.Length==1?paths[0]:null;
                bool valid=clip || (!string.IsNullOrEmpty(file) && Path.IsPathRooted(file)
                    && Array.IndexOf(new[]{".wav",".mp3",".ogg"},Path.GetExtension(file).ToLowerInvariant())>=0);
                DragAndDrop.visualMode=valid?DragAndDropVisualMode.Copy:DragAndDropVisualMode.Rejected;
                if(valid && ev.type==EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();
                    try{if(clip)Assign(m,clip);else LoadSelected(m,file);}
                    catch(Exception e){status=e.Message;}
                }
                ev.Use();
            }
            if(GUILayout.Button("Choose audio file  /  音源を選ぶ  /  F8",GUILayout.Height(30)))Choose(m);
            if(!EditorApplication.isPlaying && m.source && m.source.clip!=m.clip)
            {
                EditorGUILayout.HelpBox("Audio Source と曲が違います。再生時は上の Audio Clip を使用します。",MessageType.Warning);
                if(m.source.clip && GUILayout.Button("Audio Source の曲を採用")) Assign(m,m.source.clip);
            }
        }
        EditorGUILayout.HelpBox(EditorApplication.isPlaying ?
            "再生中の変更は一時的です。停止すると元の曲に戻ります。" :
            "Project のクリップは上の欄へ。Finder の曲は Drop audio here へ。設定後に ⌘S で保存。",
            MessageType.Info);
        if(!string.IsNullOrEmpty(status))EditorGUILayout.LabelField(status,EditorStyles.wordWrappedLabel);
    }

    public static void Assign(FloraAudioManager m,AudioClip song)
    {
        if(!m || !m.source || EditorUtility.IsPersistent(m) || !m.gameObject.scene.isLoaded)return;
        if(EditorApplication.isPlaying)
        {
            if(song)m.PlaySelected(song);
            else {m.source.Stop();m.clip=null;m.source.clip=null;}
            status=song?"一時再生: "+song.name:"停止しました。";
        }
        else
        {
            Undo.RecordObjects(new UnityEngine.Object[]{m,m.source},"FLORA: Select Audio Clip");
            m.clip=song;m.source.clip=song;
            if(PrefabUtility.IsPartOfPrefabInstance(m))PrefabUtility.RecordPrefabInstancePropertyModifications(m);
            if(PrefabUtility.IsPartOfPrefabInstance(m.source))PrefabUtility.RecordPrefabInstancePropertyModifications(m.source);
            EditorSceneManager.MarkSceneDirty(m.gameObject.scene);
            status=song?"設定済み: "+song.name+"  /  ⌘S で保存":"クリップなし";
        }
        RepaintInspectors();
    }

    [MenuItem(Menu)]
    static void Open()
    {
        var scene=SceneManager.GetActiveScene();
        FloraAudioManager manager=null;
        foreach(var root in scene.GetRootGameObjects())
        foreach(var candidate in root.GetComponentsInChildren<FloraAudioManager>())
        {
            if(manager){EditorUtility.DisplayDialog("FLORA","対象の Audio Manager の Inspector から選択してください。","OK");return;}
            manager=candidate;
        }
        if(!manager || !manager.source)
        {EditorUtility.DisplayDialog("FLORA","Flora_World または Flora_AudioTest を開いてください。","OK");return;}
        Choose(manager);
    }

    static void Choose(FloraAudioManager m)
    {
        if(pending!=null)return;
        string path=EditorUtility.OpenFilePanelWithFilters("音源ファイルを選ぶ", "", new[]{"Audio","wav,mp3,ogg"});
        if(string.IsNullOrEmpty(path))return;
        try{LoadSelected(m,path);}
        catch(Exception e){EditorUtility.DisplayDialog("FLORA",e.Message,"OK");}
    }

    public static void LoadSelected(FloraAudioManager m,string path)
    {
        if(!m || !m.source || EditorUtility.IsPersistent(m) || !m.gameObject.scene.isLoaded)
            throw new InvalidOperationException("シーンの Audio Manager を選択してください。");
        AudioType type;
        switch(Path.GetExtension(path).ToLowerInvariant())
        {
            case ".wav":type=AudioType.WAV;break;
            case ".mp3":type=AudioType.MPEG;break;
            case ".ogg":type=AudioType.OGGVORBIS;break;
            default:throw new InvalidOperationException("対応形式は WAV、MP3、OGG です。");
        }
        if(!Path.IsPathRooted(path) || !File.Exists(path))throw new IOException("ローカルファイルが見つかりません。");
        if(EditorApplication.isPlaying)
        {
            if(pending!=null || !m.isActiveAndEnabled)throw new InvalidOperationException("再生の準備中です。");
            var uri=new Uri(Path.GetFullPath(path));
            if(!uri.IsFile || uri.IsUnc)throw new IOException("ローカルの音源を選んでください。");
            var request=UnityWebRequestMultimedia.GetAudioClip(uri.AbsoluteUri,type);
            status="読み込み中…";
            pending=request;
            EditorApplication.playModeStateChanged-=OnState;
            EditorApplication.playModeStateChanged+=OnState;
            AssemblyReloadEvents.beforeAssemblyReload-=Clean;
            AssemblyReloadEvents.beforeAssemblyReload+=Clean;
            try
            {
                request.SendWebRequest().completed+=_=>{
                    if(pending!=request)return;
                    pending=null;
                    try
                    {
                        if(!m || !EditorApplication.isPlaying)return;
                        if(request.result!=UnityWebRequest.Result.Success)throw new IOException("デコードできません。");
                        var song=DownloadHandlerAudioClip.GetContent(request);
                        if(!song || song.samples<=0 || song.loadState==AudioDataLoadState.Failed)
                            throw new IOException("音声データを確認してください。");
                        song.name=Path.GetFileNameWithoutExtension(path);
                        m.PlaySelected(song);
                        if(preview && preview!=song)Destroy(preview);
                        preview=song;
                        status="一時再生: "+song.name;
                    }
                    catch(Exception e){status="音源を開けません: "+e.Message;Debug.LogWarning(status,m);}
                    finally{request.Dispose();RepaintInspectors();}
                };
            }
            catch{pending=null;request.Dispose();throw;}
            return;
        }
        string directory="Assets/Flora";
        foreach(string part in new[]{"Audio","User"})
        {
            string next=directory+"/"+part;
            if(!AssetDatabase.IsValidFolder(next) && string.IsNullOrEmpty(AssetDatabase.CreateFolder(directory,part)))
                throw new IOException("音源フォルダを作成できません。");
            if((File.GetAttributes(next)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("リンク先フォルダは使用できません。");
            directory=next;
        }
        string dest=AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+Path.GetFileName(path));
        if(File.Exists(dest+".meta"))throw new IOException("同名のメタファイルがあります。");
        File.Copy(path,dest,false);
        AssetDatabase.ImportAsset(dest,ImportAssetOptions.ForceSynchronousImport);
        var asset=AssetDatabase.LoadAssetAtPath<AudioClip>(dest);
        if(!asset || asset.loadState==AudioDataLoadState.Failed)
            throw new IOException("読み込みに失敗しました。元の曲は変更していません。コピー先: "+dest);
        Assign(m,asset);
    }
    static void RepaintInspectors()
    {
        foreach(var editor in Resources.FindObjectsOfTypeAll<FloraSongPicker>())editor.Repaint();
    }
    static void OnState(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.ExitingPlayMode)Clean();
    }
    static void Clean()
    {
        var request=pending;
        pending=null;
        if(request!=null){request.Abort();request.Dispose();}
        if(preview)Destroy(preview);
        preview=null;
        status=null;
        EditorApplication.playModeStateChanged-=OnState;
        AssemblyReloadEvents.beforeAssemblyReload-=Clean;
    }
}

[CustomEditor(typeof(Flora.FloraLiveMix))]
public sealed class FloraMixInspector : Editor
{
    public override void OnInspectorGUI()
    {
        var m=((Flora.FloraLiveMix)target).manager;
        FloraSongPicker.DrawSong(m);
        if(m && GUILayout.Button("Select Audio Manager"))Selection.activeGameObject=m.gameObject;
        DrawDefaultInspector();
    }
}

[CustomEditor(typeof(Flora.FloraExhibitionPulse))]
public sealed class FloraPulseInspector : Editor
{
    public override void OnInspectorGUI()
    {
        var p=(Flora.FloraExhibitionPulse)target;
        if(p.transform.root.GetComponent<Flora.FloraLiveMix>())FloraSongPicker.DrawSong(p.audioManager);
        DrawDefaultInspector();
    }
}
