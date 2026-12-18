using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(FirstPersonView))]
public sealed class CafeView : MonoBehaviour
{
    [SerializeField] private FirstPersonRoom room;
    [SerializeField] private Button mapButton;
    [SerializeField] private FirstPersonRoom mapRoom;
    [SerializeField] private Text exitLabel;
    [SerializeField] private string exitScene = "Stage01";

    private FirstPersonView view;
    private string exitText;
    private bool readingMap;

    private void Awake()
    {
        exitText = exitLabel.text;
    }

    private void OnEnable()
    {
        view = GetComponent<FirstPersonView>();
        view.Closed += GoBack;
        mapButton.onClick.AddListener(OpenMap);
    }

    private void Start()
    {
        view.Open(room, startScreen: 1);
    }

    private void OnDisable()
    {
        view.Closed -= GoBack;
        mapButton.onClick.RemoveListener(OpenMap);
    }

    private void OpenMap()
    {
        readingMap = true;
        exitLabel.text = "뒤로  [Esc]";
        view.Open(mapRoom);
    }

    private void GoBack()
    {
        if (readingMap)
        {
            readingMap = false;
            exitLabel.text = exitText;
            view.Open(room, startScreen: 2);
            return;
        }

        SceneManager.LoadSceneAsync(exitScene);
    }
}
