using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class FoodFanfareTests
{
    [UnityTearDown]
    public IEnumerator CleanUp()
    {
        ItemGetFanfare.Instant = false;
        if (ItemGetFanfare.Current != null)
            Object.Destroy(ItemGetFanfare.Current.gameObject);
        Inventory.Instance.Clear();
        Scene active = SceneManager.GetActiveScene();
        Scene empty = SceneManager.CreateScene("AfterFood" + Time.frameCount);
        SceneManager.SetActiveScene(empty);
        if (active.IsValid() && active.isLoaded)
            yield return SceneManager.UnloadSceneAsync(active);
    }

    [Test]
    public void ParticleFitsTheWord()
    {
        Assert.AreEqual("을", ItemGetFanfare.Object("파인애플볶음밥"));
        Assert.AreEqual("를", ItemGetFanfare.Object("커피"));
        Assert.AreEqual("을", ItemGetFanfare.Object("하차벨"));
    }

    [UnityTest]
    public IEnumerator BeatingTheProfessorLeadsToTheSecondQueue()
    {
        yield return SceneManager.LoadSceneAsync("Stage02_Hallway");
        Assert.AreEqual("Stage02_SecondQueue", Object.FindAnyObjectByType<LunchQueue>().SceneAfterWin);
        Assert.IsTrue(Application.CanStreamedLevelBeLoaded("Stage02_SecondQueue"), "In the build list.");
    }

    [UnityTest]
    public IEnumerator ClearingTheFirstPersonQueueOpensTheCafeteria()
    {
        yield return SceneManager.LoadSceneAsync("Stage02_1_LunchQueue");
        yield return null;
        var player = Object.FindAnyObjectByType<LunchCombatPlayer>();
        var encounter = Object.FindAnyObjectByType<LunchCombatEncounter>();
        var enemies = Object.FindObjectsByType<LunchCombatEnemy>();
        Assert.IsNotEmpty(enemies);
        foreach (var enemy in enemies)
            enemy.TakeHit(int.MaxValue, Vector3.forward);

        var controller = player.GetComponent<CharacterController>();
        var exit = encounter.GetComponent<BoxCollider>();
        player.transform.position = exit.bounds.center - controller.center;
        Physics.SyncTransforms();

        float deadline = Time.realtimeSinceStartup + 5f;
        while (SceneManager.GetActiveScene().name != "Stage02_Cafeteria" && Time.realtimeSinceStartup < deadline)
            yield return null;

        Assert.AreEqual("Stage02_Cafeteria", SceneManager.GetActiveScene().name);
        Assert.IsNotNull(Object.FindAnyObjectByType<FoodReward>());
    }

    [UnityTest]
    public IEnumerator FriedRiceFloatsAndTakingItPlaysTheFanfare()
    {
        Inventory.Instance.Clear();
        yield return SceneManager.LoadSceneAsync("Stage02_Cafeteria");
        var food = Object.FindAnyObjectByType<FoodReward>();
        Assert.IsNotNull(food, "The lunch is in the cafeteria.");
        Assert.AreEqual("파인애플볶음밥", food.FoodName);
        var dish = food.transform.Find("Visual/Dish").GetComponent<SpriteRenderer>();
        Assert.AreEqual("PineappleFriedRice", dish.sprite.name);
        Assert.AreEqual(FilterMode.Point, dish.sprite.texture.filterMode);

        float y0 = dish.transform.localPosition.y;
        yield return new WaitForSeconds(0.4f);
        Assert.AreNotEqual(y0, dish.transform.localPosition.y, "It bobs up and down.");

        var player = Object.FindAnyObjectByType<PlayerInteractor>();
        player.GetComponent<PlayerInputHandler>().enabled = false;
        player.GetComponent<Rigidbody>().position = food.transform.position + new Vector3(-1.2f, 1f, 0f);
        yield return new WaitForFixedUpdate();
        yield return null;
        Assert.AreSame(food, player.FindClosestInteractable() as FoodReward, "F picks the food up.");

        Assert.IsTrue(player.TryInteract());
        Assert.IsTrue(ItemGetFanfare.IsOpen, "Ta-da!");
        Assert.IsTrue(food.IsTaken);
        Assert.AreEqual("파인애플볶음밥을 얻었다!", ItemGetFanfare.Current.Title);
        Assert.IsFalse(food.transform.Find("Visual").gameObject.activeSelf, "It's lifted off the table.");

        float end = Time.realtimeSinceStartup + 5f;
        while (!ItemGetFanfare.Current.IsReady && Time.realtimeSinceStartup < end)
            yield return null;
        Assert.IsTrue(ItemGetFanfare.Current.IsReady);
        var body = player.GetComponentInChildren<SpriteRenderer>();
        Assert.IsTrue(ItemGetFanfare.Current.IsPosing, "Arms up!");
        Assert.AreEqual("ArmsUp", body.sprite.name);
        Assert.IsFalse(player.GetComponentInChildren<Animator>().enabled, "Walk animation paused.");
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.IsFalse(Inventory.Instance.Contains(food.Item), "In the bag once the box is closed.");

        int taken = 0;
        food.OnTaken.AddListener(() => taken++);
        ItemGetFanfare.Current.Confirm();
        end = Time.realtimeSinceStartup + 5f;
        while (ItemGetFanfare.IsOpen && Time.realtimeSinceStartup < end)
            yield return null;
        Assert.IsFalse(ItemGetFanfare.IsOpen);
        Assert.IsTrue(Inventory.Instance.Contains(food.Item), "Lunch is in the bag.");
        Assert.AreEqual(1, taken);
        Assert.IsFalse(player.GetComponent<PlayerInputHandler>().IsMovementLocked, "Can move again.");
        Assert.AreNotEqual("ArmsUp", body.sprite.name, "Back to the normal look.");
        Assert.IsTrue(player.GetComponentInChildren<Animator>().enabled);

        food.Interact(player);
        Assert.IsFalse(ItemGetFanfare.IsOpen, "Only once.");
    }
}
