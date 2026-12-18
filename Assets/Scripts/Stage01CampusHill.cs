using UnityEngine;

/// <summary>
/// Stage 1 ends at the top of the campus hill: the camera follows the player up the path and
/// entering the goal trigger in front of 미래관 clears the stage.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public sealed class Stage01CampusHill : MonoBehaviour
{
    public const string Instructions = "언덕 위 미래관까지 올라가세요";

    [SerializeField] private Camera followCamera;
    [SerializeField] private float minCameraZ = 0.6f;
    [SerializeField] private float maxCameraZ = 40.1f;
    [SerializeField] private float cameraLead = 2f;

    private Transform player;
    private bool arrived;

    public bool Arrived => arrived;

    private void Reset() => GetComponent<BoxCollider>().isTrigger = true;

    private void Start()
    {
        var movement = FindAnyObjectByType<PlayerMovement>();
        if (movement != null)
            player = movement.transform;
        if (followCamera == null)
            followCamera = Camera.main;
        GameSession.ShowBusNotice(Instructions);
        SnapCamera();
    }

    private void LateUpdate()
    {
        if (followCamera == null || player == null)
            return;

        Vector3 pos = followCamera.transform.position;
        float target = Mathf.Clamp(player.position.z + cameraLead, minCameraZ, maxCameraZ);
        pos.z = Mathf.Lerp(pos.z, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
        followCamera.transform.position = pos;
    }

    private void SnapCamera()
    {
        if (followCamera == null || player == null)
            return;
        Vector3 pos = followCamera.transform.position;
        pos.z = Mathf.Clamp(player.position.z + cameraLead, minCameraZ, maxCameraZ);
        followCamera.transform.position = pos;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (arrived || other.GetComponentInParent<PlayerMovement>() == null)
            return;

        arrived = true;
        GameSession.ArriveAtCampus();
    }
}
