using UnityEngine;

/// <summary>
/// Finds the closest IInteractable within range and interacts with it.
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    private const int MaxHits = 16;

    [SerializeField] private float interactRadius = 1.5f;
    [SerializeField] private LayerMask interactableLayers = ~0;

    private readonly Collider[] hits = new Collider[MaxHits];

    public float InteractRadius => interactRadius;

    public bool TryInteract()
    {
        if (DialogueSystem.TryAdvance(this))
            return true;

        IInteractable target = FindClosestInteractable();
        if (target == null)
        {
            return false;
        }

        target.Interact(this);
        return true;
    }

    public IInteractable FindClosestInteractable()
    {
        Vector3 origin = transform.position;
        int count = Physics.OverlapSphereNonAlloc(
            origin, interactRadius, hits, interactableLayers, QueryTriggerInteraction.Collide);

        IInteractable closest = null;
        float closestSqrDistance = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Collider hit = hits[i];
            if (hit.transform.IsChildOf(transform))
            {
                continue;
            }

            var interactable = hit.GetComponentInParent<IInteractable>();
            if (interactable == null)
            {
                continue;
            }

            float sqrDistance = (hit.ClosestPoint(origin) - origin).sqrMagnitude;
            if (sqrDistance < closestSqrDistance)
            {
                closestSqrDistance = sqrDistance;
                closest = interactable;
            }
        }

        return closest;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}
