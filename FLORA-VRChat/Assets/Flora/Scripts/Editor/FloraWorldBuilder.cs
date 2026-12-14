#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
#if VRC_SDK_VRCSDK3 && UDONSHARP
using UnityEditor.Events;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UdonSharpEditor;
using VRC.SDK3.Components;
#endif
using Object = UnityEngine.Object;

namespace Flora
{
    public static class FloraWorldBuilder
    {
        const string Root = "Assets/Flora";
        const string Recipe = Root + "/Settings/FloraWorldRecipe.asset";

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int at = path.LastIndexOf('/');
            if (at < 0) throw new InvalidOperationException("Missing Assets folder.");
            Folder(path.Substring(0, at));
            string guid = AssetDatabase.CreateFolder(path.Substring(0, at), path.Substring(at + 1));
            if (string.IsNullOrEmpty(guid) || !AssetDatabase.IsValidFolder(path))
                throw new InvalidOperationException("Cannot create " + path);
        }

        [MenuItem("Tools/FLORA/01 - World settings")]
        public static void Settings() { Selection.activeObject = GetRecipe(); EditorGUIUtility.PingObject(Selection.activeObject); }

        static FloraWorldRecipe GetRecipe()
        {
            var r = AssetDatabase.LoadAssetAtPath<FloraWorldRecipe>(Recipe);
            if (r != null) return r;
            if (AssetDatabase.LoadMainAssetAtPath(Recipe) != null) throw new InvalidOperationException("Recipe path already in use.");
            Folder(Root + "/Settings");
            r = ScriptableObject.CreateInstance<FloraWorldRecipe>();
            AssetDatabase.CreateAsset(r, Recipe);
            return r;
        }

        [MenuItem("Tools/FLORA/02 - Build new world")]
        public static void BuildDefault() { Build(Selection.activeObject as FloraWorldRecipe ?? GetRecipe()); }

        [MenuItem("Tools/FLORA/03 - Build audio test")]
        public static void BuildAudioTest() { Build(Selection.activeObject as FloraWorldRecipe ?? GetRecipe(), true); }

