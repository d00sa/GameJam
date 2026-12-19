using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Makes the bus interior feel like it is driving through traffic:
/// the road outside scrolls past, the bus goes and stops (jammed traffic),
/// the camera rumbles, and passengers lurch when it brakes or pulls away.
/// The bus faces -Z (front of the bus), so the scenery flows toward +Z.
/// </summary>
public sealed class BusRideEffect : MonoBehaviour
{
    private const float SceneryY = -0.5f;
    private const float HalfLength = 15f;           // scenery spans z in [-15, 15]
    private const float Span = HalfLength * 2f;
    private const double DirectTripSeconds = 10d;

    [Tooltip("Plain square sprite used to draw the road outside.")]
    [SerializeField] private Sprite square;
    [Tooltip("Camera that rumbles (default: the main camera).")]
    [SerializeField] private Transform shakeCamera;

    [Header("Driving")]
    [SerializeField] private float cruiseSpeed = 6f;
    [SerializeField] private float acceleration = 2.5f;
    [SerializeField] private float braking = 4.5f;
    [Tooltip("Seconds of driving between stops (min, max).")]
    [SerializeField] private Vector2 driveTime = new Vector2(2.5f, 5f);
    [Tooltip("Seconds stuck in traffic (min, max).")]
    [SerializeField] private Vector2 stopTime = new Vector2(1.2f, 3f);

    [Tooltip("The bus stop bell. While the player carries it, nobody can ring it: the bus never stops.")]
    [SerializeField] private ItemData stopBell;
    [Tooltip("How much faster the bus goes once the driver has been 'asked nicely'.")]
    [SerializeField, Min(1f)] private float hurryFactor = 2.2f;
    [SerializeField, Min(1f)] private float campusDistance = 300f;
    [Tooltip("Fraction of the bus speed that counts toward the trip in normal traffic.")]
    [SerializeField, Range(0f, 1f)] private float congestedTravelRatio = .2f;

    [Header("Feel")]
    [SerializeField] private float rumble = 0.035f;
    [SerializeField] private float lurch = 0.06f;
    [SerializeField] private float passengerLurch = 0.12f;

    private sealed class Flow
    {
        public Transform transform;
        public float speedFactor; // how much of the bus speed it flows by
        public float ownSpeed;    // extra speed of its own (+Z = toward the back of the bus)
    }

    private readonly List<Flow> movers = new List<Flow>();
    private readonly List<(Transform visual, Vector3 baseLocal)> riders = new List<(Transform, Vector3)>();

    private Vector3 cameraBase;
    private bool driving = true;
    private float phaseEndsAt;
    private float lurchOffset;
    private float lastSpeed;
    private float distanceTraveled;
    private int shownProgress = -1;
    private bool arriving;
    private double boardedAt;
    private bool directTrip;

    /// <summary>Current bus speed (0 when stuck in traffic).</summary>
    public float Speed { get; private set; }
    public bool IsStopped => Speed < 0.05f;
    public bool IsDriving => driving;
    public Transform Scenery { get; private set; }
    public ItemData StopBell => stopBell;
    public float CruiseSpeed => cruiseSpeed;
    public bool IsHurrying { get; private set; }

    /// <summary>Nobody can ring for a stop: the bell is in the player's bag.</summary>
    public bool NoStops => stopBell != null && Inventory.Instance.Contains(stopBell);

    /// <summary>The driver floors it from now on.</summary>
    /// <summary>The bus has reached the campus stop; the player gets off at the front door (F).</summary>
    public bool Arrived { get; private set; }

    private const float ApproachShare = 0.15f; // the bus starts slowing over the last 15% of the trip

    private void ArriveAtStop()
    {
        Arrived = true;
        GameSession.ShowBusArrived();
        // The front door ("Exit") becomes something you can use; without one, just get off.
        var door = FindDoor();
        if (door != null)
            door.gameObject.AddComponent<BusDoorExit>().Bus = this;
        else
            GetOff();
    }

