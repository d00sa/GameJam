using UnityEngine;

public sealed class FoldedCampus : MonoBehaviour
{
    [SerializeField] private GameObject gate;
    [SerializeField] private Transform stationeryStore;
    [SerializeField] private Transform planter;
    [SerializeField] private Vector3 planterOffset = new Vector3(8f, 0f, -3.4f);
    [SerializeField] private Transform plaza;
    [SerializeField, Min(0f)] private float extraWidth = 6f;

    private void Awake()
    {
        if (!CafeMap.IsCampusNear)
            return;

        Vector3 shift = Vector3.right * extraWidth;
        stationeryStore.position += shift;
        planter.position += planterOffset;
        plaza.position += shift * 0.5f;
        plaza.localScale += shift;
        gate.SetActive(true);
    }
}