        public static void Build(FloraWorldRecipe recipe, bool audioTest=false)
        {
#if VRC_SDK_VRCSDK3 && UDONSHARP
            if (recipe == null || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Wait for Edit Mode and compilation, then select a world recipe.");
            if (GraphicsSettings.currentRenderPipeline != null)
                throw new InvalidOperationException("FLORA requires a Built-in Render Pipeline VRChat Worlds project. No settings changed.");
            if (Application.unityVersion != "2022.3.22f1")
                throw new InvalidOperationException("Expected Unity 2022.3.22f1. Check the VRChat current version before building. No version change attempted.");
            new Construction(recipe).Run(audioTest);
#else
            Debug.LogError("FLORA requires VRChat Worlds SDK 3 and UdonSharp. Install in a compatible Creator Companion Worlds project, add AudioLink, and wait for compilation.");
#endif
        }

#if VRC_SDK_VRCSDK3 && UDONSHARP
        sealed class Construction
        {
            readonly FloraWorldRecipe r;
            readonly List<Material> targets = new List<Material>();
            readonly List<GameObject> medium = new List<GameObject>(), high = new List<GameObject>(), dust = new List<GameObject>();
            readonly Dictionary<FloraFamily, Bounds> bounds = new Dictionary<FloraFamily, Bounds>();
            readonly Dictionary<FloraFamily, GameObject> prefabs = new Dictionary<FloraFamily, GameObject>();
            string dir;
            Transform root, seedZone, coreZone, silentZone;
            Material satin, quiet, pearl, seed, halo, floor, stillFloor, filament, stone, pollen;
            Mesh circle, slab;
            System.Random rng;
            Type uiShape;
            Font font;

            public Construction(FloraWorldRecipe recipe) { r = recipe; rng = new System.Random(r.seed); }

            public void Run(bool audioTest)
            {
                foreach (var type in TypeCache.GetTypesDerivedFrom<Component>())
                {
                    if (type.IsAbstract || type.Namespace == null || !type.Namespace.StartsWith("VRC.", StringComparison.Ordinal)) continue;
                    if (type.Name.Replace("_","").ToLowerInvariant() != "vrcuishape") continue;
                    uiShape = type;
                    if (type.Namespace.StartsWith("VRC.SDK3", StringComparison.Ordinal)) break;
                }
                if (uiShape == null) throw new InvalidOperationException("VRChat UI Shape unavailable. Check Worlds SDK.");
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (!font) throw new InvalidOperationException("Built-in UI font unavailable.");
                var previous = SceneManager.GetActiveScene();
                Folder(Root + "/Generated");
                Folder(Root + "/Scenes");
                dir = AssetDatabase.GenerateUniqueAssetPath(Root + "/Generated/World_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                Folder(dir);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                try
                {
                    if (!SceneManager.SetActiveScene(scene)) throw new InvalidOperationException("Cannot activate new scene.");
                    root = Node("FLORA  /  HARMONIC GEOMETRY", null, Vector3.zero);
                    root.localRotation = Quaternion.Euler(0,r.environmentRotation,0);
                    root.localScale = Vector3.one * r.globalScale;
                    Palette();
                    BakeShapes();
                    Architecture();
                    if (audioTest) TestGallery(); else Garden();
                    SetupWorld();
                    Validate(root);
                    string scenePath = AssetDatabase.GenerateUniqueAssetPath(Root + "/Scenes/" + (audioTest ? "Flora_AudioTest.unity" : "Flora_World.unity"));
                    if (!EditorSceneManager.SaveScene(scene, scenePath)) throw new InvalidOperationException("Scene save failed.");
                    foreach (var m in targets) AssetDatabase.SaveAssetIfDirty(m);
                    Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
                    EditorGUIUtility.PingObject(Selection.activeObject);
                    Debug.Log("FLORA saved " + scenePath + ". Open it alone and run the VRChat SDK checks before testing.");
                }
                finally
                {
                    if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                    if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
                }
            }

            static Transform Node(string n, Transform p, Vector3 at)
            {
                Transform t = new GameObject(n).transform;
                if (p != null) t.SetParent(p,false);
                t.localPosition = at;
                return t;
            }

            Material Paint(string n, string shader, Color tone, float intensity, float mode, float motion, float wire)
            {
                var program = Shader.Find(shader);
                if (!program || ShaderUtil.ShaderHasError(program)) throw new InvalidOperationException("Missing or invalid shader: " + shader);
                var m = new Material(program) { name = n, enableInstancing = true };
                m.SetColor("_BaseColor", tone);
                m.SetColor("_EmissionColor", Color.white);
                m.SetColor("_EdgeColor", new Color32(170,170,170,255));
                m.SetFloat("_Mode", mode); m.SetFloat("_Motion",motion); m.SetFloat("_Wire",wire);
                m.SetFloat("_Emission", intensity); m.SetFloat("_Phase", (float)rng.NextDouble());
                AssetDatabase.CreateAsset(m, dir + "/" + n + ".mat");
                targets.Add(m);
                return m;
            }

            void Palette()
            {
                string bot = "Flora/Botanical", env = "Flora/Environment";
                Color grey = new Color32(51,51,51,255), black = new Color32(17,17,17,255);
                satin = Paint("01 - Silver petals",bot,grey,.45f,0,.6f,.27f);
                quiet = Paint("02 - Ash petals",bot,black,.16f,0,.15f,.12f);
                quiet.SetFloat("_ZoneGain", .3f);quiet.SetFloat("_ZoneTransient", 0f);
                pearl = Paint("03 - Porcelain core",bot,grey,.82f,0,.68f,.43f);
                seed = Paint("04 - Approach",bot,grey,.54f,4,.36f,.32f);
                halo = Paint("05 - Wavefronts",env,grey,.58f,1,.55f,.1f);
                floor = Paint("06 - Graphite ground",env,black,.065f,2,.02f,.01f);
                floor.SetFloat("_Wave",r.floorWaveIntensity);
                stillFloor = Paint("06B - Still ground",env,black,.045f,2,0f,.01f);
                stillFloor.SetFloat("_Wave",0);stillFloor.SetFloat("_ZoneGain",.15f);stillFloor.SetFloat("_ZoneTransient",0f);
                pollen = Paint("07 - Spores",env,Color.white,.48f,3,.28f,0);
                var shader = Shader.Find("Unlit/Color");
                if (!shader) throw new InvalidOperationException("Built-in Unlit/Color is unavailable.");
                filament = new Material(shader) { name = "08 - Platinum inlay",color = new Color32(108,108,108,255) };
                stone = new Material(shader) { name = "09 - Obsidian",color = black };
                AssetDatabase.CreateAsset(filament,dir + "/Inlay.mat"); AssetDatabase.CreateAsset(stone,dir + "/Stone.mat");
            }

            void BakeShapes()
            {
                var specs = new[] {r.fibonacci, r.rose, r.superformula, r.spiral, r.branch};
                var families = new[] {FloraFamily.Fibonacci, FloraFamily.Rose, FloraFamily.Gielis, FloraFamily.Spiral, FloraFamily.Branch};
                for (int i=0; i<families.Length; i++)
                {
                    FloraFamily family = families[i];
                    var s = specs[i] ? Object.Instantiate(specs[i]) : FloraGeometry.Default(family, r.seed + i);
                    s.family = family; s.name = family.ToString();
                    AssetDatabase.CreateAsset(s, dir+"/"+family+" recipe.asset");
                    var mesh = FloraGeometry.Bake(s, dir+"/"+family+".asset");
                    if (!mesh || mesh.vertexCount < 3) throw new InvalidOperationException("Empty " + family + " mesh.");
                    Vector3[] points = mesh.vertices;
                    var tight = new Bounds(points[0],Vector3.zero);
                    for (int j=1;j<points.Length;j++) tight.Encapsulate(points[j]);
                    bounds.Add(family, tight);
                    var go = Surface(family.ToString(),null, Vector3.zero, mesh, satin);
                    var prefab = PrefabUtility.SaveAsPrefabAsset(go.gameObject, dir+"/"+family+".prefab");
                    if (!prefab) throw new InvalidOperationException("Could not save " + family + " prefab.");
                    prefabs.Add(family,prefab);
                    Object.DestroyImmediate(go.gameObject);
                }
                circle = Ribbon(192, .0045f);
                AssetDatabase.CreateAsset(circle,dir+"/Orbit.asset");
                slab = Grid(48,160);
                AssetDatabase.CreateAsset(slab,dir+"/Ground.asset");
            }

            static Transform Surface(string n, Transform parent, Vector3 p, Mesh mesh, Material m)
            {
                var t = Node(n,parent,p);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var rend = t.gameObject.AddComponent<MeshRenderer>();
                rend.sharedMaterial=m; rend.shadowCastingMode=ShadowCastingMode.Off; rend.receiveShadows=false;
                return t;
            }

            static Mesh Sheet(Vector3[] v, Vector2[] uv, int[] tri, string n)
            {
                var colors = new Color[v.Length];
                for (int i=0;i<v.Length;i++) colors[i]=new Color(uv[i].y,uv[i].x,1,1);
                Mesh mesh=new Mesh { name=n, vertices=v,uv=uv,uv2=uv,colors=colors,triangles=tri };
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                var bounds=mesh.bounds; bounds.Expand(.8f); mesh.bounds=bounds;
                return mesh;
            }

            static Mesh Ribbon(int count,float halfWidth)
            {
                var v=new Vector3[2*(count+1)]; var uv=new Vector2[v.Length]; var tri=new int[6*count];
                for(int i=0;i<=count;i++){
                    float t=i/(float)count, a=t*2*Mathf.PI;
                    var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    int k=2*i;
                    v[k]=d*(1-halfWidth); v[k+1]=d*(1+halfWidth);
                    uv[k]=new Vector2(t,0); uv[k+1]=new Vector2(t,1);
                    if(i==count)break;
                    int j=i*6;
                    tri[j]=k;tri[j+1]=k+2;tri[j+2]=k+1;tri[j+3]=k+1;tri[j+4]=k+2;tri[j+5]=k+3;
                }
                return Sheet(v,uv,tri,"Orbit ribbon");
            }

            static Mesh Grid(int nx,int nz)
            {
                var v=new Vector3[(nx+1)*(nz+1)];var uv=new Vector2[v.Length];var tri=new int[nx*nz*6];int t=0;
                for(int z=0;z<=nz;z++)for(int x=0;x<=nx;x++){
                    int i=z*(nx+1)+x;float u=x/(float)nx,w=z/(float)nz;
                    v[i]=new Vector3((u-.5f)*20f,0,(w-.5f)*88f);uv[i]=new Vector2(u,w);
                    if(x==nx || z==nz)continue;
                    int j=i+nx+1;
                    tri[t++]=i;tri[t++]=j;tri[t++]=i+1;tri[t++]=i+1;tri[t++]=j;tri[t++]=j+1;
                }
                var ground=Sheet(v,uv,tri,"Ground");
                int cut=(int)(nz*.79f)*nx*6;
                ground.subMeshCount=2;
                ground.SetTriangles(tri,0,cut,0,false);
                ground.SetTriangles(tri,cut,tri.Length-cut,1,false);
                return ground;
            }

            Transform Sculpture(FloraFamily family,Transform parent,Vector3 p,float span,Vector3 rotation,Material mat,int tier=0)
            {
                var t=((GameObject)PrefabUtility.InstantiatePrefab(prefabs[family],parent)).transform;
                t.name=family+"  /  "+parent.childCount.ToString("00");
                var b=bounds[family];
                t.localScale=Vector3.one * (span/Mathf.Max(.01f,b.size.x,b.size.y,b.size.z));
                t.localRotation=Quaternion.Euler(rotation);
                t.localPosition=p-t.localRotation*(b.center*t.localScale.x);
                var rend=t.GetComponent<MeshRenderer>();rend.sharedMaterial=mat;
                PrefabUtility.RecordPrefabInstancePropertyModifications(rend);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                Tier(t.gameObject,tier);
                return t;
            }

            void Tier(GameObject go,int tier)
            {
                if(tier==0)return;
                if(tier==1)medium.Add(go);else high.Add(go);
                go.SetActive((int)r.quality>=tier);
                if (PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.RecordPrefabInstancePropertyModifications(go);
            }

            static Transform Block(Transform parent,string n,Vector3 p,Vector3 scale,Material material,bool solid=false)
            {
                var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
                obj.name=n;var t=obj.transform;t.SetParent(parent,false);t.localPosition=p;t.localScale=scale;
                if(!solid) Object.DestroyImmediate(obj.GetComponent<Collider>());
                var mr=obj.GetComponent<MeshRenderer>();mr.sharedMaterial=material;
                mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
                return t;
            }

            void Ring(Transform p,Vector3 at,float radius,Vector3 tilt,Material m,int tier=0)
            {
                var t=Surface("Orbit  /  "+p.childCount.ToString("00"),p,at,circle,m);
                t.localRotation=Quaternion.Euler(tilt);t.localScale=Vector3.one*radius;
                Tier(t.gameObject,tier);
            }

            void Architecture()
            {
                var path=Node("00  /  Promenade",root,new Vector3(0,0,38));
                var deck=Surface("Wave inlay",path,Vector3.zero,slab,floor);
                deck.GetComponent<MeshRenderer>().sharedMaterials=new[]{floor,stillFloor};
                var box=deck.gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,-.15f,0);box.size=new Vector3(20,.30f,88);
                Block(path,"Ground shadow",new Vector3(0,-.09f,0),new Vector3(20,.14f,88),stone);
                for(int side=-1;side<=1;side+=2)
                {
                    Block(path,"Kerb",new Vector3(side*9.88f,.085f,0),new Vector3(.24f,.17f,88),stone,true);
                    Block(path,"Promenade edge",new Vector3(side*9.88f,.18f,0),new Vector3(.035f,.015f,88),filament);
                    Block(path,"Path tracing",new Vector3(side*1.72f,.018f,0),new Vector3(.016f,.01f,83),filament);
                    for(int i=0;i<5;i++)
                        Block(path,"Threshold",new Vector3(side*3.25f,.015f,-41+17*i),new Vector3(3,.01f,.024f),filament);
                }
                RenderSettings.skybox=null; RenderSettings.ambientMode=AmbientMode.Flat;
                RenderSettings.ambientLight=r.ambient; RenderSettings.fog=r.fogDensity>0;
                RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=r.background;
                RenderSettings.fogDensity=r.fogDensity/r.globalScale;
                var light=Node("Soft key",root,Vector3.up*9).gameObject.AddComponent<Light>();
                light.type=LightType.Directional;light.intensity=r.lightIntensity;light.shadows=LightShadows.None;
                light.color=Color.white;light.transform.localRotation=Quaternion.Euler(47,-24,0);
            }

            void TestGallery()
            {
                seedZone=Node("A  /  Transport",root,new Vector3(0,0,3));
                coreZone=Node("D  /  Test stage",root,new Vector3(0,0,3));
                silentZone=Node("E  /  Monitor return",root,new Vector3(0,0,10));
                for(int i=0;i<3;i++)
                {
                    var at=new Vector3((i-1)*2.25f,1.63f,0);
                    Sculpture(i==0?FloraFamily.Fibonacci:i==1?FloraFamily.Rose:FloraFamily.Gielis,
                        coreZone,at,1.85f,new Vector3(-82,0,0),i==0?satin:i==1?pearl:quiet);
                    Ring(coreZone,new Vector3(at.x,.025f,0),1f,Vector3.zero,halo);
                }
                Spores(coreZone,new Vector3(0,2,0),new Vector3(3,2,1));
            }

            void Garden()
            {
                var a=seedZone=Node("A  /  The Seed",root,new Vector3(0,0,3));
                Sculpture(FloraFamily.Gielis,a,new Vector3(0,1.54f,0),1.42f,new Vector3(-75,0,0),seed);
                for(int i=0;i<3;i++)Ring(a,new Vector3(0,.032f+i*.015f,0),.54f+i*.33f,Vector3.zero,halo);
                Ring(a,new Vector3(0,1.55f,0),.89f,new Vector3(-90,0,0),halo);

                var b=Node("B  /  Fibonacci Garden",root,new Vector3(0,0,15));
                for(int i=0;i<r.flowerDensity;i++)
                {
                    float a0=i*2.39996323f, side=(i%2==0 ? -1f:1f);
                    float d=Mathf.Lerp(2.65f,r.distributionRadius,Mathf.Sqrt((i+.5f)/r.flowerDensity));
                    float z=6.8f*Mathf.Sin(a0), size=Mathf.Lerp(.8f,3.5f,(float)rng.NextDouble());
                    var p=new Vector3(side*d,.6f+.27f*size,z);
                    int tier=i%5==3?2:i%5==4?1:0;
                    Sculpture(FloraFamily.Fibonacci,b,p,size,new Vector3(-24,side*35,side*27),satin,tier);
                    if(i%3==0)Sculpture(FloraFamily.Spiral,b,p+Vector3.up*.55f,size*1.2f,new Vector3(0,i*38,0),quiet,tier);
                }
                Spores(b,new Vector3(0,2,0),new Vector3(7,2,5));

                var c=Node("C  /  Harmonic Cathedral",root,new Vector3(0,0,31));
                for(int i=0;i<6;i++)
                {
                    float z=(i-2.5f)*3.1f;
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        Block(c,"Column",new Vector3(sign*4.18f,3.05f,z),new Vector3(.19f,6.1f,.19f),stone,true);
                        Block(c,"Luminous flute",new Vector3(sign*4.06f,3.08f,z),new Vector3(.028f,6.12f,.05f),filament);
                        Sculpture(FloraFamily.Branch,c,new Vector3(sign*3.47f,6.18f,z),5.55f,new Vector3(0,0,sign*26),satin);
                        if(i%2==0)Sculpture(FloraFamily.Gielis,c,new Vector3(sign*4.2f,2.75f,z),1.75f,new Vector3(0,0,sign*76),quiet,1);
                    }
                    Ring(c,new Vector3(0,6.83f,z),4.16f,new Vector3(90,0,0),halo,i%2==0?0:1);
                }

                var core=coreZone=Node("D  /  The Resonance Core",root,new Vector3(0,0,52));
                var axis=new Vector3(0,7.4f,0);
                Sculpture(FloraFamily.Rose,core,axis,10.7f,new Vector3(-66,0,0),pearl);
                Sculpture(FloraFamily.Gielis,core,axis+Vector3.back*.5f,7.65f,new Vector3(-64,0,11),satin);
                Sculpture(FloraFamily.Fibonacci,core,axis+Vector3.back*1.18f,3.1f,new Vector3(-82,0,0),pearl);
                for(int i=0;i<r.ringCount;i++)
                {
                    float t=i/(float)Mathf.Max(1,r.ringCount-1);int tier=i<2?0:(i%3==0?2:1);
                    Ring(core,axis+Vector3.up*2.65f*t,5.64f+2.1f*t,new Vector3(70+16*t,14*Mathf.Sin(5*t),i*5),halo,tier);
                    Ring(core,new Vector3(0,.035f+i*.012f,0),1.4f+7.1f*t,Vector3.zero,halo,tier);
                }
                for(int i=0;i<12;i++)
                {
                    float t=i*Mathf.PI/6;
                    var p=new Vector3(6.35f*Mathf.Cos(t),axis.y+4.9f*Mathf.Sin(t),1.46f*Mathf.Sin(3*t));
                    Sculpture(i%3==0?FloraFamily.Branch:FloraFamily.Spiral,core,p,1.62f,new Vector3(0,0,i*30-90),satin,i%2==0?1:2);
                }
                Spores(core,axis,new Vector3(6,4,4));

                var e=silentZone=Node("E  /  Silent Bloom",root,new Vector3(0,0,72));
                for(int i=0;i<9;i++)
                {
                    float t=(i-4)*.45f;
                    Sculpture(FloraFamily.Rose,e,new Vector3(5.6f*Mathf.Sin(t),.83f,5.6f*Mathf.Cos(t)),1.35f+.24f*Mathf.Cos(i*2),new Vector3(-18,i*38,0),quiet);
                }
                for(int i=0;i<3;i++)Ring(e,new Vector3(0,.028f+i*.008f,0),2.4f+i*.13f,Vector3.zero,filament);
                for(int sign=-1;sign<=1;sign+=2)
                    Block(e,"Resting plinth",new Vector3(3.8f*sign,.205f,-.5f),new Vector3(.9f,.41f,3),stone,true);
            }

            void Spores(Transform parent,Vector3 p,Vector3 axes)
            {
                var obj=Node("Silver motes",parent,p).gameObject;
                var ps=obj.AddComponent<ParticleSystem>();
                ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=ps.main;
                main.maxParticles=r.particleDensity;main.startLifetime=10;main.startSize=new ParticleSystem.MinMaxCurve(.014f,.041f);
                main.startSpeed=.06f;main.loop=true;main.prewarm=true;main.playOnAwake=true;
                main.startColor=new Color(.91f,.91f,.91f,.45f);
                var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=1;shape.scale=axes;
                var velocity=ps.velocityOverLifetime;velocity.enabled=true;velocity.orbitalY=.085f;velocity.y=.025f;
                var em=ps.emission;em.rateOverTime=r.particleDensity*.1f;
                var pr=obj.GetComponent<ParticleSystemRenderer>();pr.sharedMaterial=pollen;pr.shadowCastingMode=ShadowCastingMode.Off;
                pr.receiveShadows=false;
                dust.Add(obj);obj.SetActive(r.enableParticles && !r.reduceMotion && r.quality!=FloraWorldRecipe.Detail.Low);
            }

            void SetupWorld()
            {
                Transform systems=Node("Systems",root,Vector3.zero);
                var spawn=Node("Spawn",systems,new Vector3(0,.08f,-2.6f));
                var descriptor=Node("VRCWorld",systems,Vector3.zero).gameObject.AddComponent<VRCSceneDescriptor>();
                descriptor.spawns=new[]{spawn};
                descriptor.RespawnHeightY=-5f;
                var camera=Node("World reference camera",systems,new Vector3(0,1.6f,-2.6f)).gameObject.AddComponent<Camera>();
                camera.gameObject.tag="MainCamera";camera.backgroundColor=r.background;camera.clearFlags=CameraClearFlags.SolidColor;
                camera.nearClipPlane=.03f;camera.farClipPlane=115*r.globalScale;camera.fieldOfView=72;
                camera.gameObject.AddComponent<AudioListener>();
                var data=new SerializedObject(descriptor);
                var reference=data.FindProperty("ReferenceCamera");
                if(reference!=null && reference.propertyType==SerializedPropertyType.ObjectReference)
                {
                    reference.objectReferenceValue=reference.type.Contains("GameObject")?(Object)camera.gameObject:camera;
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                EditorUtility.SetDirty(descriptor);
                var go=Node("Audio Manager",coreZone,new Vector3(0,1.35f,0)).gameObject;
                var manager=FloraAudioSetup.Wire(go,targets.ToArray(),r.music);
                if(!manager)throw new InvalidOperationException("Audio Manager not created. Check AudioLink and Udon compilation.");
                manager.mediumDetails=medium.ToArray();manager.highDetails=high.ToArray();manager.particleRoots=dust.ToArray();
                manager.quality=(int)r.quality;manager.particlesEnabled=r.enableParticles;
                manager.animationSpeed=r.animationSpeed;manager.brightness=r.brightness;manager.reactionIntensity=r.audioIntensity;
                manager.reduceMotion=r.reduceMotion;manager.shockwaves=r.enableShockwaves;
                UdonSharpEditorUtility.CopyProxyToUdon(manager);
                var backing=FloraAudioSetup.Backing(manager);
                if(!backing)throw new InvalidOperationException("Missing backing UdonBehaviour; recompile UdonSharp first.");
                EditorUtility.SetDirty(backing);
                var events=Node("EventSystem",systems,Vector3.zero).gameObject;
                events.AddComponent<EventSystem>();events.AddComponent<StandaloneInputModule>();
                Panel(seedZone,new Vector3(-1.42f,1.34f,-3.77f),-25f,backing);
                Panel(silentZone,new Vector3(-2.35f,1.34f,-3.4f),-24f,backing);
            }

            static void Validate(Transform sceneRoot)
            {
                var descriptors=sceneRoot.GetComponentsInChildren<VRCSceneDescriptor>(true);
                if(descriptors.Length!=1 || descriptors[0].spawns==null || descriptors[0].spawns.Length<1 || !descriptors[0].spawns[0])
                    throw new InvalidOperationException("There must be one world descriptor with a spawn.");
                foreach (Transform t in sceneRoot.GetComponentsInChildren<Transform>(true))
                    if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)!=0)
                        throw new InvalidOperationException("Missing script: "+t.name);
                foreach (var f in sceneRoot.GetComponentsInChildren<MeshFilter>(true))
                    if(!f.sharedMesh || f.sharedMesh.vertexCount<3)
                        throw new InvalidOperationException("Missing mesh: "+f.name);
                foreach (var render in sceneRoot.GetComponentsInChildren<MeshRenderer>(true))
                    if(!render.sharedMaterial || !render.sharedMaterial.shader || ShaderUtil.ShaderHasError(render.sharedMaterial.shader))
                        throw new InvalidOperationException("Invalid surface material: "+render.name);
                var buttons=sceneRoot.GetComponentsInChildren<Button>(true);
                if(buttons.Length!=20) throw new InvalidOperationException("Expected two full control panels.");
                foreach(var b in buttons)
                    if(b.onClick.GetPersistentEventCount()!=1 || !(b.onClick.GetPersistentTarget(0) is VRC.Udon.UdonBehaviour)
                    || b.onClick.GetPersistentMethodName(0)!="SendCustomEvent")
                        throw new InvalidOperationException("Invalid UI event: "+b.name);
            }

            static RectTransform UI(Transform parent,string name,float x,float y,float width,float height)
            {
                var t=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
                t.SetParent(parent,false);t.sizeDelta=new Vector2(width,height);t.anchoredPosition=new Vector2(x,y);
                t.gameObject.layer=0;return t;
            }

            void Label(Transform parent,string caption,int size,float x,float y,float w,float h,TextAnchor align)
            {
                var text=UI(parent,caption,x,y,w,h).gameObject.AddComponent<Text>();
                text.font=font;text.fontSize=size;text.text=caption;text.alignment=align;
                text.raycastTarget=false;text.color=Color.white;
            }

            void Panel(Transform parent,Vector3 at,float yaw,VRC.Udon.UdonBehaviour backing)
            {
                var rect=UI(parent,"FLORA   /   Console",0,0,740,566);
                rect.localPosition=at;rect.localRotation=Quaternion.Euler(0,yaw,0);
                rect.localScale=Vector3.one*.00155f/r.globalScale;
                var go=rect.gameObject;var canvas=go.AddComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;
                go.AddComponent<GraphicRaycaster>();go.AddComponent(uiShape);
                var bg=go.AddComponent<Image>();bg.color=new Color32(9,9,9,249);bg.raycastTarget=false;
                Label(rect,"F L O R A     /     01",28,0,236,660,48,TextAnchor.MiddleLeft);
                Label(rect,"TRANSPORT   /   SHARED",17,0,195,660,28,TextAnchor.MiddleLeft);
                Label(rect,"VIEW   /   LOCAL",17,0,72,660,28,TextAnchor.MiddleLeft);
                string[] events={"PreviousTrack","PlayPause","NextTrack","VolumeDown","VolumeUp","ReactionDown","ReactionUp","CycleQuality","ToggleMotion","ToggleShockwaves"};
                string[] labels={"PREV","PLAY  /  PAUSE","NEXT","VOLUME  -","VOLUME  +","RESPONSE  -","RESPONSE  +","QUALITY","REDUCE MOTION","WAVES"};
                for(int i=0;i<events.Length;i++)
                {
                    bool wide=i>=3 && i<=6;
                    float x=wide?((i-3)%2*336-168):((i<3?i:i-7)*224-224);
                    float y=i<3?139:i<5?15:i<7?-72:-167;
                    float width=wide?324:212;
                    var t=UI(rect,events[i],x,y,width,72);
                    var img=t.gameObject.AddComponent<Image>();img.color=Color.white;img.raycastTarget=true;
                    var button=t.gameObject.AddComponent<Button>();button.targetGraphic=img;
                    var colors=button.colors;colors.normalColor=new Color32(42,42,42,255);
                    colors.highlightedColor=new Color32(76,76,76,255);colors.pressedColor=new Color32(107,107,107,255);
                    colors.selectedColor=colors.highlightedColor;colors.fadeDuration=.09f;button.colors=colors;
                    var nav=button.navigation;nav.mode=Navigation.Mode.None;button.navigation=nav;
                    UnityEventTools.AddStringPersistentListener(button.onClick,backing.SendCustomEvent,events[i]);
                    if(button.onClick.GetPersistentTarget(0)!=backing)throw new InvalidOperationException("Panel binding failed: "+events[i]);
                    Label(t,labels[i],21,0,0,width-6,65,TextAnchor.MiddleCenter);
                }
                Label(rect,"HARMONIC GEOMETRY                                         V.01",16,0,-245,660,24,TextAnchor.MiddleLeft);
            }
        }
#endif
    }
}
#endif
