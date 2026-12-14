using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Flora
{
    // Black lacquer gallery: graphite floor, brushed-silver rims and an ivory focal point.
    // The long compressed threshold keeps the aperture dark before the chamber opens.
    public static class FloraExhibition
    {
        const string Base="Assets/Flora/Scenes/Flora_World.unity";
        const string Output="Assets/Flora/Scenes/Flora_World_Exhibition.unity";
        [MenuItem("Tools/FLORA/05 - Build exhibition variant")]
        public static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Return to Edit mode first.");
            var glass=Shader.Find("Flora/GraphiteGlass");
            if(!glass || ShaderUtil.ShaderHasError(glass))throw new InvalidOperationException("GraphiteGlass not ready");
            var original=SceneManager.GetActiveScene();
            string path=AssetDatabase.GenerateUniqueAssetPath(Output);
            if(!AssetDatabase.CopyAsset(Base,path))throw new InvalidOperationException("Missing saved FLORA world.");
            var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try
            {
                if(SceneManager.GetActiveScene()!=scene && !SceneManager.SetActiveScene(scene))throw new InvalidOperationException("Invalid scene");
                var root=scene.GetRootGameObjects().First(g=>g.name.StartsWith("FLORA")).transform;
                string dir=AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets/Flora/Generated","Exhibition_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")));
                if(string.IsNullOrEmpty(dir))throw new InvalidOperationException("Missing output folder");
                Compose(root,dir,glass); Refine(root);
                foreach(var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if(!PrefabUtility.IsPartOfPrefabInstance(t))continue;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                    var r=t.GetComponent<Renderer>(); if(r)PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                }
                if(!EditorSceneManager.SaveScene(scene,path))throw new InvalidOperationException("Scene save failed.");
                Debug.Log("FLORA Exhibition: "+path);
            }
            finally
            {
                if(original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
                if(scene.isLoaded)EditorSceneManager.CloseScene(scene,true);
            }
        }
        public static void Refine(Transform root)
        {
            var core=root.Cast<Transform>().First(t=>t.name.StartsWith("D  /"));
            var hall=root.Cast<Transform>().First(t=>t.name.StartsWith("Threshold  /"));
            var pulse=core.GetComponent<FloraExhibitionPulse>();
            if(!pulse || !root.gameObject.scene.path.Contains("Flora_World_Exhibition")) throw new InvalidOperationException("Expected exhibition");
            var rings=core.Cast<Transform>().Where(t=>t.name.StartsWith("Orbit")).ToArray();
            foreach(int i in new[]{0,2})
            {
                var r=rings[i].GetComponent<MeshRenderer>();
                r.enabled=true; r.gameObject.SetActive(true);
                r.transform.localRotation=Quaternion.Euler(-115,0,0);
                r.sharedMaterial.SetFloat("_Cull",0);
                EditorUtility.SetDirty(r.sharedMaterial);AssetDatabase.SaveAssetIfDirty(r.sharedMaterial);
            }
            foreach(var t in pulse.petals)
            {
                float k=t.name.StartsWith("Rose")?.88f:t.name.StartsWith("Gielis")?.87f:1;
                t.localScale*=k;
                if(t.name.StartsWith("Rose")) t.localRotation*=Quaternion.AngleAxis(25,Vector3.up);
                if(t.name.StartsWith("Fibonacci"))
                {
                    t.localPosition+=t.localRotation*Vector3.up*1.08f;
                    var m=t.GetComponent<Renderer>().sharedMaterial;
                    m.SetFloat("_Emission",3.5f);EditorUtility.SetDirty(m);AssetDatabase.SaveAssetIfDirty(m);
                }
                if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            }
            var gate=hall.Cast<Transform>().First(t=>t.name=="Light trap");
            gate.localPosition=new Vector3(0,8.08f,35.7f);
            var soffit=hall.Cast<Transform>().First(t=>t.name=="Soffit");
            soffit.localPosition=new Vector3(0,2.2f,33);
            var screen=Object.Instantiate(hall.Cast<Transform>().First(t=>t.name=="Backdrop").gameObject,hall);
            screen.name="Return baffle";
            screen.transform.localPosition=new Vector3(0,1.85f,63);
            screen.transform.localScale=new Vector3(5.35f,3.7f,.24f);
            screen.AddComponent<BoxCollider>();
        }
        static void Compose(Transform root,string dir,Shader glass)
        {
            var core=root.Cast<Transform>().First(t=>t.name.StartsWith("D  /"));
            var manager=root.GetComponentInChildren<FloraAudioManager>();
            var camera=root.GetComponentInChildren<Camera>();
            var panel=root.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            if(panel.Length!=20 || !manager.source || !camera)throw new InvalidOperationException("Unexpected scene.");
            var assets=new Dictionary<Material,Material>();
            Material Save(Material m,string name)
            {
                m.name=name;
                AssetDatabase.CreateAsset(m,dir+"/"+name+".mat");
                return m;
            }
            Material Flat(string name,byte value)
            {
                var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                m.SetColor("_BaseColor",new Color32(value,value,value,255));return Save(m,name);
            }
            foreach(var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++)
                {
                    var source=mats[i];
                    if(!source || !AssetDatabase.GetAssetPath(source).StartsWith("Assets/Flora/"))continue;
                    if(!assets.TryGetValue(source,out var copy))
                    {
                        copy=new Material(source);
                        if(copy.HasProperty("_Mode"))
                        {
                            int mode=Mathf.RoundToInt(copy.GetFloat("_Mode"));
                            if(mode==2){copy.SetFloat("_Emission",.007f);copy.SetFloat("_Wave",0);copy.SetFloat("_ZoneGain",0);copy.SetColor("_BaseColor",new Color32(12,12,12,255));}
                            else if(mode==1){copy.SetFloat("_Emission",.18f);copy.SetFloat("_ZoneGain",.15f);}
                        }
                        else if(source.name.Contains("Platinum"))copy.color=new Color32(40,40,40,255);
                        assets.Add(source,Save(copy,"Base "+assets.Count.ToString("00")+" "+source.name));
                    }
                    mats[i]=copy;
                }
                r.sharedMaterials=mats;
            }
            var channels=Object.Instantiate(manager.profile);
            channels.name="Exhibition envelopes";
            channels.channels[1].attackSeconds=.24f;
            channels.channels[1].releaseSeconds=.58f;
            channels.channels[1].smoothingSeconds=.13f;
            channels.channels[5].gain=13;
            channels.channels[6].gain=18;
            AssetDatabase.CreateAsset(channels,dir+"/Exhibition Channels.asset");
            manager.profile=channels;
            var targets=manager.targets.Select(x=>assets[x]).ToList();
            var obsidian=Flat("Obsidian",7);var reveal=Flat("Gallery edges",49);
            var walls=Flat("Velvet",12);var line=Flat("Palladium",148);
            var floorLight=Flat("Kick",21);
            var hall=new GameObject("Threshold  /  aperture").transform;
            hall.SetParent(root,false);
            void Box(string name,float x,float y,float z,float width,float height,float depth,Material material,bool solid=false)
            {
                var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
                o.name=name;o.transform.SetParent(hall,false);
                o.transform.localPosition=new Vector3(x,y,z);o.transform.localScale=new Vector3(width,height,depth);
                o.GetComponent<Renderer>().sharedMaterial=material;
                if(!solid)Object.DestroyImmediate(o.GetComponent<Collider>());
            }
            for(int side=-1;side<=1;side+=2)
            {
                Box("Wing",side*5.7f,7,35.7f,8.68f,14,.24f,obsidian,true);
                Box("Lower arcade",side*1.49f,1.6f,33,.26f,3.2f,5.6f,walls,true);
                Box("Threshold silver",side*1.34f,.105f,33,.014f,.017f,5.6f,reveal);
                Box("Exit inlay",side*1.35f,1.15f,35.8f,.015f,2.3f,.018f,reveal);
                Box("Return",side*6f,7,60,8,14,.25f,obsidian,true);
                Box("Side wall",side*9.9f,7,48,.15f,14,23.6f,obsidian,true);
                Box("Floor trace",side*2.2f,.03f,40,.012f,.014f,6,reveal);
            }
            Box("Light trap",0,1.24f+7,35.7f,3,12,.23f,obsidian);
            Box("Soffit",0,2.38f,33,3,.24f,5.6f,obsidian);
            Box("Backdrop",0,9,60,4.2f,13,.24f,obsidian);
            var pulse=core.gameObject.AddComponent<FloraExhibitionPulse>();
            pulse.audioManager=manager;
            var axis=new Vector3(0,7.4f,0);
            var layers=new List<Transform>();
            int orbit=0;
            foreach(Transform t in core)
            {
                var mr=t.GetComponent<MeshRenderer>(); if(!mr)continue;
                if(t.name.StartsWith("Orbit"))
                {
                    int n=orbit++;
                    if(n==1)
                    {
                        t.localPosition=new Vector3(0,.045f,0);pulse.ribbon=t;pulse.stroke=mr;
                        mr.sharedMaterial=floorLight;mr.enabled=false;
                    }
                    else if(n==0 || n==2)
                    {
                        t.localRotation=Quaternion.Euler(65,0,0);
                        t.localPosition=axis + new Vector3(0,0,.16f);
                        t.localScale=Vector3.one*(n==0?6.6f:6.78f);
                        mr.sharedMaterial=n==0?line:reveal;
                    }
                    else mr.enabled=false;
                    continue;
                }
                int layer=t.name.StartsWith("Rose")?0:t.name.StartsWith("Gielis")?1:t.name.StartsWith("Fibonacci")?2:-1;
                if(layer<0){mr.enabled=false;continue;}
                var mat=new Material(glass);
                mat.SetColor("_BaseColor",new Color32(46,46,46,255));mat.SetColor("_EdgeColor",new Color32(235,235,235,255));
                mat.SetColor("_EmissionColor",Color.white);mat.SetFloat("_Emission",layer==0?.28f:layer==1?.5f:1.85f);
                mat.SetFloat("_Wire",.64f);mat.SetFloat("_Opacity",.96f);
                mat.SetFloat("_Roughness",.21f);mat.SetFloat("_Motion",.26f);
                mat.SetVector("_Route0",new Vector4(1,1,.48f,0));mat.SetVector("_Route1",new Vector4(1,3,.42f,0));
                mat.SetVector("_Route2",new Vector4(6,9,.7f,0));mat.SetVector("_Route3",new Vector4(5,11,.83f,0));
                mr.sharedMaterial=Save(mat,"Crystal "+layer);
                targets.Add(mat);
                t.localRotation=Quaternion.Euler(-115,0,0)*Quaternion.AngleAxis(layer==1?23:0,Vector3.up);
                t.localScale*=layer==0?1.045f:layer==1?1.03f:1.2f;
                var mesh=t.GetComponent<MeshFilter>().sharedMesh;
                var pts=mesh.vertices;
                var bounds=new Bounds(pts[0],Vector3.zero);foreach(var p in pts)bounds.Encapsulate(p);
                var normal=t.localRotation*Vector3.up;
                t.localPosition=axis+normal*(layer==0?0:layer==1?.54f:1.52f)-t.localRotation*(bounds.center*t.localScale.x);
                layers.Add(t);
            }
            if(!pulse.stroke || layers.Count!=3)throw new InvalidOperationException("Unexpected core layout");
            pulse.petals=layers.ToArray();
            manager.targets=targets.ToArray();
            camera.allowHDR=true;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
            camera.fieldOfView=65;
            var volume=new GameObject("Core  /  selective glow").AddComponent<Volume>();
            volume.transform.SetParent(core,false);
            volume.isGlobal=true;volume.priority=20;
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile,dir+"/Optics.asset");
            var bloom=profile.Add<Bloom>(false);
            bloom.threshold.Override(1.03f);bloom.intensity.Override(.72f);bloom.scatter.Override(.54f);
            AssetDatabase.AddObjectToAsset(bloom,profile);EditorUtility.SetDirty(profile);AssetDatabase.SaveAssetIfDirty(profile);
            volume.sharedProfile=profile;
        }
    }
}
