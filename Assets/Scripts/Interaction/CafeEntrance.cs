using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider))]
public sealed class CafeEntrance : MonoBehaviour, IInteractable
{
    [SerializeField] private string cafeScene = "Stage01_3_Cafe";
    private bool loading;

    public void Interact(PlayerInteractor interactor)
    {
        if (loading)
            return;

        loading = true;
        SceneManager.LoadSceneAsync(cafeScene);
    }
}
