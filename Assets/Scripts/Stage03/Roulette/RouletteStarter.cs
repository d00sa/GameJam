using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// Starts the roulette. Edit names, lines, numbers and items in <see cref="settings"/> in the Inspector.
/// Ways to start it: tick <see cref="startOnLoad"/>, put this on an object with a collider and press F next to it,
/// or call <see cref="Begin"/> from any event.
/// </summary>
public sealed class RouletteStarter : MonoBehaviour, IInteractable
{
    [SerializeField] private RouletteSettings settings = new RouletteSettings();
    [SerializeField] private bool startOnLoad;
    [Tooltip("Losing starts a new game right away.")]
    [SerializeField] private bool retryOnLose = true;
    [Tooltip("Scene to load after winning (leave empty to stay).")]
    [SerializeField] private string sceneAfterWin = "";
    [SerializeField] private UnityEvent onWon = new UnityEvent();
    [SerializeField] private UnityEvent onLost = new UnityEvent();

    public RouletteSettings Settings => settings;
    public bool StartOnLoad { get => startOnLoad; set => startOnLoad = value; }
    public bool RetryOnLose { get => retryOnLose; set => retryOnLose = value; }
    public string SceneAfterWin { get => sceneAfterWin; set => sceneAfterWin = value; }
    public UnityEvent OnWon => onWon;
    public UnityEvent OnLost => onLost;

    private void Start()
    {
        if (startOnLoad)
            Begin();
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (!RouletteScreen.IsOpen)
            Begin();
    }

    public RouletteScreen Begin()
    {
        return RouletteScreen.Open(settings, Finished);
    }

    private void Finished(RouletteScreen.Result result)
    {
        if (result == RouletteScreen.Result.Won)
        {
            onWon.Invoke();
            if (!string.IsNullOrEmpty(sceneAfterWin) && Application.CanStreamedLevelBeLoaded(sceneAfterWin))
                SceneManager.LoadScene(sceneAfterWin);
            return;
        }
        onLost.Invoke();
        if (retryOnLose && this != null && isActiveAndEnabled)
            Begin();
    }
}
