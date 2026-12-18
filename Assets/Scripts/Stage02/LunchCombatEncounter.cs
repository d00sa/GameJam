using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider))]
public sealed class LunchCombatEncounter : MonoBehaviour
{
    [SerializeField] private Transform students;
    [SerializeField] private LunchCombatPlayer player;
    [SerializeField] private Sprite attackPose;
    [SerializeField] private Sprite finisherPose;
    [SerializeField] private Sprite fallenPose;
    [SerializeField] private Sprite projectile;
    [SerializeField] private Material outlineMaterial;
    [SerializeField] private string nextScene = "Stage02_Cafeteria";

    private int remaining;
    private bool loading;

    private void Start()
    {
        foreach (Transform student in students)
        {
            var enemy = student.gameObject.AddComponent<LunchCombatEnemy>();
            enemy.Configure(player, attackPose, finisherPose, fallenPose, projectile, outlineMaterial, remaining, OnDefeated);
            remaining++;
        }
        player.SetRemaining(remaining);
    }

    private void OnDefeated()
    {
        remaining--;
        player.SetRemaining(remaining);
    }

    private void OnTriggerEnter(Collider other)
    {
        TryExit(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryExit(other);
    }

    private void TryExit(Collider other)
    {
        if (loading || remaining != 0 || !player.IsAlive || GameSession.GameplayBlocked ||
            !other.TryGetComponent(out LunchCombatPlayer entering) || entering != player)
            return;

        if (!Application.CanStreamedLevelBeLoaded(nextScene))
        {
            Debug.LogError($"Lunch combat exit scene is missing from Build Settings: {nextScene}.", this);
            return;
        }

        loading = true;
        SceneManager.LoadSceneAsync(nextScene);
    }
}
