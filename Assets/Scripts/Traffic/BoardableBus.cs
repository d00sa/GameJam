using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Put on the player's bus. While the bus waits at its stop, pressing F next to it
/// gets the player on board: the bus interior scene is loaded.
/// </summary>
[RequireComponent(typeof(StoppingBus))]
public sealed class BoardableBus : MonoBehaviour, IInteractable
{
    [Tooltip("Scene loaded when the player gets on (must be in the build settings).")]
    [SerializeField] private string interiorScenePath = "Assets/Scenes/Stages/Stage01_1_Bus.unity";

    private StoppingBus bus;
    private bool boarding;

    /// <summary>Raised just before the interior scene starts loading.</summary>
    public event Action Boarded;

    /// <summary>The doors are open: the bus is pulled into the bay at its stop.</summary>
    public bool CanBoard => !boarding && bus != null && (bus.IsStopped || bus.IsPulledOver);
    public string InteriorScenePath => interiorScenePath;

    private void Awake()
    {
        bus = GetComponent<StoppingBus>();
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (!CanBoard)
            return;

        int index = SceneUtility.GetBuildIndexByScenePath(interiorScenePath);
        if (index < 0)
        {
            Debug.LogError($"BoardableBus: '{interiorScenePath}' is not in the build settings.", this);
            return;
        }

        boarding = true;
        Boarded?.Invoke();
        SceneManager.LoadSceneAsync(index, LoadSceneMode.Single);
    }
}
