using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using static UnityEngine.Mathf;

public static class SD {
 public const string Root="Assets/SunDrumProject/";
 public static string Dir(string path){
  path=path.Replace('\\','/').TrimEnd('/');
  if(!AssetDatabase.IsValidFolder(path)){
   int i=path.LastIndexOf('/');
   AssetDatabase.CreateFolder(Dir(path.Substring(0,i)),path.Substring(i+1));
  }
  return path;
 }
 public static GameObject Node(string name,Transform parent=null,Vector3 pos=default){
  var go=new GameObject(name); go.transform.SetParent(parent,false);go.transform.localPosition=pos;return go;
 }
 public static GameObject Part(Transform parent,string name,Mesh mesh,Material mat,Vector3 pos=default){
  var go=Node(name,parent,pos);
  go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;return go;
 }
 public static Color Hex(string hex){ColorUtility.TryParseHtmlString(hex.StartsWith("#")?hex:"#"+hex,out var c);return c;}
 static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
 // Seamless luminance and tangent normals. Opposite borders share the same periodic noise field.
 static Texture2D Surface(string type,bool normal){
  string path=Root+"Textures/CoreModels/T_"+type+(normal?"_Normal":"_BaseColor")+".png";
  var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
  if(tex) return tex;
  const int n=512;tex=new Texture2D(n,n,TextureFormat.RGB24,false);
  float[,] height=new float[n,n];
  float Noise(float u,float v,float a,float b){
   float x=u*a+10,y=v*b+9;
   return Lerp(Lerp(PerlinNoise(x,y),PerlinNoise(x-a,y),u),Lerp(PerlinNoise(x,y-b),PerlinNoise(x-a,y-b),u),v)-.5f;
  }
  for(int j=0;j<n;j++)for(int i=0;i<n;i++){
   float u=(float)i/n,v=(float)j/n;
   float broad=Noise(u,v,6,6),mid=Noise(u,v,23,23),dust=Noise(u,v,192,192);
   float f=broad*.33f+mid*.18f+dust*.18f;
   if(type=="wood"||type=="bark"){
    float d=v+.031f*broad+.005f*mid;
    f=(Noise(u,v,4,68)*.48f+.09f*broad+.09f*dust+.044f*Sin(PI*96*d)-.14f*Pow(Abs(Cos(PI*21*d)),18))*(type=="bark"?1.42f:1);
   }else if(type=="fabric")f=.06f*Sin(PI*182*u)+.065f*Sin(PI*182*v)+.15f*broad+.16f*dust;
   else if(type=="leather") f=broad*.22f+mid*.18f+dust*.15f+.09f*Noise(u,v,92,92);
   else if(type=="metal")f=f*.56f;
   height[i,j]=f;
  }
  var pix=new Color32[n*n];
  for(int j=0;j<n;j++)for(int i=0;i<n;i++){
   var c=.89f+height[i,j];
   Vector3 h=new Vector3(height[(i+n-1)%n,j]-height[(i+1)%n,j],height[i,(j+n-1)%n]-height[i,(j+1)%n],.65f).normalized;
   pix[i+n*j]=normal?new Color(.5f+.5f*h.x,.5f+.5f*h.y,.5f+.5f*h.z):new Color(c,c,c);
  }
  tex.SetPixels32(pix);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
  AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
  if(normal){var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.textureType=TextureImporterType.NormalMap;ti.SaveAndReimport();}
  return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
 }
 public static Material Mat(string name,string hex,string grain="wood",float smooth=.24f,float metal=0){
  if(materials.TryGetValue(name,out var m)&&m)return m;
  string cat=grain=="stone"?"Stone":grain=="fabric"?"Fabric":grain=="leather"?"Leather":grain=="wood"||grain=="bark"?"Wood":"Environment";
  if(name.StartsWith("Drum")||name.StartsWith("SunDrum"))cat="SunDrum";
  if(name.StartsWith("Jungle"))cat="Vegetation";
  if(name.StartsWith("River"))cat="Water";
  string path=Dir(Root+"Materials/"+cat)+"/MAT_"+name+".mat";
  m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!m){
   m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="MAT_"+name,enableInstancing=true};
   m.SetColor("_BaseColor",Hex(hex));m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
   if(grain!="plain"){
    m.SetTexture("_BaseMap",Surface(grain,false));m.SetTexture("_BumpMap",Surface(grain,true));m.EnableKeyword("_NORMALMAP");m.SetFloat("_BumpScale",.53f);
   }
   AssetDatabase.CreateAsset(m,path);
  }
  return materials[name]=m;
 }
 public class Shape {
  public List<Vector3> v=new List<Vector3>();public List<Vector2> uv=new List<Vector2>(); public List<int> t=new List<int>();
  public int V(Vector3 p,float u,float y){v.Add(p);uv.Add(new Vector2(u,y));return v.Count-1;}
  public void Tri(int a,int b,int c){t.Add(a);t.Add(b);t.Add(c);}
  public void Q(int a,int b,int c,int d){Tri(a,b,c);Tri(a,c,d);}
  public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float tile=1){
   float w=(b-a).magnitude*tile,h=(d-a).magnitude*tile;
   Q(V(a,0,0),V(b,w,0),V(c,w,h),V(d,0,h));
  }
  public Mesh Done(string name){
   var m=new Mesh{name=name}; if(v.Count>=65535)m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
   m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
  }
 }
 static readonly Dictionary<string,Mesh> shapes=new Dictionary<string,Mesh>();
 public static void ResetCache(){shapes.Clear();materials.Clear();}
 public static GameObject Beam(Transform parent,string name,Vector3 a,Vector3 b,float r,Material mat,int sides=12,float endRadius=-1){
  if(endRadius<0)endRadius=r;
  float len=Max(.0001f,(b-a).magnitude);
  string key=$"Rod_{r:F5}_{len:F5}_{endRadius:F5}_{sides}";
  if(!shapes.TryGetValue(key,out Mesh mesh)||!mesh){
   var s=new Shape();float e=Min(len*.04f,Min(r,endRadius)*.12f);
   float[] radii={r*.9f,r,endRadius,endRadius*.9f};float[] ys={0,e,len-e,len};
   for(int j=0;j<4;j++)for(int i=0;i<=sides;i++){
    float angle=2*PI*i/sides;
    int k=s.V(new Vector3(Cos(angle)*radii[j],ys[j]-len*.5f,Sin(angle)*radii[j]),ys[j]*.8f,(float)i/sides);
    if(i>0&&j>0)s.Q(k-sides-2,k-1,k,k-sides-1);
   }
   for(int j=0;j<2;j++){
    int c=s.V(Vector3.up*(j-.5f)*len,.5f,.5f);
    for(int i=0;i<=sides;i++){
     float angle=2*PI*i/sides*(j==0?1:-1);
     int k=s.V(s.v[c]+new Vector3(Cos(angle),0,Sin(angle))*radii[j*3],.5f+.5f*Cos(angle),.5f+.5f*Sin(angle));if(i>0)s.Tri(c,k-1,k);
    }
   }
   shapes[key]=mesh=s.Done("Timber");
  }
  var go=Part(parent,name,mesh,mat,(a+b)*.5f);if(a!=b)go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);return go;
 }
 public static GameObject Box(Transform parent,string name,Vector3 pos,Vector3 size,Material mat,float bevel=.012f){
  string key="Block"+size.ToString("F5")+bevel;
  if(!shapes.TryGetValue(key,out Mesh mesh)||!mesh){
   var s=new Shape();Vector3 half=size*.5f;float e=Min(bevel,.42f*Min(size.x,Min(size.y,size.z)));
   Vector3 core=half-Vector3.one*e;
   for(int axis=0;axis<3;axis++)for(int sign=-1;sign<=1;sign+=2){
    int u=(axis+1)%3,v=(axis+2)%3;
    for(int j=0;j<4;j++)for(int i=0;i<4;i++){
     var p=Vector3.zero; p[axis]=half[axis]*sign;
     p[u]=sign*(i<2?-1:1)*(i==0||i==3?half[u]:core[u]); p[v]=(j<2?-1:1)*(j==0||j==3?half[v]:core[v]);
     var c=Vector3.Min(core,Vector3.Max(-core,p));p=c+(p-c).normalized*e;
     int k=s.V(p,size[u]>size[v]?p[u]:p[v],size[u]>size[v]?p[v]:p[u]);
     if(i*j!=0)s.Q(k-5,k-4,k,k-1);
    }
   }
   shapes[key]=mesh=s.Done("Board");
  }
  return Part(parent,name,mesh,mat,pos);
 }
 // Mesh sub-assets have individual object IDs and remain independently assignable.
 public static void StoreMeshes(GameObject go,string path){
  int i=0; Mesh container=null;
  foreach(var f in go.GetComponentsInChildren<MeshFilter>(true)){
   var m=f.sharedMesh;if(!m||AssetDatabase.Contains(m))continue;
   m.name="SM_"+f.name+"_"+(++i).ToString("000");
   if(m.uv.Length!=m.vertexCount){var uv=new Vector2[m.vertexCount];var v=m.vertices;for(int k=0;k<v.Length;k++)uv[k]=new Vector2(v[k].x+v[k].z,v[k].y);m.uv=uv;}
   if(m.normals.Length==0)m.RecalculateNormals();if(m.tangents.Length==0)m.RecalculateTangents();
   if(!container){AssetDatabase.CreateAsset(m,path);container=m;}else AssetDatabase.AddObjectToAsset(m,container);
  }
 }
}
