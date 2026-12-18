using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

[RequireComponent(typeof(BoxCollider))]
public sealed class ClassroomExit : MonoBehaviour
{
    [FormerlySerializedAs("hallwayScene")]
    [SerializeField] private string destinationScene = "Stage02_Hallway";
    private bool loading;

    private void OnTriggerEnter(Collider other)
    {
        if (loading || !other.TryGetComponent<PlayerMovement>(out _))
            return;

        loading = true;
        SceneManager.LoadSceneAsync(destinationScene);
    }
}