    private static Transform FindDoor()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            if (t.name == "Exit" && t.GetComponent<Collider>() != null)
                return t;
        return null;
    }

    /// <summary>Step off at the campus stop (only once the bus has stopped there).</summary>
    public bool GetOff()
    {
        if (!Arrived || arriving || !IsStopped)
            return false;
        if (!GameSession.TryTravelToCampus())
            return false;
        arriving = true;
        GameAudio.Play("Interact");
        return true;
    }

    public void Hurry()
    {
        if (IsHurrying)
            return;
        IsHurrying = true;
        cruiseSpeed *= hurryFactor;
        acceleration *= hurryFactor;
        rumble *= 1.6f;
    }

    /// <summary>Change the go/stop timing (also restarts the current phase). Handy for tests.</summary>
    public void SetTiming(Vector2 drive, Vector2 stop)
    {
        driveTime = drive;
        stopTime = stop;
        phaseEndsAt = Time.time + Random.Range(driving ? driveTime.x : stopTime.x, driving ? driveTime.y : stopTime.y);
    }

    private void Awake()
    {
        BuildScenery();
    }

    private void Start()
    {
        directTrip = GameSession.DirectBus;
        boardedAt = Time.unscaledTimeAsDouble;
        if (shakeCamera == null && Camera.main != null)
            shakeCamera = Camera.main.transform;
        if (shakeCamera != null)
            cameraBase = shakeCamera.position;

        foreach (Npc npc in FindObjectsByType<Npc>())
        {
            Transform visual = npc.transform.Find("Visual");
            if (visual != null)
                riders.Add((visual, visual.localPosition));
        }

        // Start already rolling.
        Speed = cruiseSpeed * 0.6f;
        lastSpeed = Speed;
        phaseEndsAt = Time.time + Random.Range(driveTime.x, driveTime.y);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || arriving || GameSession.GameplayBlocked)
            return;

        bool noStops = directTrip || NoStops;
        // Last stretch before the campus: no more random stops, the bus eases off and pulls in.
        float left = Mathf.Clamp01(1f - distanceTraveled / campusDistance);
        bool approaching = !Arrived && left < ApproachShare;
        if (Arrived)
        {
            driving = false; // pulled in at the campus stop: wait for the player to get off
        }
        else if (noStops || approaching)
        {
            driving = true;
            phaseEndsAt = Mathf.Max(phaseEndsAt, Time.time + 1f); // nobody rings: keep going
        }
        else if (Time.time >= phaseEndsAt)
        {
            driving = !driving;
            Vector2 range = driving ? driveTime : stopTime;
            phaseEndsAt = Time.time + Random.Range(range.x, range.y);
        }

        Speed = Arrived ? 0f // stops right at the stop
            : driving
            ? Mathf.MoveTowards(Speed, cruiseSpeed, acceleration * dt)
            : Mathf.MoveTowards(Speed, 0f, braking * dt);
        if (approaching)
            Speed = Mathf.Min(Speed, Mathf.Lerp(cruiseSpeed * 0.18f, cruiseSpeed, left / ApproachShare));

        if (directTrip)
        {
            double elapsed = Time.unscaledTimeAsDouble - boardedAt;
            distanceTraveled = campusDistance * Mathf.Clamp01((float)(elapsed / DirectTripSeconds));
        }
        else
        {
            float travelRatio = noStops || IsHurrying ? 1f : congestedTravelRatio;
            distanceTraveled = Mathf.Min(campusDistance, distanceTraveled + Speed * dt * travelRatio);
        }
        int progress = Mathf.FloorToInt(100f * distanceTraveled / campusDistance);
        if (progress != shownProgress)
        {
            shownProgress = progress;
            GameSession.ShowBusProgress(progress);
        }

        if (distanceTraveled >= campusDistance && !Arrived)
            ArriveAtStop();

        foreach (Flow m in movers)
        {
            Vector3 p = m.transform.localPosition;
            p.z += (Speed * m.speedFactor + m.ownSpeed) * dt;
            if (p.z > HalfLength) p.z -= Span;
            else if (p.z < -HalfLength) p.z += Span;
            m.transform.localPosition = p;
        }

        // Braking throws everyone forward (-Z), pulling away pushes them back (+Z).
        float accel = (Speed - lastSpeed) / dt;
        lastSpeed = Speed;
        lurchOffset = Mathf.Lerp(lurchOffset, Mathf.Clamp(accel / braking, -1f, 1f), 1f - Mathf.Exp(-6f * dt));

        float t = Time.time;
        float moving = Speed / Mathf.Max(0.01f, cruiseSpeed);
        float engine = IsStopped ? 0.25f : 1f; // idling engine still shakes a little
        if (shakeCamera != null)
        {
            Vector3 shake = new Vector3(
                (Mathf.PerlinNoise(t * 7f, 0.3f) - 0.5f) * 2f,
                0f,
                (Mathf.PerlinNoise(0.7f, t * 6f) - 0.5f) * 2f) * rumble * Mathf.Max(moving, engine * 0.4f);
            shake.z += lurchOffset * lurch;
            shakeCamera.position = cameraBase + shake;
        }

        for (int i = 0; i < riders.Count; i++)
        {
            (Transform visual, Vector3 baseLocal) = riders[i];
            if (visual == null)
                continue;
            float sway = Mathf.Sin(t * 2.3f + i * 1.7f) * 0.03f * moving;
            Vector3 world = new Vector3(sway, 0f, lurchOffset * passengerLurch);
            visual.localPosition = baseLocal + visual.parent.InverseTransformVector(world);
        }
    }

    private void OnDisable()
    {
        if (shakeCamera != null)
            shakeCamera.position = cameraBase;
    }

    // ---------- the road outside ----------

    private static readonly Color Asphalt = new Color(0.20f, 0.22f, 0.25f);
    private static readonly Color LaneWhite = new Color(0.85f, 0.87f, 0.85f);
    private static readonly Color CentreYellow = new Color(0.93f, 0.76f, 0.25f);
    private static readonly Color Pavement = new Color(0.55f, 0.56f, 0.54f);
    private static readonly Color PavementSeam = new Color(0.45f, 0.46f, 0.45f);
    private static readonly Color Curb = new Color(0.72f, 0.72f, 0.70f);
    private static readonly Color Tree = new Color(0.27f, 0.47f, 0.33f);
    private static readonly Color[] BuildingColors =
    {
        new Color(0.47f, 0.42f, 0.40f), new Color(0.38f, 0.44f, 0.52f), new Color(0.55f, 0.50f, 0.42f),
    };
    private void BuildScenery()
    {
        Scenery = new GameObject("Scenery (outside the bus)").transform;
        Scenery.SetParent(transform, false);

        // Road layout across X (bus at x = 0, about 7.3 wide, driving in the right lane):
        //   x < -9 oncoming lanes | -9 centre line | -9..-3.9 next lane | bus lane | 4.4 curb | sidewalk, trees, buildings
        Rect(-25f, 0f, 29.4f, Span + 2f, Asphalt, -100, false);
        Rect(10.2f, 0f, 11.6f, Span + 2f, Pavement, -100, false);
        Rect(4.5f, 0f, 0.25f, Span + 2f, Curb, -95, false);
        Rect(-9.1f, 0f, 0.12f, Span + 2f, CentreYellow, -95, false);
        Rect(-8.85f, 0f, 0.12f, Span + 2f, CentreYellow, -95, false);

        var rng = new System.Random(7);
        // Use top-down renders of the same models as the Stage01 vehicle prefabs.
        Sprite carSprite = Resources.Load<Sprite>("RoadTraffic/StreetCar");
        Sprite busSprite = Resources.Load<Sprite>("RoadTraffic/CityBus");

        // Lane dashes: between our lane and the next one, and between the two oncoming lanes.
        for (float z = -HalfLength; z < HalfLength; z += 3f)
        {
            Mover(Rect(-4.2f, z, 0.14f, 1.4f, LaneWhite, -94, true), 1f, 0f);
            Mover(Rect(-14.5f, z, 0.14f, 1.4f, LaneWhite, -94, true), 1f, 0f);
        }

        // Sidewalk paving seams.
        for (float z = -HalfLength; z < HalfLength; z += 2f)
            Mover(Rect(10.2f, z, 11.6f, 0.06f, PavementSeam, -98, true), 1f, 0f);

        // Street trees.
        for (float z = -HalfLength; z < HalfLength; z += 5f)
            Mover(Rect(6f, z, 1.3f, 1.3f, Tree, -90, true), 1f, 0f);

        // Shop fronts.
        for (float z = -HalfLength; z < HalfLength; z += 7.5f)
        {
            float length = 4.5f + (float)rng.NextDouble() * 2.5f;
            Color c = BuildingColors[rng.Next(BuildingColors.Length)];
            Mover(Rect(12.5f, z, 6.5f, length, c, -91, true), 1f, 0f);
        }

        // Cars in the next lane, crawling along in the same jam.
        for (int i = 0; i < 4; i++)
        {
            float z = -HalfLength + i * 7.5f;
            bool bus = i == 1;
            Sprite sprite = bus ? busSprite : carSprite;
            Mover(RoadVehicle(-6.5f, z + (float)rng.NextDouble(), sprite, bus, false), 0.2f, 0f);
        }

        // Oncoming traffic flows freely the other way.
        for (int i = 0; i < 3; i++)
        {
            float z = -HalfLength + i * 10f;
            bool bus = i == 1;
            Sprite sprite = bus ? busSprite : carSprite;
            Mover(RoadVehicle(-11.8f, z, sprite, bus, true), 1f, 7f);
            Mover(RoadVehicle(-17f, z + 4f, carSprite, false, true), 1f, 8.5f);
        }
    }

    private Transform RoadVehicle(float x, float z, Sprite sprite, bool bus, bool oncoming)
    {
        float width = bus ? 2.1f : 2f;
        float length = sprite != null ? width * sprite.bounds.size.y / sprite.bounds.size.x : (bus ? 8f : 4f);
        Transform vehicle = Rect(x, z, width, length,
            sprite != null ? Color.white : new Color(0.58f, 0.65f, 0.72f), -89, true, sprite);
        vehicle.name = bus ? "Passing bus" : "Passing car";
        // The interior's front is local -Z.
        if (!oncoming)
            vehicle.localRotation *= Quaternion.Euler(0f, 0f, 180f);
        return vehicle;
    }

    private Transform Rect(float x, float z, float width, float length, Color color, int order, bool moves,
        Sprite sprite = null)
    {
        var go = new GameObject(moves ? "Moving" : "Ground", typeof(SpriteRenderer));
        Transform t = go.transform;
        t.SetParent(Scenery, false);
        t.localPosition = new Vector3(x, SceneryY, z);
        t.localRotation = Quaternion.Euler(90f, 0f, 0f);
        t.localScale = new Vector3(width, length, 1f);
        var sr = go.GetComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : square;
        sr.color = color;
        sr.sortingOrder = order;
        if (sr.sprite != null)
        {
            // Sprites can be any pixel size: scale so the rect is exactly width x length.
            Vector3 size = sr.sprite.bounds.size;
            if (size.x > 0f && size.y > 0f)
                t.localScale = new Vector3(width / size.x, length / size.y, 1f);
        }
        return t;
    }

    private void Mover(Transform t, float speedFactor, float ownSpeed)
    {
        movers.Add(new Flow { transform = t, speedFactor = speedFactor, ownSpeed = ownSpeed });
    }
}
