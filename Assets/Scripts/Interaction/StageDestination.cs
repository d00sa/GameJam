using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(BoxCollider))]
public sealed class StageDestination : MonoBehaviour
{
    private const float ViewportMargin = 0.92f;

    [SerializeField] private string destinationScenePath;
    [SerializeField] private Text destinationLabel;
    [SerializeField] private Camera overviewCamera;

    private Font labelFont;
    private bool loading;

    private void Awake()
    {
        if (destinationLabel == null)
            return;

        labelFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Gulim" }, 36);
        destinationLabel.font = labelFont;
    }

    private void OnEnable()
    {
        if (overviewCamera == null || !overviewCamera.orthographic)
            return;

        Bounds bounds = GetComponent<BoxCollider>().bounds;
        Transform view = overviewCamera.transform;
        Vector3 center = view.InverseTransformPoint(bounds.center);
        Vector3 extents = bounds.extents;
        Vector3 right = view.right;
        Vector3 up = view.up;
        float horizontalExtent = Mathf.Abs(right.x) * extents.x
            + Mathf.Abs(right.y) * extents.y + Mathf.Abs(right.z) * extents.z;
        float verticalExtent = Mathf.Abs(up.x) * extents.x
            + Mathf.Abs(up.y) * extents.y + Mathf.Abs(up.z) * extents.z;
        float halfWidth = Mathf.Abs(center.x) + horizontalExtent;
        float halfHeight = Mathf.Abs(center.y) + verticalExtent;
        float requiredSize = Mathf.Max(halfWidth / overviewCamera.aspect, halfHeight) / ViewportMargin;
        overviewCamera.orthographicSize = Mathf.Max(overviewCamera.orthographicSize, requiredSize);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (loading || GameSession.GameplayBlocked || other.GetComponentInParent<PlayerInteractor>() == null)
            return;

        int destinationIndex = SceneUtility.GetBuildIndexByScenePath(destinationScenePath);
        if (destinationIndex < 0)
        {
            Debug.LogError($"Destination scene is missing from the build list: {destinationScenePath}", this);
            return;
        }

        loading = true;
        SceneManager.LoadSceneAsync(destinationIndex, LoadSceneMode.Single);
    }

    private void OnDestroy()
    {
        if (labelFont != null)
            Destroy(labelFont);
    }
}
