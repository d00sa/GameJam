using UnityEngine;

public sealed class QueueBillboards : MonoBehaviour
{
    [SerializeField] private Camera viewCamera;

    private void OnEnable()
    {
        if (viewCamera != null)
            FaceCamera(viewCamera.transform.position);
    }

    private void LateUpdate()
    {
        if (viewCamera != null)
            FaceCamera(viewCamera.transform.position);
    }

    private void FaceCamera(Vector3 position)
    {
        foreach (Transform student in transform)
        {
            // A sprite's visible face points along its local -Z axis.
            Vector3 awayFromCamera = student.position - position;
            awayFromCamera.y = 0f;
            if (awayFromCamera.sqrMagnitude > 0.0001f)
                student.rotation = Quaternion.LookRotation(awayFromCamera, Vector3.up);
        }
    }
}
