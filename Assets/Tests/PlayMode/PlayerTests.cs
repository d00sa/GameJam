using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PlayerTests
{
    private const float MoveDuration = 0.5f;

    private GameObject ground;

    [SetUp]
    public void SetUp()
    {
        ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.transform.localScale = new Vector3(5f, 1f, 5f);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            Object.Destroy(go);
        }
    }

    [UnityTest]
    public IEnumerator PlayerMovesInInputDirection()
    {
        PlayerMovement movement = CreateMovingPlayer(Vector3.up);

        movement.SetMoveInput(Vector2.up);
        yield return new WaitForSeconds(MoveDuration);

        Vector3 position = movement.transform.position;
        Assert.Greater(position.z, 1f, "W (up) should move the player toward +Z.");
        Assert.AreEqual(0f, position.x, 0.05f);
    }

    [UnityTest]
    public IEnumerator PlayerFacesMoveDirection()
    {
        PlayerMovement movement = CreateMovingPlayer(Vector3.up);

        movement.SetMoveInput(Vector2.right);
        yield return new WaitForSeconds(MoveDuration);

        Assert.Greater(Vector3.Dot(movement.transform.forward, Vector3.right), 0.95f);
    }

    [UnityTest]
    public IEnumerator PlayerStopsWhenInputReleased()
    {
        PlayerMovement movement = CreateMovingPlayer(Vector3.up);

        movement.SetMoveInput(Vector2.up);
        yield return new WaitForSeconds(MoveDuration);
        movement.SetMoveInput(Vector2.zero);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        Vector3 before = movement.transform.position;
        yield return new WaitForSeconds(0.2f);

        Assert.AreEqual(before.z, movement.transform.position.z, 0.01f);
    }

    [UnityTest]
    public IEnumerator InteractUsesClosestInteractableInRange()
    {
        var interactor = new GameObject("Interactor").AddComponent<PlayerInteractor>();
        TestInteractable near = CreateInteractable(new Vector3(0.8f, 0f, 0f));
        TestInteractable far = CreateInteractable(new Vector3(0f, 0f, 1.6f));
        yield return new WaitForFixedUpdate();

        Assert.IsTrue(interactor.TryInteract());
        Assert.AreEqual(1, near.Count);
        Assert.AreEqual(0, far.Count);
    }

    [UnityTest]
    public IEnumerator InteractReturnsFalseWhenNothingInRange()
    {
        var interactor = new GameObject("Interactor").AddComponent<PlayerInteractor>();
        TestInteractable outside = CreateInteractable(new Vector3(interactor.InteractRadius + 3f, 0f, 0f));
        yield return new WaitForFixedUpdate();

        Assert.IsFalse(interactor.TryInteract());
        Assert.AreEqual(0, outside.Count);
    }

    [UnityTest]
    public IEnumerator EachStageHasControllablePlayer([Values("Stage01", "Stage02", "Stage03")] string stage)
    {
        yield return SceneManager.LoadSceneAsync(stage);

        var players = Object.FindObjectsByType<PlayerInputHandler>(FindObjectsSortMode.None);
        Assert.AreEqual(1, players.Length, $"{stage} should contain exactly one player.");
        Assert.IsNotNull(players[0].GetComponent<PlayerMovement>());
        Assert.IsNotNull(players[0].GetComponent<PlayerInteractor>());
    }

    [Test]
    public void InteractIsBoundToFKey()
    {
        InputAction interact = InputSystem.actions.FindAction("Player/Interact", true);

        Assert.IsTrue(interact.bindings.Any(b => b.path == "<Keyboard>/f"), "Interact should be bound to F.");
        Assert.IsFalse(interact.bindings.Any(b => b.path == "<Keyboard>/e"), "Interact should no longer use E.");
    }

    private static PlayerMovement CreateMovingPlayer(Vector3 position)
    {
        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.transform.position = position;
        player.AddComponent<Rigidbody>();
        return player.AddComponent<PlayerMovement>();
    }

    private static TestInteractable CreateInteractable(Vector3 position)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.transform.position = position;
        cube.transform.localScale = Vector3.one * 0.2f;
        return cube.AddComponent<TestInteractable>();
    }

    private class TestInteractable : MonoBehaviour, IInteractable
    {
        public int Count { get; private set; }

        public void Interact(PlayerInteractor interactor) => Count++;
    }
}
