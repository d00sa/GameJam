using System.Collections;
using System;
using UnityEngine;

public sealed class LunchCombatEnemy : MonoBehaviour
{
    private const int StartingHealth = 20;
    private const float MovementRange = 16f;
    private const float FireDelay = 0.28f;
    private const float BlockedShotRetry = .2f;
    private const float FallenDuration = 1f;
    private const float HitDuration = .22f;

    private enum MovementStyle { Approach, Strafe, KeepDistance }

    private LunchCombatPlayer player;
    private SpriteRenderer body;
    private SpriteRenderer outline;
    private Sprite idle;
    private Sprite attack;
    private Sprite finishedFace;
    private Sprite fallen;
    private Sprite projectile;
    private CharacterController controller;
    private Action defeated;
    private int health = StartingHealth;
    private Vector3 idleScale;
    private Color baseColor;
    private MovementStyle movementStyle;
    private float motionPhase;
    private float nextDirectionChange;
    private int strafeDirection;
    private float hitEnd;
    private Vector3 hitDirection;
    private float nextShot;
    private float windupEnd;
    private bool windingUp;
    private bool defeatedState;

    public bool CanFinish => !defeatedState && health > 0 && health <= 5;

    public void Configure(LunchCombatPlayer target, Sprite attackPose, Sprite finishPose, Sprite fallenPose,
        Sprite projectileArt, Material outlineMaterial, int queueIndex, Action onDefeated)
    {
        player = target;
        var original = GetComponent<SpriteRenderer>();
        idle = original.sprite;
        idleScale = transform.localScale;
        baseColor = original.color;
        attack = attackPose;
        finishedFace = finishPose;
        fallen = fallenPose;
        projectile = projectileArt;
        defeated = onDefeated;

        var floor = transform.localPosition;
        floor.y += idle.bounds.min.y * idleScale.y;
        transform.localPosition = floor;
        transform.localScale = Vector3.one;
        body = new GameObject("Student Sprite", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        body.transform.SetParent(transform, false);
        body.sprite = idle;
        body.color = baseColor;
        body.sharedMaterial = original.sharedMaterial;
        body.sortingLayerID = original.sortingLayerID;
        body.sortingOrder = original.sortingOrder;
        original.enabled = false;

        controller = gameObject.AddComponent<CharacterController>();
        controller.center = Vector3.up * .85f;
        controller.height = 1.66f;
        controller.radius = .32f;
        controller.stepOffset = 0;
        controller.skinWidth = .026f;
        controller.minMoveDistance = 0;

        outline = new GameObject("Finisher Outline", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
        outline.transform.SetParent(body.transform, false);
        outline.transform.localPosition = Vector3.forward * .012f;
        outline.transform.localScale = Vector3.one * 1.11f;
        outline.sprite = idle;
        outline.sharedMaterial = outlineMaterial;
        outline.sortingLayerID = body.sortingLayerID;
        outline.sortingOrder = body.sortingOrder - 1;
        outline.enabled = false;
        SetPose(idle, 1f);
        movementStyle = (MovementStyle)(queueIndex % 3);
        motionPhase = queueIndex * 1.73f;
        strafeDirection = queueIndex % 2 == 0 ? 1 : -1;
        nextDirectionChange = Time.time + UnityEngine.Random.Range(.55f, 1.7f);
        nextShot = Time.time + UnityEngine.Random.Range(1.5f, 3.5f);
    }

    private void Update()
    {
        if (defeatedState || player == null || !player.IsAlive)
            return;

        if (CanFinish)
            outline.enabled = Mathf.Repeat(Time.time, .58f) < .42f;

        if (Time.time < hitEnd)
        {
            float strength = (hitEnd - Time.time) / HitDuration;
            controller.Move(hitDirection * (strength * 2.2f * Time.deltaTime));
            ApplyHitPose(strength);
            return;
        }

        if (hitEnd > 0f)
        {
            hitEnd = 0f;
            SetPose(idle, 1f);
        }

        if (windingUp)
        {
            if (Time.time < windupEnd)
                return;

            windingUp = false;
            SetPose(idle, 1f);
            nextShot = Time.time + UnityEngine.Random.Range(2.6f, 3.6f);
            if (CanSeePlayer(out Vector3 origin, out Vector3 travel))
                LunchCombatProjectile.Spawn(origin, travel, projectile);
            return;
        }

        if (Time.time >= nextShot)
        {
            if (CanSeePlayer(out _, out _))
            {
                windingUp = true;
                windupEnd = Time.time + FireDelay;
                SetPose(attack, 1f);
                return;
            }

            nextShot = Time.time + BlockedShotRetry;
        }

        MoveAroundPlayer();
    }

    private void MoveAroundPlayer()
    {
        Vector3 toward = player.AimPoint - transform.position;
        toward.y = 0;
        float distance = toward.magnitude;
        if (distance > MovementRange || distance < .05f)
            return;

        if (Time.time >= nextDirectionChange)
        {
            strafeDirection = -strafeDirection;
            nextDirectionChange = Time.time + UnityEngine.Random.Range(.85f, 1.9f);
        }

        Vector3 forward = toward / distance;
        Vector3 side = Vector3.Cross(Vector3.up, forward) * strafeDirection;
        Vector3 velocity;
        switch (movementStyle)
        {
            case MovementStyle.Approach:
                velocity = Mathf.Clamp((distance - 2.1f) * 1.15f, 0, 2.05f) * forward
                    + side * (Mathf.Sin(Time.time * 2.2f + motionPhase) * .42f);
                break;
            case MovementStyle.Strafe:
                velocity = Mathf.Clamp(distance - 4.0f, -.9f, 1.5f) * forward + side * 1.44f;
                break;
            default:
                velocity = Mathf.Clamp((distance - 6.0f) * .9f, -1.25f, 1.35f) * forward
                    + side * (.40f + Mathf.PingPong(Time.time + motionPhase, .50f));
                break;
        }

        controller.Move(velocity * (Time.deltaTime * (CanFinish ? .72f : 1f)));
    }

    public void TakeHit(int damage, Vector3 direction)
    {
        if (defeatedState)
            return;

        health = Mathf.Max(0, health - damage);
        windingUp = false;
        direction.y = 0;
        hitDirection = direction.normalized;
        hitEnd = Time.time + HitDuration;
        nextShot = Mathf.Max(nextShot, hitEnd + .55f);
        ApplyHitPose(1f);
        if (health == 0)
            StartCoroutine(Fall(false));
        else
            outline.enabled = CanFinish;
    }

    private void ApplyHitPose(float strength)
    {
        SetPose(idle, Mathf.Lerp(1f, .80f, strength));
        var scale = body.transform.localScale;
        scale.x *= 1f + .17f * strength;
        body.transform.localScale = scale;
        body.transform.localRotation = Quaternion.Euler(0, 0, strafeDirection * 13f * strength);
        body.color = Color.Lerp(baseColor, new Color32(255, 128, 92, 255), strength * .90f);
    }

    public bool TryFinish()
    {
        if (!CanFinish)
            return false;

        StartCoroutine(Fall(true));
        return true;
    }

    private IEnumerator Fall(bool finisher)
    {
        defeatedState = true;
        health = 0;
        controller.enabled = false;
        outline.enabled = false;
        if (finisher)
        {
            SetPose(finishedFace, 1f);
            yield return new WaitForSeconds(.28f);
        }
        else
            yield return new WaitForSeconds(.11f);

        SetPose(fallen, .41f);
        GameAudio.Play("KnockDown");
        defeated?.Invoke();
        yield return new WaitForSeconds(FallenDuration);
        Destroy(gameObject);
    }

    private void SetPose(Sprite pose, float heightRatio)
    {
        float scaleRatio = idle.bounds.size.y / pose.bounds.size.y * heightRatio;
        var scale = idleScale * scaleRatio;
        body.sprite = pose;
        body.transform.localScale = scale;
        body.transform.localPosition = new Vector3(0, -pose.bounds.min.y * scale.y, 0);
        body.transform.localRotation = Quaternion.identity;
        body.color = baseColor;
        outline.sprite = pose;
    }

    private bool CanSeePlayer(out Vector3 origin, out Vector3 travel)
    {
        origin = transform.position + Vector3.up * 1.12f;
        travel = player.ProjectileTarget - origin;
        return LunchCombatProjectile.HasClearShot(origin, travel, player);
    }
}
