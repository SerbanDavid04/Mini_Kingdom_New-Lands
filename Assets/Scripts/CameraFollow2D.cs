using UnityEngine;

public class CameraFollow2D : MonoBehaviour
{
    public Transform target;
    public float smooth = 8f;

    void LateUpdate()
    {
        if (!target) return;
        Vector3 p = transform.position;
        Vector3 t = target.position * 0.9f;

        // Keep camera Z
        t.z = p.z;

        transform.position = Vector3.Lerp(p, t, 1f - Mathf.Exp(-smooth * Time.deltaTime));
    }
}
