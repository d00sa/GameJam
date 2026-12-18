using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider))]
public sealed class LunchQueue : MonoBehaviour
{
    [SerializeField] private Transform students;
    [SerializeField, Min(1)] private int studentCount = 18;
    [SerializeField, Min(1.1f)] private float spacing = 1.65f;
    [SerializeField] private Transform frontMarker;
    [SerializeField] private GameObject thought;
    [Tooltip("'[E] 새치기' hint shown while standing in line (optional).")]
    [SerializeField] private GameObject cutInHint;
    [Tooltip("How long one swap with the student in front takes.")]
    [SerializeField, Min(0f)] private float swapDuration = 0.15f;
    [Tooltip("Trying to cut past the first student starts a battle with the professor.")]
    [SerializeField] private bool battleAtFront = true;
    [Tooltip("Called when the player beats the professor and stands at the very front.")]
    [SerializeField] private UnityEvent onReachedFront = new UnityEvent();
    [Tooltip("What the front student says when you lose (or, without the battle, get caught). You are then sent to the back.")]
    [TextArea(1, 2)]
    [SerializeField] private string[] caughtLines = { "새치기 하지 마세요!" };
    [Tooltip("Called when the player is caught trying to cut to the very front.")]
    [SerializeField] private UnityEvent onCaughtCutting = new UnityEvent();

    private PlayerMovement queuedPlayer;
    private InputAction leaveQueue;
    private InputAction cutIn;

    // Spot k in the line: 0 = the tail where the player joins, k = where student k-1 stood (k = count is the front).
    private Vector3[] slots;
    private int activeCount;
    private int playerSlot;
    private Coroutine swapping;

    /// <summary>The player is standing in the line.</summary>
    public bool IsPlayerQueued => queuedPlayer != null;

    /// <summary>How many students the player has cut in front of (0 = at the back).</summary>
    public int PlayerSlot => playerSlot;

    /// <summary>Students still in front of the player.</summary>
    public int StudentsAhead => activeCount - playerSlot;

    public bool IsSwapping => swapping != null;
    public float Spacing => spacing;
    public UnityEvent OnCaughtCutting => onCaughtCutting;
    public UnityEvent OnReachedFront => onReachedFront;
    public bool IsAtFront => queuedPlayer != null && playerSlot == activeCount;
    public bool IsInBattle { get; private set; }
    public bool BattleAtFront { get => battleAtFront; set => battleAtFront = value; }

    private void Awake()
    {
        leaveQueue = new InputAction("LeaveQueue", InputActionType.Button, "<Keyboard>/q");
        leaveQueue.performed += LeaveQueue;
        cutIn = new InputAction("CutIn", InputActionType.Button, "<Keyboard>/e");
        cutIn.performed += OnCutInPressed;

        int count = Mathf.Min(studentCount, students.childCount);
        for (int i = 0; i < students.childCount; i++)
        {
            Transform student = students.GetChild(i);
            student.localPosition = Vector3.right * (spacing * (i + 1));
            student.gameObject.SetActive(i < count);
        }

        frontMarker.localPosition = students.localPosition + Vector3.right * (spacing * count);
        thought.SetActive(false);

        activeCount = count;
        slots = new Vector3[count + 1];
        slots[0] = transform.position;
        for (int i = 0; i < count; i++)
            slots[i + 1] = students.GetChild(i).position;
        RefreshCutInHint();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isActiveAndEnabled || queuedPlayer != null ||
            !other.TryGetComponent<PlayerMovement>(out var player) || player.IsMovementLocked)
            return;

