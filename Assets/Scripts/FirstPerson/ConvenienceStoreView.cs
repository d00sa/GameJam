using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class ConvenienceStoreView : MonoBehaviour, IInteractable
{
    [SerializeField] private FirstPersonRoom room;
    [SerializeField] private FirstPersonRoom shelf;
    [SerializeField] private Button leftShelf;
    [SerializeField] private Button rightShelf;
    [SerializeField] private Text exitLabel;
    [SerializeField] private string exitScene = "Stage01";
    [SerializeField] private bool openOnStart = true;

    private FirstPersonView view;
    private PlayerInteractor player;
    private Button activeLeftShelf;
    private Button activeRightShelf;
    private Text activeExitLabel;
    private string exitText;
    private bool inspectingShelf;

    private void Start()
    {
        if (openOnStart)
            Interact(null);
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (room == null || shelf == null || FirstPersonView.IsAnyOpen)
            return;

        view = FirstPersonView.GetOrCreate();
        if (view == null)
            return;

        player = interactor;
        view.Open(room, player, startScreen: 1);
        var front = view.CurrentRoom.GetScreen(1);
        activeLeftShelf = leftShelf != null ? leftShelf : front?.Find("ShelfTargets/LeftShelf")?.GetComponent<Button>();
        activeRightShelf = rightShelf != null ? rightShelf : front?.Find("ShelfTargets/RightShelf")?.GetComponent<Button>();
        activeExitLabel = exitLabel != null ? exitLabel : view.ExitLabel;
        exitText = activeExitLabel != null ? activeExitLabel.text : string.Empty;
        if (activeLeftShelf != null)
            activeLeftShelf.onClick.AddListener(InspectShelf);
        if (activeRightShelf != null)
            activeRightShelf.onClick.AddListener(InspectShelf);
        view.Closed += GoBack;
    }

    private void OnDisable() => Unbind();

    private void Unbind()
    {
        if (view != null)
            view.Closed -= GoBack;
        if (activeLeftShelf != null)
            activeLeftShelf.onClick.RemoveListener(InspectShelf);
        if (activeRightShelf != null)
            activeRightShelf.onClick.RemoveListener(InspectShelf);
        if (activeExitLabel != null)
            activeExitLabel.text = exitText;
        inspectingShelf = false;
    }

    private void InspectShelf()
    {
        inspectingShelf = true;
        if (activeExitLabel != null)
            activeExitLabel.text = "뒤로  [Esc]";
        view.Open(shelf, player);
    }

    private void GoBack()
    {
        if (inspectingShelf)
        {
            inspectingShelf = false;
            if (activeExitLabel != null)
                activeExitLabel.text = exitText;
            view.Open(room, player, startScreen: 1);
            return;
        }

        Unbind();
        if (!string.IsNullOrEmpty(exitScene))
            SceneManager.LoadSceneAsync(exitScene);
    }
}
