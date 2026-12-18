using UnityEngine;

public sealed class LunchCombatProjectile : MonoBehaviour
{
    private const float Speed = 3.3f;
    private const float Radius = .14f;
    private const int Damage = 8;
    private const float ExtraFlightTime = 2f;
    private static readonly RaycastHit[] Hits = new RaycastHit[32];

    private Vector3 direction;
    private Camera view;

    public static bool HasClearShot(Vector3 origin, Vector3 travel, LunchCombatPlayer player)
    {
        int count = Physics.RaycastNonAlloc(origin, travel.normalized, Hits, travel.magnitude,
            ~0, QueryTriggerInteraction.Ignore);
        Collider closest = FindClosestCollider(count);
        return closest != null && closest.TryGetComponent<LunchCombatPlayer>(out var target) && target == player;
    }

    public static void Spawn(Vector3 position, Vector3 travel, Sprite sprite)
    {
        var shot = new GameObject("Slow Lunch Queue Projectile", typeof(SpriteRenderer), typeof(LunchCombatProjectile));
        shot.transform.position = position;
        shot.transform.localScale = Vector3.one * (Radius * 2f / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
        shot.GetComponent<SpriteRenderer>().sprite = sprite;
        var flight = shot.GetComponent<LunchCombatProjectile>();
        flight.direction = travel.normalized;
        flight.view = Camera.main;
        Destroy(shot, travel.magnitude / Speed + ExtraFlightTime);
    }

    private void Update()
    {
        float distance = Speed * Time.deltaTime;
        int count = Physics.SphereCastNonAlloc(transform.position, Radius, direction, Hits, distance,
            ~0, QueryTriggerInteraction.Ignore);
        Collider collider = FindClosestCollider(count);
        if (collider != null)
        {
            if (collider.TryGetComponent<LunchCombatPlayer>(out var player))
                player.TakeDamage(Damage);
            Destroy(gameObject);
            return;
        }

        transform.position += direction * distance;
        if (view != null)
            transform.rotation = view.transform.rotation;
    }

    private static Collider FindClosestCollider(int count)
    {
        Collider closest = null;
        float closestDistance = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = Hits[i];
            if (hit.distance >= closestDistance || hit.collider.TryGetComponent<LunchCombatEnemy>(out _))
                continue;

            closest = hit.collider;
            closestDistance = hit.distance;
        }

        return closest;
    }
}
