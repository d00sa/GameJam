using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class WindowEscape : MonoBehaviour
{
    [SerializeField] private ProfessorChase chase;
    [SerializeField] private Rigidbody player;
    [SerializeField] private Transform playerVisual;
    [SerializeField] private InputActionReference interact;
    [SerializeField] private BoxCollider[] doors;
    [SerializeField] private GameObject toast;
    [SerializeField, Min(0)] private float reach = 1.1f;
    [SerializeField] private BoxCollider window;
    [SerializeField] private GameObject intact;
    [SerializeField] private GameObject broken;
    [SerializeField] private Transform outside;
    [SerializeField] private AudioSource glass;
    [SerializeField] private ParticleSystem shards;
    [SerializeField] private Transform roomCamera;

    private bool ownsAction;
    private bool ready;
    private int enteredFrame;
    private float hideToastAt;

    private void OnEnable()
    {
        enteredFrame = Time.frameCount;
        ready = false;
        ownsAction = !interact.action.enabled;
        interact.action.Enable();
    }

    private void OnDisable()
    {
        if (ownsAction)
            interact.action.Disable();
        if (toast != null)
            toast.SetActive(false);
    }

    private bool InReach(BoxCollider target)
    {
        return (target.ClosestPoint(player.position) - player.position).sqrMagnitude <= reach * reach;
    }

    private void Update()
    {
        if (chase.State != Stage03State.Chase || GameSession.GameplayBlocked)
        {
            ready = false;
            if (toast.activeSelf)
                toast.SetActive(false);
            return;
        }

        if (toast.activeSelf && Time.time >= hideToastAt)
            toast.SetActive(false);

        // Require release of the press that closed the consultation.
        if (!ready)
        {
            ready = Time.frameCount > enteredFrame && !interact.action.IsPressed();
            return;
        }
        if (!interact.action.WasPressedThisFrame())
            return;

        if (InReach(window))
        {
            if (chase.BeginEscape())
                StartCoroutine(BreakOut());
            return;
        }

        foreach (var door in doors)
        {
            if (!InReach(door))
                continue;
            toast.SetActive(true);
            hideToastAt = Time.time + 1.3f;
            return;
        }
    }

    private IEnumerator BreakOut()
    {
        toast.SetActive(false);
        Vector3 start = player.position;
        Vector3 impact = window.ClosestPoint(start);
        Vector3 direction = (impact - start).normalized;
        Vector3 size = playerVisual.localScale;
        for (float t = 0; t < 1; t += Time.deltaTime / 0.24f)
        {
            float windup = Mathf.Sin(Mathf.PI * t);
            playerVisual.localScale = Vector3.Scale(size, new Vector3(1 + 0.15f * windup, 1 - 0.25f * windup, 1));
            player.position = Vector3.Lerp(start, impact, t * t) - direction * (0.32f * windup);
            yield return null;
        }

        player.position = impact;
        window.enabled = false;
        intact.SetActive(false);
        broken.SetActive(true);
        glass.Play();
        shards.transform.position = impact;
        shards.Play();

        Vector3 origin = roomCamera.position;
        Vector3 end = outside.position;
        for (float t = 0; t < 1; t += Time.deltaTime / 0.48f)
        {
            float shake = Mathf.Max(0, 1 - t * 2.5f) * 0.16f;
            roomCamera.position = origin + new Vector3(Mathf.Sin(t * 94), 0, Mathf.Cos(t * 68)) * shake;
            float jump = Mathf.Sin(Mathf.PI * t);
            playerVisual.localScale = size * (1 + 0.28f * jump);
            player.position = Vector3.Lerp(impact, end, t) + Vector3.forward * (0.65f * jump);
            yield return null;
        }

        roomCamera.position = origin;
        playerVisual.localScale = size;
        player.position = end;
        enabled = false;
        chase.FinishEscape();
    }
}
