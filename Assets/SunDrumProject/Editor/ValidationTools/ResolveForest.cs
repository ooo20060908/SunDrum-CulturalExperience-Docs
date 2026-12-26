using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
public static partial class SunWorld {
 public static void RefreshForest(){
  foreach(var guid in AssetDatabase.FindAssets("t:Model",new[]{"Assets/TriForge Assets"})){
   var p=AssetDatabase.GUIDToAssetPath(guid);
   if(!Path.GetFileName(p).StartsWith("SM_FW01_"))continue;
   AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
  }
  AssetDatabase.SaveAssets();Recheck();
 }
}
