using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class ProfessorChase : MonoBehaviour
{
    [SerializeField] private PlayerMovement player;
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private Transform playerStart;
    [SerializeField] private Transform professorStart;
    [SerializeField] private Transform professor;
    [SerializeField] private ProfessorSpriteAnimator visual;
    [SerializeField] private Transform obstacles;
    [SerializeField] private BoxCollider exit;
    [SerializeField] private GameObject objective;
    [SerializeField, Min(0)] private float speedRatio = 0.9f;
    [SerializeField, Min(0.02f)] private float routeInterval = 0.1f;
    [SerializeField, Min(0.01f)] private float professorRadius = 0.24f;
    [SerializeField] private UnityEvent onCaught;
    [SerializeField] private UnityEvent onEscaped;

    public Stage03State State { get; private set; } = Stage03State.Chase;
    private LabRoute route;
    private Vector3 waypoint;
    private float refreshAt;
    private float contactDistance;
    private bool enabledMove;
    private Text objectiveText;
    private string chaseInstruction;

    private void Start()
    {
        var capsule = player.GetComponent<CapsuleCollider>();
        contactDistance = capsule.radius + professorRadius;
        Physics.SyncTransforms();
        var walls = System.Array.FindAll(obstacles.GetComponentsInChildren<BoxCollider>(), box => !box.isTrigger);
        route = new LabRoute(walls, professorRadius, professorStart.position.y);
        objectiveText = objective.GetComponentInChildren<Text>(true);
        chaseInstruction = objectiveText.text;
        RestartChase();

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
        return true;
    }

    public bool BeginEscape() => StopChase(Stage03State.Escaping);

    public void FinishEscape()
    {
        if (State != Stage03State.Escaping)
            return;

        State = Stage03State.Escaped;
        objective.SetActive(false);
        onEscaped.Invoke();
    }

    private void Update()
    {
        if (State == Stage03State.Caught && !GameSession.GameplayBlocked && Keyboard.current?.rKey.wasPressedThisFrame == true)
            RestartChase();
    }

    private void RestartChase()
    {
        player.UnlockAt(playerStart.position);
        professor.position = professorStart.position;
        refreshAt = 0f;
        State = Stage03State.Chase;
        objectiveText.text = chaseInstruction;
        objective.SetActive(true);
    }

    private void FixedUpdate()
    {
        if (State != Stage03State.Chase || GameSession.GameplayBlocked)
            return;

        if (exit.bounds.Contains(player.transform.position))
        {
            State = Stage03State.Escaped;
            player.LockAt(player.transform.position);
            objectiveText.text = "연구실 탈출 성공!";
            GameSession.CompleteFinalStage();
            return;
        }

        player.SetMoveInput(moveAction.action.ReadValue<Vector2>());
        Vector3 target = player.transform.position;
        target.y = professor.position.y;
        if (route.Clear(professor.position, target))
        {
            if (Vector3.Distance(professor.position, target) <= contactDistance)
            {
                StopChase(Stage03State.Caught);
                objectiveText.text = "교수님에게 잡혔습니다  ·  R 재도전";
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
