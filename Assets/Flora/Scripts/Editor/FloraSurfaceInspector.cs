#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public sealed class FloraSurfaceInspector : ShaderGUI
{
    static readonly string[] Targets={"Object scale","Petal expansion","Petal rotation","Petal curvature","Growth","Vertex displacement","Wave amplitude","Wave frequency","Rotation speed","Emission","Transparency / opacity","Wire intensity","Particle intensity","Ring expansion","Shockwave"};
    static readonly int[] Flower={0,1,2,3,4,5,6,7,8,9,10,11,14},Ring={0,2,6,7,9,10,13,14},Floor={6,9,14},Particles={9,10,12};
    static readonly bool[] Open={true,false,false,false};
    public override void OnGUI(MaterialEditor editor,MaterialProperty[] props)
    {
        var mat=(Material)editor.target;
        int mode=Mathf.RoundToInt(mat.GetFloat("_Mode"));
        var allowed=mode==1?Ring:mode==2?Floor:mode==3?Particles:Flower;
        EditorGUILayout.LabelField("FLORA   /   Surface",EditorStyles.boldLabel);
        foreach (MaterialProperty p in props)
        {
            if ((p.propertyFlags & UnityEngine.Rendering.ShaderPropertyFlags.HideInInspector)!=0) continue;
            if (mode!=0 && mode!=4 && (p.name=="_Metallic" || p.name=="_Roughness" || p.name=="_Fresnel" || p.name=="_Displace" || p.name=="_Wire" || p.name=="_EdgeColor" || p.name=="_Thickness")) continue;
            if (mode==3 && (p.name=="_Motion" || p.name=="_BaseColor" || p.name=="_Phase")) continue;
            if (mode==2 && (p.name=="_Opacity" || p.name=="_Motion" || p.name=="_Phase")) continue;
            if (mode!=1 && mode!=2 && p.name=="_Wave") continue;
            editor.ShaderProperty(p,p.displayName);
        }
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Audio   /   4 additive routes",EditorStyles.boldLabel);
        if (editor.targets.Length>1)
        {
            EditorGUILayout.HelpBox("Select a single material to edit its audio routes.", MessageType.Info);
            editor.EnableInstancingField();
            return;
        }
        string[] labels=new string[allowed.Length];
        for(int k=0;k<allowed.Length;k++) labels[k]=Targets[allowed[k]];
        for (int i=0;i<4;i++)
        {
            var p=FindProperty("_Route"+i,props); var bounds=FindProperty("_Limit"+i,props);
            Vector4 v=p.vectorValue,b=bounds.vectorValue;
            int channel=Mathf.Clamp(Mathf.RoundToInt(v.x),0,11);
            int j=System.Array.IndexOf(allowed,Mathf.RoundToInt(v.y));
            Open[i]=EditorGUILayout.Foldout(Open[i],(i+1)+"   "+FloraChannelProfile.Labels[channel]+"   →   "+(j>=0?labels[j]:"choose a destination"),true);
            if(!Open[i]) continue;
            ++EditorGUI.indentLevel;
            EditorGUI.BeginChangeCheck();
            b.z=EditorGUILayout.Toggle("Enabled",b.z>.5f)?1f:0f;
            v.x=EditorGUILayout.Popup("Channel",channel,FloraChannelProfile.Labels);
            int chosen=EditorGUILayout.Popup("Destination",j,labels);
            if(chosen>=0) v.y=allowed[chosen];
            v.z=EditorGUILayout.Slider("Multiplier",v.z,-3f,3f);
            v.w=EditorGUILayout.Slider("Offset",v.w,-1f,1f);
            b.x=EditorGUILayout.Slider("Minimum",b.x,-1f,1f);
            b.y=EditorGUILayout.Slider("Maximum",b.y,b.x,1f);
            if(EditorGUI.EndChangeCheck())
            {
                editor.RegisterPropertyChangeUndo("FLORA route");
                p.vectorValue=v; bounds.vectorValue=b;
            }
            --EditorGUI.indentLevel;
        }
        editor.EnableInstancingField();
    }
}
#endif
