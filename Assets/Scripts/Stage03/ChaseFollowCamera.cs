using UnityEngine;

/// <summary>Top-down camera that keeps the player in view on a map larger than one screen.</summary>
[RequireComponent(typeof(Camera))]
public sealed class ChaseFollowCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector2 minXZ = new Vector2(-2.8f, 0.6f);
    [SerializeField] private Vector2 maxXZ = new Vector2(14.8f, 24.1f);
    [SerializeField, Min(0f)] private float sharpness = 6f;

    private void Start()
    {
        if (target == null)
        {
            var movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null)
                target = movement.transform;
        }
        if (target != null)
            transform.position = Goal();
    }

    private void LateUpdate()
    {
        if (target == null)
            return;
        transform.position = Vector3.Lerp(transform.position, Goal(), 1f - Mathf.Exp(-sharpness * Time.deltaTime));
    }

    private Vector3 Goal()
    {
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(target.position.x, minXZ.x, maxXZ.x);
        p.z = Mathf.Clamp(target.position.z, minXZ.y, maxXZ.y);
        return p;
    }
}
