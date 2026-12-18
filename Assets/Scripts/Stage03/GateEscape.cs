using System.Collections;
using UnityEngine;

/// <summary>
/// Last leg of Stage 3: out of the window and across campus with the professor behind you.
/// Reach the main gate and run through it to clear the stage.
/// </summary>
public sealed class GateEscape : MonoBehaviour
{
    [SerializeField] private ProfessorChase chase;
    [SerializeField] private Rigidbody player;
    [SerializeField] private Transform playerVisual;
    [Tooltip("Stepping into this box (seen from above) means you made it to the gate.")]
    [SerializeField] private BoxCollider gate;
    [Tooltip("Where you run to after passing the gate.")]
    [SerializeField] private Transform outside;
    [SerializeField, Min(0.05f)] private float runOutSeconds = 0.7f;

    public bool Escaped { get; private set; }

    private bool InGate()
    {
        Vector3 p = gate.transform.InverseTransformPoint(player.position);
        Vector3 half = gate.size * 0.5f;
        p -= gate.center;
        return Mathf.Abs(p.x) <= half.x && Mathf.Abs(p.z) <= half.z;
    }

    private void Update()
    {
        if (Escaped || chase.State != Stage03State.Chase || GameSession.GameplayBlocked)
            return;
        if (InGate() && chase.BeginEscape())
            StartCoroutine(RunOut());
    }

    private IEnumerator RunOut()
    {
        Escaped = true;
        GameAudio.Play("Escape");
        Vector3 start = player.position;
        Vector3 end = outside.position;
        end.y = start.y;
        Vector3 size = playerVisual != null ? playerVisual.localScale : Vector3.one;
        for (float t = 0f; t < 1f; t += Time.deltaTime / runOutSeconds)
        {
            player.position = Vector3.Lerp(start, end, t);
            if (playerVisual != null)
                playerVisual.localScale = size * (1f + 0.08f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 6f)));
            yield return null;
        }
        player.position = end;
        if (playerVisual != null)
            playerVisual.localScale = size;
        chase.FinishEscape();
    }
}
