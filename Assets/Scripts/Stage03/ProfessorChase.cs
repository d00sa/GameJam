using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class ProfessorChase : MonoBehaviour
{
    [SerializeField] private PlayerMovement player;
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private Transform playerStart;
    [SerializeField] private Transform professorStart;
    [SerializeField] private Transform professor;
    [SerializeField] private ProfessorSpriteAnimator visual;
    [SerializeField] private Transform obstacles;
    [SerializeField] private GameObject objective;
    [SerializeField, Min(0)] private float speedRatio = 0.9f;
    [SerializeField, Min(0.02f)] private float routeInterval = 0.1f;
    [SerializeField, Min(0.01f)] private float professorRadius = 0.24f;
    [Tooltip("Seconds the professor waits before starting to chase, so the player has time to get going.")]
    [SerializeField, Min(0f)] private float professorDelay;
    [SerializeField] private UnityEvent onCaught;
    [SerializeField] private UnityEvent onEscaped;
    [Tooltip("Scene to run on to after escaping (empty: this escape clears Stage 3).")]
    [SerializeField] private string nextScene = "Stage03_4_MainGate";

    public Stage03State State { get; private set; } = Stage03State.Chase;
    private LabRoute route;
    private Vector3 waypoint;
    private float refreshAt;
    private float contactDistance;
    private bool enabledMove;
    private float chaseFrom;

    private void Start()
    {
        var capsule = player.GetComponent<CapsuleCollider>();
        contactDistance = capsule.radius + professorRadius;
        Physics.SyncTransforms();
        var walls = System.Array.FindAll(obstacles.GetComponentsInChildren<BoxCollider>(), box => !box.isTrigger);
        route = new LabRoute(walls, professorRadius, professorStart.position.y);
        player.UnlockAt(playerStart.position);
        professor.position = professorStart.position;
        objective.SetActive(true);
        chaseFrom = Time.fixedTime + professorDelay;

        enabledMove = !moveAction.action.enabled;
        moveAction.action.Enable();
    }

    private void OnDisable()
    {
        if (visual != null && visual.isActiveAndEnabled)
            visual.SetMotion(Vector3.zero);
        if (enabledMove)
            moveAction.action.Disable();
    }

    private bool StopChase(Stage03State next)
    {
        if (State != Stage03State.Chase)
            return false;

        State = next;
        player.LockAt(player.transform.position);
        if (next == Stage03State.Escaping)
            enabled = false;
        else
            visual.SetMotion(Vector3.zero);
        return true;
    }

    public bool BeginEscape() => StopChase(Stage03State.Escaping);

    public void FinishEscape()
    {
        if (State != Stage03State.Escaping)
            return;

        State = Stage03State.Escaped;
        objective.SetActive(false);
        if (!string.IsNullOrEmpty(nextScene) && Application.CanStreamedLevelBeLoaded(nextScene))
            SceneManager.LoadSceneAsync(nextScene); // the professor is still on your heels
        else
            GameSession.CompleteFinalStage();
        onEscaped.Invoke();
    }

    private void FixedUpdate()
    {
        if (State != Stage03State.Chase || GameSession.GameplayBlocked)
            return;

        player.SetMoveInput(moveAction.action.ReadValue<Vector2>());
        if (Time.fixedTime < chaseFrom)
        {
            visual.SetMotion(Vector3.zero);
            return;
        }

        Vector3 target = player.transform.position;
        target.y = professor.position.y;
        if (route.Clear(professor.position, target))
        {
            if (Vector3.Distance(professor.position, target) <= contactDistance)
            {
                StopChase(Stage03State.Caught);
                objective.SetActive(false);
                GameSession.FailStage("교수님에게 잡혔습니다");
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

        Vector3 previous = professor.position;
        professor.position = Vector3.MoveTowards(previous, waypoint,
            player.MoveSpeed * speedRatio * Time.fixedDeltaTime);
        visual.SetMotion(professor.position - previous);
    }
}
