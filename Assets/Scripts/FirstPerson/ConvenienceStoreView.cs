using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(FirstPersonView))]
public sealed class ConvenienceStoreView : MonoBehaviour
{
    [SerializeField] private FirstPersonRoom room;
    [SerializeField] private FirstPersonRoom shelf;
    [SerializeField] private Button leftShelf;
    [SerializeField] private Button rightShelf;
    [SerializeField] private Text exitLabel;
    [SerializeField] private string exitScene = "Stage01";

    private FirstPersonView view;
    private string exitText;
    private bool inspectingShelf;

    private void Awake()
    {
        view = GetComponent<FirstPersonView>();
        exitText = exitLabel.text;
    }

    private void OnEnable()
    {
        view.Closed += GoBack;
        leftShelf.onClick.AddListener(InspectShelf);
        rightShelf.onClick.AddListener(InspectShelf);
    }

    private void Start()
    {
        view.Open(room, startScreen: 1);
    }

    private void OnDisable()
    {
        view.Closed -= GoBack;
        leftShelf.onClick.RemoveListener(InspectShelf);
        rightShelf.onClick.RemoveListener(InspectShelf);
    }

    private void InspectShelf()
    {
        inspectingShelf = true;
        exitLabel.text = "뒤로  [Esc]";
        view.Open(shelf);
    }

    private void GoBack()
    {
        if (inspectingShelf)
        {
            inspectingShelf = false;
            exitLabel.text = exitText;
            view.Open(room, startScreen: 1);
            return;
        }

        SceneManager.LoadSceneAsync(exitScene);
    }
}
