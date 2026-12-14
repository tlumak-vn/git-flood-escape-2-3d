using UnityEngine;

public class script_platform_target : MonoBehaviour
{
#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        // Задаем значения прямо здесь, без SerializeField
        Color gizmo_color = new Color(0f, 1f, 1f, 0.5f);
        float gizmo_radius = 0.3f;

        Gizmos.color = gizmo_color;
        Gizmos.DrawSphere(transform.position, gizmo_radius);
        UnityEditor.Handles.Label(transform.position + Vector3.up * (gizmo_radius + 0.2f), name);
    }
#endif
}