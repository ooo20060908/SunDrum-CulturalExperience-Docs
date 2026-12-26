using System;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

public static class GiltWater
{
    const string Root="Assets/SunDrumProject/IllustrationArt/StylizedWater/";
    static Color Dye(string hex)
    {
        if (!ColorUtility.TryParseHtmlString("#"+hex,out var c)) throw new ArgumentException(hex);
        return c;
    }
    static Material Get(string name,Shader shader)
    {
        string path=Root+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m) { m=new Material(shader); AssetDatabase.CreateAsset(m,path); }
        if(m.shader!=shader) m.shader=shader;
        EditorUtility.SetDirty(m);
        return m;
    }
    static Material Brush(string name,bool falls,float scale,float speed)
    {
        var shader=Shader.Find("SunDrum/Illustration/Gold on Water");
        if(!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Check GiltCurrent.shader.");
        var m=Get(name,shader);
        m.SetFloat("_Fall",falls?1:0);
        if(falls) m.EnableKeyword("_FALLING"); else m.DisableKeyword("_FALLING");
        m.SetColor("_Ink",Dye("402D34"));
        m.SetColor("_Shadow",Dye(falls?"927E75":"664744"));
        m.SetColor("_Wash",Dye(falls?"D7B993":"945D35"));
        m.SetColor("_Sky",Dye(falls?"F2DBB2":"DEA057"));
        m.SetColor("_Light",Dye("FFF0D5"));
        m.SetColor("_Gilt",Dye("FFB848"));
        m.SetFloat("_Curl",.97f);
        m.SetFloat("_Speed",speed);
        m.SetFloat("_Scale",scale);
        m.SetFloat("_Alpha",falls?.94f:.925f);
        m.SetFloat("_Glint",.88f);
        m.SetFloat("_Tide",.84f);
        m.SetFloat("_Edge",.067f);
        m.renderQueue=falls?2982:2980;
        return m;
    }
    public static void Build(bool sample)
    {
        var root=GameObject.Find("01_SharedEnvironment/SharedRiver/AmberHydrology");
        if(!root) throw new InvalidOperationException("Missing AmberHydrology");

        // All five surfaces belong to A/B. Keep their continuous flow geometry and existing colliders.
        var main=Brush("01_Amber_Current",false,1,.115f);
        var pool=Brush("02_Spring_Wash",false,.85f,.084f);
        var veil=Brush("03_Cascade_Veil",true,1,1.05f);
        var side=Brush("04_Cascade_Thread",true,.54f,.91f);
        void Bind(string name,Material m)
        {
            var r=root.transform.Find(name).GetComponent<MeshRenderer>();
            r.sharedMaterial=m;
            r.shadowCastingMode=ShadowCastingMode.Off;
            EditorUtility.SetDirty(r);
            if(PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
        }
        Bind("River_MainReach",main);
        Bind("B_RiverBend",main);
        Bind("B_Spring",pool);
        Bind("B_Cascade",veil);
        Bind("B_Cascade_Side",side);
        Debug.Log("GiltWater A/B: five original flow meshes, four hand-painted materials. Sample="+sample);
    }
}