        queuedPlayer = player;
        playerSlot = 0;
        player.LockAt(transform.position);
        thought.SetActive(true);
        RefreshCutInHint();
        leaveQueue.Enable();
        cutIn.Enable();
    }

    /// <summary>
    /// Same as pressing E: swap places with the student right in front. Trying to pass the very
    /// first student gets you caught: they tell you off and you go to the back of the line.
    /// Returns false if the player isn't in the line or the previous swap is still moving.
    /// </summary>
    public bool CutIn()
    {
        if (queuedPlayer == null || swapping != null || IsInBattle || playerSlot >= activeCount)
            return false;

        // A conversation with the student in front ends when you push past them.
        DialogueSystem dialogue = DialogueSystem.Existing;
        if (dialogue != null && dialogue.IsOpen)
            dialogue.Close();

        if (playerSlot == activeCount - 1)
        {
            if (battleAtFront)
            {
                IsInBattle = true;
                ProfessorBattle.Begin(OnBattleFinished);
            }
            else
            {
                GetCaught(students.GetChild(playerSlot));
            }
            return true;
        }

        // The student in front of the player at spot k+1 is the one who originally stood at spot k+1,
        // i.e. student k (everyone behind the player has moved back by exactly one spot).
        Transform student = students.GetChild(playerSlot);
        Vector3 playerOld = slots[playerSlot];
        Vector3 playerNew = slots[playerSlot + 1];
        playerSlot++;
        RefreshCutInHint();

        if (swapDuration <= 0f)
        {
            student.position = playerOld;
            queuedPlayer.LockAt(playerNew);
            swapping = null;
        }
        else
        {
            swapping = StartCoroutine(Swap(student, playerOld, playerNew));
        }

        return true;
    }

    private void OnBattleFinished(ProfessorBattle.Result result)
    {
        IsInBattle = false;
        if (queuedPlayer == null)
            return;

        switch (result)
        {
            case ProfessorBattle.Result.Won:
                // The first student steps back one spot; the player takes the very front.
                Transform first = students.GetChild(activeCount - 1);
                first.position = slots[activeCount - 1];
                playerSlot = activeCount;
                queuedPlayer.LockAt(slots[activeCount]);
                RefreshCutInHint();
                onReachedFront.Invoke();
                break;

            case ProfessorBattle.Result.Lost:
                GetCaught(students.GetChild(activeCount - 1));
                break;

            default: // ran away: quietly back to the end of the line
                ResetLine();
                queuedPlayer.LockAt(slots[0]);
                RefreshCutInHint();
                break;
        }
    }

    private void GetCaught(Transform frontStudent)
    {
        // Back to the end of the line, everyone back in their own place.
        ResetLine();
        queuedPlayer.LockAt(slots[0]);
        RefreshCutInHint();

        if (caughtLines != null && caughtLines.Length > 0)
        {
            Npc npc = frontStudent.GetComponent<Npc>();
            string speaker = npc != null ? npc.DisplayName : "학생";
            DialogueSystem.Instance.ShowLines(speaker, caughtLines, queuedPlayer.GetComponent<PlayerInteractor>(), npc);
        }
        onCaughtCutting.Invoke();
    }

    private void ResetLine()
    {
        if (swapping != null)
        {
            StopCoroutine(swapping);
            swapping = null;
        }
        for (int i = 0; i < activeCount; i++)
            students.GetChild(i).position = slots[i + 1];
        playerSlot = 0;
    }

    private IEnumerator Swap(Transform student, Vector3 playerOld, Vector3 playerNew)
    {
        for (float t = 0f; t < swapDuration; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / swapDuration);
            // Step a little to the side while passing so they don't walk through each other.
            Vector3 side = transform.forward * (Mathf.Sin(k * Mathf.PI) * spacing * 0.35f);
            if (queuedPlayer != null)
                queuedPlayer.LockAt(Vector3.Lerp(playerOld, playerNew, k) + side);
            student.position = Vector3.Lerp(playerNew, playerOld, k) - side;
            yield return null;
        }

        if (queuedPlayer != null)
            queuedPlayer.LockAt(playerNew);
        student.position = playerOld;
        swapping = null;
    }

    private void OnCutInPressed(InputAction.CallbackContext context)
    {
        if (!ProfessorBattle.IsOpen)
            CutIn();
    }

    private void LeaveQueue(InputAction.CallbackContext context)
    {
        if (!ProfessorBattle.IsOpen)
            ReleasePlayer();
    }

    /// <summary>Same as pressing Q: leave the line, from wherever you are in it.</summary>
    public void Leave()
    {
        ReleasePlayer();
    }

    private void ReleasePlayer()
    {
        leaveQueue.Disable();
        cutIn.Disable();
        if (queuedPlayer == null)
            return;

        if (IsInBattle && ProfessorBattle.Current != null)
            ProfessorBattle.Current.Close();
        IsInBattle = false;

        // Everyone you cut past steps back into their own place.
        ResetLine();

        queuedPlayer.UnlockAt(transform.position - transform.right * spacing);
        queuedPlayer = null;
        thought.SetActive(false);
        RefreshCutInHint();
    }

    private void RefreshCutInHint()
    {
        if (cutInHint != null)
            cutInHint.SetActive(queuedPlayer != null && playerSlot < activeCount);
    }

    private void OnDisable()
    {
        ReleasePlayer();
    }

    private void OnDestroy()
    {
        leaveQueue.performed -= LeaveQueue;
        leaveQueue.Dispose();
        cutIn.performed -= OnCutInPressed;
        cutIn.Dispose();
    }
}
