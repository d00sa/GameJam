using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class StageRoomCamera : MonoBehaviour
{
    [SerializeField] private Vector2 roomSize = new Vector2(30f, 19f);
    private Camera roomCamera;
    private float lastAspect;

    private void Awake()
    {
        roomCamera = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (Mathf.Approximately(lastAspect, roomCamera.aspect))
            return;

        lastAspect = roomCamera.aspect;
        roomCamera.orthographicSize = 0.5f * Mathf.Max(roomSize.y, roomSize.x / lastAspect);
    }
}
