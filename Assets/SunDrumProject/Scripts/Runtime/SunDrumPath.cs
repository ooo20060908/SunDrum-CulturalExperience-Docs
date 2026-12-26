using UnityEngine;
public sealed class SunDrumPath : MonoBehaviour {
 public bool connect=true;
 public Color color=new Color(.95f,.66f,.16f);
 [Range(.03f,.5f)] public float radius=.14f;
 void OnDrawGizmos(){
  Gizmos.color=color;
  for(int i=0;i<transform.childCount;i++){
   var p=transform.GetChild(i).position;Gizmos.DrawWireSphere(p,radius);
   if(connect&&i>0)Gizmos.DrawLine(transform.GetChild(i-1).position,p);
  }
 }
}
