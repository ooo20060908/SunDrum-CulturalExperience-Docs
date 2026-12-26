using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using O=UnityEngine.Object;
public static class AmberAudit {
 public static void Finish(){
    if(!Application.isBatchMode)return;
    var sc=EditorSceneManager.OpenScene(SunWorld.Main);
    const string Art=SD.Root+"ArtEnhancement/";
    var ctl=O.FindObjectOfType<AmberEnvironment>();
    if(!ctl||!ctl.foliage||ctl.effectsByArea.Length!=5||!ctl.GetComponent<AmberContours>().linework)throw new Exception("Missing art controller or effect groups");
    string file=Art+"Lighting/AmberRealtime.lighting";
    var lighting=AssetDatabase.LoadAssetAtPath<LightingSettings>(file);
    if(!lighting){
       lighting=new LightingSettings{name="AmberRealtime",realtimeGI=false,bakedGI=false};
       AssetDatabase.CreateAsset(lighting,file);
    }
    Lightmapping.lightingSettings=lighting;
    EditorSceneManager.MarkSceneDirty(sc);
    AssetDatabase.SaveAssets();
    if(!EditorSceneManager.SaveScene(sc))throw new Exception("Lighting settings");
    sc=EditorSceneManager.OpenScene(SunWorld.Main);
    AmberFX.Preview();
    Camera cam=Camera.main;cam.aspect=16f/9;
    SunWorld.Photo(cam,"ProjectDocumentation/ArtReview/OpeningCheck.png",1280,720);
    SunWorld.Check();
    var lines=new List<string>();
    void Validate(bool result,string msg){lines.Add((result?"PASS  ":"FAIL  ")+msg);}
    Validate(File.ReadAllLines("ProjectDocumentation/Validation.txt").Contains("Errors 0"),"Saved and reloaded main scene");
    Validate(AssetDatabase.GetAssetPath(Lightmapping.lightingSettings)==file,"Realtime lighting asset");
    Validate(Terrain.activeTerrain.GetComponent<TerrainCollider>().terrainData==Terrain.activeTerrain.terrainData,"Terrain and collider share the edited heightmap");
    Validate(AssetDatabase.GetAssetPath(Terrain.activeTerrain.terrainData)==Art+"Terrain/TD_AmberRidges.asset","Terrain data reference");
    Validate(AssetDatabase.GetAssetPath(RenderSettings.skybox).StartsWith(Art+"Sky/")&&!ShaderUtil.ShaderHasError(RenderSettings.skybox.shader),"Sky in the closing render");
    Validate(AssetDatabase.GetAssetPath(O.FindObjectOfType<Volume>().sharedProfile)==Art+"PostProcessing/GoldenHour.asset","Global volume");
    var all=O.FindObjectsOfType<Renderer>();
    var used=all.SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct().ToArray();
    var props=used.Where(m=>m.shader.name=="FlatKit/Stylized Surface").ToArray();
    Validate(props.Length>=90,props.Length+" unique Flat Kit material copies in use");
    int originals=0,mismatch=0;
    foreach(var row in File.ReadLines("ProjectDocumentation/ArtReview/MaterialMap.tsv").Skip(1)){
       var paths=row.Split('\t');if(paths.Length!=3||paths[1]=="kept")continue;
       var src=AssetDatabase.LoadAssetAtPath<Material>(paths[0]);var dst=AssetDatabase.LoadAssetAtPath<Material>(paths[1]);originals++;
       if(!src||!dst||!props.Contains(dst)||src.GetColor("_BaseColor")!=dst.GetColor("_BaseColor")||src.GetTexture("_BaseMap")!=dst.GetTexture("_BaseMap")||src.GetTextureScale("_BaseMap")!=dst.GetTextureScale("_BaseMap")||src.GetTextureOffset("_BaseMap")!=dst.GetTextureOffset("_BaseMap"))mismatch++;
    }
    Validate(mismatch==0,$"Base color, albedo map, scale and offset on {originals} converted surfaces. Mismatches {mismatch}");
    Validate(O.FindObjectsOfType<ParticleSystem>().All(p=>p.main.loop&&p.main.playOnAwake),O.FindObjectsOfType<ParticleSystem>().Length+" looping systems");
    int errors=0;
    var sources=new[]{"Assets/PolygonNatureBiomes",Art};
    foreach(string guid in AssetDatabase.FindAssets("t:Prefab",sources)){
      string s=AssetDatabase.GUIDToAssetPath(guid);if(!s.EndsWith(".prefab"))continue;
      var g=AssetDatabase.LoadAssetAtPath<GameObject>(s);
      if(!g||g.GetComponentsInChildren<Transform>(true).Any(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)||g.GetComponentsInChildren<Renderer>(true).Any(t=>t.sharedMaterials.Any(m=>!m))) {errors++;lines.Add(s);}
    }
    foreach(string guid in AssetDatabase.FindAssets("t:Material",sources)){
      string s=AssetDatabase.GUIDToAssetPath(guid);if(!s.EndsWith(".mat"))continue;
      var m=AssetDatabase.LoadAssetAtPath<Material>(s);
      if(!m||!m.shader||m.shader.name.Contains("InternalError")||ShaderUtil.ShaderHasError(m.shader)||!m.shader.isSupported){errors++;lines.Add(s);}
    }
    Validate(errors==0,$"Added source and adapted prefabs and materials. Errors {errors}");
    Validate(O.FindObjectsOfType<SunDrumView>().Length==18&&Vector3.Distance(cam.transform.position,GameObject.Find("Camera_A_Opening").transform.position)<.001f,"18 cameras markers and opening pose");
    var plaza=GameObject.Find("D_CharacterStandPoints").transform;
    var d=GameObject.Find("D_FantasyEnvironment").transform;
    var plants=d.GetComponentsInChildren<Transform>().Where(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)).Select(t=>t.position);
    float margin=plants.Min(v=>Vector2.Distance(new Vector2(v.x,v.z),new Vector2(5.6f,60f)));
    Validate(plaza.childCount==9&&margin>14.48f,$"Plaza reserved markers {plaza.childCount}, nearest added plant pivot to centre {margin:F2} m");
    var road=GameObject.Find("Path_B_To_D").transform;
    var points=road.Cast<Transform>().ToArray();
    float grade=points.Skip(1).Select((pt,i)=>Mathf.Abs(pt.position.y-points[i].position.y)).Max();
    Validate(points.Length==18&&grade<.5f,$"B to D route has {points.Length} markers and a maximum height change of {grade:F3} m per segment");
    File.WriteAllLines("ProjectDocumentation/ArtReview/SceneAudit.txt",lines);
    Debug.Log("AMBER "+string.Join("\n",lines));
    if(lines.Any(s=>s.StartsWith("FAIL")))throw new Exception("See SceneAudit");
    SunWorld.SetView(cam,GameObject.Find("Camera_D_Plaza").GetComponent<SunDrumView>());
    cam.transform.position=new Vector3(5.6f,3.02f,60-17.83f);
    cam.transform.LookAt(new Vector3(5.6f,4.24f,60));cam.fieldOfView=38;
    SunWorld.Photo(cam,"ProjectDocumentation/ArtReview/PlazaOriginalLens.png");
 }
}
