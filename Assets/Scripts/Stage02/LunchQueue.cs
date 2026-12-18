using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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
    [SerializeField] private string firstPersonScene;
    [Tooltip("Trying to cut past the first student starts a battle with the professor.")]
    [SerializeField] private bool battleAtFront = true;
    [Tooltip("Called when the player beats the professor and stands at the very front.")]
    [SerializeField] private UnityEvent onReachedFront = new UnityEvent();
    [Header("After beating the professor")]
    [Tooltip("Scene to go to after winning: a scene name (e.g. Stage03) or path, and it must be in the Build Settings. " +
             "Leave empty while the next scene doesn't exist: the player just stays at the front of the line.")]
    [SerializeField] private string sceneAfterWin = "";
    [Tooltip("Seconds at the front of the line before the next scene starts.")]
    [SerializeField, Min(0f)] private float sceneLoadDelay = 1f;
    [Tooltip("What the front student says when you lose (or, without the battle, get caught). You are then sent to the back.")]
    [TextArea(1, 2)]
    [SerializeField] private string[] caughtLines = { "새치기 하지 마세요!" };
    [Header("Walking past the line")]
    [Tooltip("What a student says when you talk to them (or try to walk past the line) without queuing.")]
    [SerializeField] private string confrontLine = "줄을 서!";
    [Tooltip("Options after that line, in order: cut in here, go to the back, end the talk.")]
    [SerializeField] private string[] confrontOptions = { "새치기", "줄 서기", "대화 끝내기" };
    [Tooltip("An invisible wall just past the front of the line, so nobody walks round the queue. " +
             "Opens once you have beaten the professor.")]
    [SerializeField] private bool blockPastTheFront = true;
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
    private BoxCollider gate;
    private bool loadingFirstPerson;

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
    public string FirstPersonScene { get => firstPersonScene; set => firstPersonScene = value; }
    public string SceneAfterWin { get => sceneAfterWin; set => sceneAfterWin = value; }
    public float SceneLoadDelay { get => sceneLoadDelay; set => sceneLoadDelay = Mathf.Max(0f, value); }

    /// <summary>The next scene has started loading after a win.</summary>
    public bool IsLoadingNextScene { get; private set; }

    /// <summary>The wall past the front of the line (null if turned off).</summary>
    public Collider Gate => gate;
    public string ConfrontLine => confrontLine;
    public System.Collections.Generic.IReadOnlyList<string> ConfrontOptions => confrontOptions;

    /// <summary>Student <paramref name="index"/> (0 = the one at the back, last = the first in line).</summary>
    public Transform GetStudent(int index) => students.GetChild(index);
    public int StudentCount => activeCount;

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
        {
            Transform student = students.GetChild(i);
            slots[i + 1] = student.position;
            if (student.GetComponent<Npc>() != null && student.GetComponent<QueueStudent>() == null)
                student.gameObject.AddComponent<QueueStudent>().Queue = this;
        }
        if (blockPastTheFront)
            BuildGate();
        RefreshCutInHint();
    }

    public bool TryEnterFirstPerson(PlayerInteractor interactor)
    {
        if (!isActiveAndEnabled || interactor == null || IsLoadingNextScene || IsInBattle ||
            string.IsNullOrEmpty(firstPersonScene))
            return false;
        if (loadingFirstPerson)
            return true;

        int sceneIndex = SceneUtility.GetBuildIndexByScenePath(firstPersonScene);
        if (sceneIndex < 0)
        {
            Debug.LogError($"Lunch queue scene '{firstPersonScene}' is missing from the build list.", this);
            return false;
        }

        loadingFirstPerson = true;
        leaveQueue.Disable();
        cutIn.Disable();
        SceneManager.LoadSceneAsync(sceneIndex);
        return true;
    }

    // A tall invisible wall across the hallway a little past the first student.
    private void BuildGate()
    {
        Vector3 along = (slots[activeCount] - slots[0]).normalized;
        if (along == Vector3.zero)
            along = transform.right;
        var go = new GameObject("Queue Gate");
        // Not under the queue itself: its own trigger must not pick up this wall.
        go.transform.SetParent(transform.parent, true);
        go.transform.position = slots[activeCount] + along * (spacing * 0.75f) + Vector3.up;
        go.transform.rotation = Quaternion.LookRotation(along, Vector3.up);
        gate = go.AddComponent<BoxCollider>();
        gate.size = new Vector3(40f, 4f, 0.4f);
        go.AddComponent<QueueGate>().Queue = this;
    }

    /// <summary>
    /// A student (or the gate) stops the player: "줄을 서!" with 새치기 / 줄 서기 / 대화 끝내기.
    /// <paramref name="studentIndex"/> is who says it (and who you'd cut in front of).
    /// </summary>
    public bool Confront(int studentIndex, PlayerInteractor player)
    {
        if (player == null || queuedPlayer != null || IsInBattle || studentIndex < 0 || studentIndex >= activeCount)
            return false;
        DialogueSystem dialogue = DialogueSystem.Instance;
        if (dialogue.IsOpen)
            return false;

        Npc npc = students.GetChild(studentIndex).GetComponent<Npc>();
        string speaker = npc != null ? npc.DisplayName : "학생";
        dialogue.ShowChoices(speaker, confrontLine, confrontOptions, choice =>
        {
            var movement = player.GetComponent<PlayerMovement>();
            if (movement == null)
                return;
            if (choice == 0)
                CutInFrontOf(studentIndex, movement);
            else if (choice == 1)
                JoinAt(movement, 0);
        }, player, npc);
        return true;
    }

    /// <summary>Squeeze into the line right in front of student <paramref name="studentIndex"/>.
    /// In front of the very first student, the professor steps in.</summary>
    public void CutInFrontOf(int studentIndex, PlayerMovement player)
    {
        if (queuedPlayer != null || studentIndex < 0 || studentIndex >= activeCount)
            return;

        int slot = Mathf.Min(studentIndex + 1, activeCount - 1);
        JoinAt(player, slot);
        if (studentIndex == activeCount - 1)
            CutIn(); // the professor battle
    }

    // Put the player in the line at spot <slot>: everyone they're now ahead of moves back one spot.
    private void JoinAt(PlayerMovement player, int slot)
    {
        if (queuedPlayer != null)
            return;
        ResetLine();
        for (int i = 0; i < slot; i++)
            students.GetChild(i).position = slots[i];
        queuedPlayer = player;
        playerSlot = slot;
        player.LockAt(slots[slot]);
        thought.SetActive(true);
        RefreshCutInHint();
        leaveQueue.Enable();
        cutIn.Enable();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!isActiveAndEnabled || queuedPlayer != null ||
            !other.TryGetComponent<PlayerMovement>(out var player) || player.IsMovementLocked)
            return;

        JoinAt(player, 0);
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
                if (gate != null)
                    gate.enabled = false; // the way to the cafeteria is open now
                onReachedFront.Invoke();
                if (!string.IsNullOrWhiteSpace(sceneAfterWin))
                    StartCoroutine(GoToNextScene(sceneAfterWin.Trim()));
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

    private IEnumerator GoToNextScene(string scene)
    {
        bool isPath = scene.EndsWith(".unity");
        bool known = isPath ? SceneUtility.GetBuildIndexByScenePath(scene) >= 0 : Application.CanStreamedLevelBeLoaded(scene);
        if (!known)
        {
            Debug.LogWarning($"LunchQueue: next scene '{scene}' is not in the Build Settings yet; staying here.", this);
            yield break;
        }

        IsLoadingNextScene = true;
        leaveQueue.Disable();
        cutIn.Disable();
        yield return new WaitForSeconds(sceneLoadDelay);

        // Fade to black so the hallway doesn't pop away.
        var cover = new GameObject("NextSceneFade", typeof(Canvas), typeof(Image));
        var canvas = cover.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var image = cover.GetComponent<Image>();
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.one;
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            image.color = new Color(0f, 0f, 0f, t / 0.4f);
            yield return null;
        }
        image.color = Color.black;

        if (isPath)
            SceneManager.LoadSceneAsync(SceneUtility.GetBuildIndexByScenePath(scene));
        else
            SceneManager.LoadSceneAsync(scene);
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
