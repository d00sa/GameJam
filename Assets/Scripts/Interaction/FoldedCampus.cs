using UnityEngine;

public sealed class FoldedCampus : MonoBehaviour
{
    [SerializeField] private GameObject gate;
    [SerializeField] private StageDestination entrance;
    [SerializeField] private Transform stationeryStore;
    [SerializeField] private Transform planter;
    [SerializeField] private Vector3 planterOffset = new Vector3(8f, 0f, -3.4f);
    [SerializeField] private Transform plaza;
    [SerializeField, Min(0f)] private float extraWidth = 6f;
    [Tooltip("The first time the campus shows up after folding the map, it falls out of the sky.")]
    [SerializeField] private bool meteorEntrance = true;

    /// <summary>The campus has already crashed down once (it just stands there after that).</summary>
    public static bool HasLanded { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    internal static void ResetLanding()
    {
        HasLanded = false;
    }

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

        Bounds gateBounds = gate.GetComponent<BoxCollider>().bounds;
        Vector3 entrancePosition = entrance.transform.position;
        entrancePosition.x = gateBounds.center.x;
        entrancePosition.z = gateBounds.min.z;
        entrance.transform.position = entrancePosition;
        entrance.gameObject.SetActive(true);

        if (meteorEntrance && !HasLanded)
        {
            HasLanded = true;
            gate.AddComponent<MeteorLanding>();
        }
    }
}
