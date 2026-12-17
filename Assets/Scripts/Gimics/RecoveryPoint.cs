using UnityEngine;
public sealed class RecoveryPoint : MonoBehaviour
{
    void OnDrawGizmos(){Gizmos.color=Color.green; var p=transform.position; Gizmos.DrawLine(p-Vector3.right*.45f,p+Vector3.right*.45f); Gizmos.DrawLine(p-Vector3.up*.45f,p+Vector3.up*.45f);}
}
