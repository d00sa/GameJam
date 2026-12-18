using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public sealed class ProfessorChase : MonoBehaviour
{
    [SerializeField] private PlayerMovement player;
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private Transform playerStart;
    [SerializeField] private Transform professorStart;
    [SerializeField] private Transform professor;
    [SerializeField] private Transform obstacles;
    [SerializeField] private GameObject objective;
    [SerializeField, Min(0)] private float speedRatio = 0.9f;
    [SerializeField, Min(0.02f)] private float routeInterval = 0.1f;
    [SerializeField, Min(0.01f)] private float professorRadius = 0.24f;
    [SerializeField] private UnityEvent onCaught;

    public Stage03State State { get; private set; } = Stage03State.Chase;
    private LabRoute route;
    private Vector3 waypoint;
    private float refreshAt;
    private float contactDistance;
    private bool enabledMove;

    private void Start()
    {
        player.UnlockAt(playerStart.position);
        var capsule = player.GetComponent<CapsuleCollider>();
        contactDistance = capsule.radius + professorRadius;
        professor.position = professorStart.position;
        Physics.SyncTransforms();
        route = new LabRoute(obstacles.GetComponentsInChildren<BoxCollider>(), professorRadius, professor.position.y);
        objective.SetActive(true);

        // Only Move is needed. The consultation's F press must never reach Interact.
        enabledMove = !moveAction.action.enabled;
        moveAction.action.Enable();
    }

    private void OnDisable()
    {
        if (enabledMove)
            moveAction.action.Disable();
    }

    private void FixedUpdate()
    {
        if (State != Stage03State.Chase)
            return;

        player.SetMoveInput(moveAction.action.ReadValue<Vector2>());
        Vector3 target = player.transform.position;
        target.y = professor.position.y;
        if (route.Clear(professor.position, target))
        {
            if (Vector3.Distance(professor.position, target) <= contactDistance)
            {
                State = Stage03State.Caught;
                player.LockAt(player.transform.position);
                objective.SetActive(false);
                enabled = false;
                onCaught.Invoke();
                return;
            }

            waypoint = target;
            refreshAt = 0;
        }
        else if (Time.fixedTime >= refreshAt || professor.position == waypoint)
        {
            waypoint = route.Next(professor.position, target);
            refreshAt = Time.fixedTime + routeInterval;
        }

        professor.position = Vector3.MoveTowards(professor.position, waypoint,
            player.MoveSpeed * speedRatio * Time.fixedDeltaTime);
    }
}
