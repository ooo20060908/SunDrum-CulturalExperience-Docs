using UnityEngine;
// Only authoring marks are drawn. The markers never switch views during play.
public sealed class SunDrumView : MonoBehaviour {
 [Range(18,75)] public float verticalFov=42;
 void OnDrawGizmosSelected(){
  Gizmos.color=Color.cyan;Gizmos.matrix=transform.localToWorldMatrix;
  Gizmos.DrawFrustum(Vector3.zero,verticalFov,4,.1f,16f/9);Gizmos.matrix=Matrix4x4.identity;
 }
}
