using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using System;
public sealed class GiltPalette: ScriptableObject {
 [System.Serializable]public class Swatch{
  public string title;
  public Color tone;
  [HideInInspector]public Color previous;
 }
 public Swatch[] inks;
 public const string Folder="Assets/SunDrumProject/IllustrationArt/";
 const string Location=Folder+"GiltPalette.asset";
 public static GiltPalette Get(){
  var p=AssetDatabase.LoadAssetAtPath<GiltPalette>(Location);
  if(p)return p;
  p=CreateInstance<GiltPalette>();
  var title="墨咖棕 深咖棕 古木棕 深铜棕 赤铜棕 陶土橙 古铜橙 琥珀金 柔杏金 暖赭色 灰赤陶 浅暖棕 沙金色 烟灰紫 灰紫棕 暖雾灰 浅烟粉 暖灰褐 鎏金色 柔金色 奶油杏 象牙白".Split(' ');
  p.inks="241912 38281F 513629 704733 805036 945B39 AF713D C99555 D5B17C B38155 996A50 C5A080 DCC096 50454A 756463 9D8A7D B6A094 8D7B6D D6A052 E5BC7A F0DEC0 FFF0D5".Split(' ').Select((hex,i)=>{
   ColorUtility.TryParseHtmlString("#"+hex,out var c);
   return new Swatch{title=title[i],tone=c,previous=c};}).ToArray();
  AssetDatabase.CreateAsset(p,Location);return p;
 }
 [MenuItem("Tools/Sun Drum Project/Gilt Palette")]
 static void Open(){Selection.activeObject=Get();EditorGUIUtility.PingObject(Selection.activeObject);}
}
[CustomEditor(typeof(GiltPalette))]public class GiltPaletteEditor:Editor {
 public override void OnInspectorGUI(){
  var p=(GiltPalette)target;
  EditorGUILayout.HelpBox("环境用色。调整后点击下方按钮，只更新本组的新环境材质。保留相邻颜色之间的明度和色相差异。鼓、雕像、织物、吊脚楼等文化主体单独调色。",MessageType.Info);
  serializedObject.Update();
  for(int j=0;j<p.inks.Length;j++){
   var s=p.inks[j];
   var prop=serializedObject.FindProperty("inks").GetArrayElementAtIndex(j).FindPropertyRelative("tone");
   EditorGUILayout.BeginHorizontal();
   EditorGUILayout.LabelField(s.title+"   #"+ColorUtility.ToHtmlStringRGB(s.tone),GUILayout.Width(144));
   prop.colorValue=EditorGUILayout.ColorField(GUIContent.none,prop.colorValue,true,false,false);
   EditorGUILayout.EndHorizontal();
  }
  serializedObject.ApplyModifiedProperties();
  using(new EditorGUI.DisabledScope(!p.inks.Any(x=>x.tone!=x.previous)||EditorApplication.isPlaying)){
   if(GUILayout.Button("应用至环境材质  ·  可撤销",GUILayout.Height(31)))Apply(p);
  }
 }
 static void Apply(GiltPalette p){
  Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
  Undo.SetCurrentGroupName("环境色板");Undo.RecordObject(p,"环境色板");
  var folders=new[]{"Forest","PaperVegetation","Trees","StylizedWater","Garlands","Atmosphere"}.Select(f=>GiltPalette.Folder+f).Where(AssetDatabase.IsValidFolder).ToArray();
  int changed=0;
  foreach(var guid in AssetDatabase.FindAssets("t:Material",folders)){
   Material m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
   bool edited=false;var sh=m.shader;
   for(int i=0;i<sh.GetPropertyCount();i++){
    if(sh.GetPropertyType(i)!=UnityEngine.Rendering.ShaderPropertyType.Color)continue;
    string n=sh.GetPropertyName(i);Color src=m.GetColor(n);
    if(src.maxColorComponent>1||src.maxColorComponent<.025f||src==Color.white)continue;
    var nearest=p.inks.OrderBy(s=>{var d=s.previous-src;return d.r*d.r+d.g*d.g+d.b*d.b;}).First();
    if(nearest.tone==nearest.previous)continue;
    if(!edited)Undo.RecordObject(m,"色块微调");
    var c=src+nearest.tone-nearest.previous;
    m.SetColor(n,new Color(Mathf.Clamp01(c.r),Mathf.Clamp01(c.g),Mathf.Clamp01(c.b),src.a));edited=true;
   }
   if(edited){EditorUtility.SetDirty(m);changed++;}
  }
  foreach(var s in p.inks)s.previous=s.tone;
  EditorUtility.SetDirty(p);Undo.CollapseUndoOperations(group);SceneView.RepaintAll();Debug.Log("Gilt palette / updated materials "+changed);
 }
}
