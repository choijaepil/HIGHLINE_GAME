using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the HIGHLINE city, acrobat, and game interface at runtime.
/// </summary>
public sealed partial class HighlineGame : MonoBehaviour
{
    private enum RunState { Title, Controls, Settings, Playing, Paused, Fallen }
    private enum BirdKind { High, Low, Perching }

    private sealed class Leg
    {
        public AcrobatLimb Fabric;
        public Transform Shoe;
        public float Side;
    }

    private const float WireHeight = 12f;
    private const float StreetHeight = -32f;
    private const float StartingSpeed = 6.9f;
    private const float MaxSpeed = 11.8f;
    private const float SpeedRampMeters = 850f;
    private const float BirdFlightMeters = 9.5f;
    private const float JumpDuration = .72f;
    private const float LandingDuration = .20f;
    private const float GaitCycleMeters = 1.65f;
    private const float StanceFraction = .56f;
    private const float LegSegmentLength = .47f;
    private const float BalanceLimit = 18f;
    private const float RecoveryTime = .36f;
    private const float BalanceHoldRampSeconds = .22f;
    private const float DayCycleMeters = 500f;
    private const float DistrictMeters = 1000f;
    private const int ChunksPerDistrict = 24;
    private const float CityChunkMeters = DistrictMeters / ChunksPerDistrict;

    private static readonly Color[] DistrictPalettes =
    {
        new Color(.23f, .34f, .43f), new Color(.36f, .31f, .25f),
        new Color(.22f, .38f, .34f), new Color(.36f, .27f, .37f)
    };

    private RunState state = RunState.Title;
    private Camera gameCamera;
    private Light sun;
    private Transform acrobatRoot;
    private Transform acrobatVisual;
    private Transform polePivot;
    private Leg leftLeg;
    private Leg rightLeg;
    private AcrobatLimb leftSleeve;
    private AcrobatLimb rightSleeve;
    private Transform head;
    private Transform leftHand;
    private Transform rightHand;
    private LineRenderer wire;
    private ParticleSystem rain;
    private AudioSource windAudio;
    private AudioSource rainAudio;
    private AudioSource effectAudio;
    private AudioClip windClip;
    private AudioClip rainClip;
    private AudioClip warningClip;
    private AudioClip birdClip;

    private Material suitMaterial;
    private Material skinMaterial;
    private Material poleMaterial;
    private Material wireMaterial;
    private Material buildingMaterial;
    private Material windowMaterial;
    private Material litWindowMaterial;
    private Material roadMaterial;
    private Material trimMaterial;
    private Material birdMaterial;
    private Material birdWingMaterial;
    private Material highBirdWingMaterial;
    private Material lowBirdWingMaterial;
    private Material rainMaterial;
    private Material flagMaterial;
    private Material[] districtMaterials;
    private Mesh[] towerWindows;

    private readonly List<Transform> cityChunks = new List<Transform>();
    private int nextChunkIndex = 7;
    private Transform currentBird;
    private Transform leftWing;
    private Transform rightWing;
    private BirdKind currentBirdKind;
    private float birdCrossDistance;
    private float birdStartDistance;
    private float nextBirdDistance;
    private bool birdHit;
    private bool birdWarningShown;
    private float perchTimer;

    private float distanceMeters;
    private float bestMeters;
    private bool showLaunchTitle;
    private Transform scarfTail;
    private Transform morningBus;
    private Transform recordSign;
    private TextMesh recordLettering;
    private float recordTarget;
    private float recordGlow;
    private float leanAngle;
    private int heldBalanceDirection;
    private float balanceHoldSeconds;
    private float recoveryTimer;
    private float bodyLean;
    private float bodyLeanVelocity;
    private float poleLean;
    private float poleLeanVelocity;
    private float poseCrouch;
    private float crouchVelocity;
    private float strideWeight;
    private float strideVelocity;
    private float balanceTime;
    private float balancePhase;
    private float jumpTimer;
    private float landingTimer;
    private bool crouchHeld;
    private enum MovementSound { Jump, Land, Crouch }
    private readonly AudioClip[,] movementSounds = new AudioClip[3, 3];
    private float rainEndDistance;
    private float nextRainDistance;
    private bool raining;
    private bool rainWarningShown;
    private float rainPulseTimer;
    private int windDirection = 1;
    private int upcomingWindDirection;
    private float windStrength;
    private float nextWindDistance;
    private int patternSeed;
    private bool secondPulsePending;
    private float gustRate;
    private float leanVelocity;
    private bool catchArmed;
    private AudioClip catchClip;
    private float gustTimer;
    private float gustDuration;
    private float gustWarningTimer;
    private bool gustActive;
    private string alertText = "";
    private float alertUntil;
    private string timeOfDay = "아침";
    private int districtIndex;
    private bool newRecord;
    private string fallReason;
    private bool ambienceEnabled = true;

    private GUIStyle titleStyle;
    private GUIStyle subtitleStyle;
    private GUIStyle buttonStyle;
    private GUIStyle alertStyle;
    private GUIStyle largeNumberStyle;
    private GUIStyle wordmarkStyle;
    private GUIStyle titleDetailStyle;
    private GUIStyle primaryButtonStyle;
    private Texture2D panelTexture;
    private Texture2D titleScrim;
    private Texture2D primaryButtonTexture;
    private Texture2D primaryHoverTexture;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (SceneManager.GetActiveScene().name != "Highline") return;
        if (FindAnyObjectByType<HighlineGame>() != null) return;
        new GameObject("HighlineGame").AddComponent<HighlineGame>();
    }

    private void Awake()
    {
        course = (Course)Mathf.Clamp(PlayerPrefs.GetInt("HIGHLINE_Course", 0), 0, 2);
        ambienceEnabled = PlayerPrefs.GetInt("HIGHLINE_Ambience", 1) != 0;
        balanceCoachCompleted = PlayerPrefs.GetInt(BalanceCoachPreference, 0) != 0;
        BuildMaterials();
        BuildWorld();
        BuildAcrobat();
        SetupCameraAndLighting();
        SetupRain();
        SetupAudio();
        UpdateAudio();
        SetupGui();
        SetupCourses();
        ResetRun(false);
    }

    private void Update()
    {
        if (state == RunState.Title || state == RunState.Controls || state == RunState.Settings)
        {
            if (state == RunState.Title && Keyboard.current != null)
            {
                if (Keyboard.current.leftArrowKey.wasPressedThisFrame) ChangeCourse(-1);
                else if (Keyboard.current.rightArrowKey.wasPressedThisFrame) ChangeCourse(1);
            }
            AnimateStreetAndScarf(Time.deltaTime);
            UpdateAudio();
            UpdateWorldPresentation();
            return;
        }

        if (state == RunState.Paused)
        {
            UpdateAudio();
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                state = RunState.Playing;
            return;
        }
        if (state == RunState.Fallen)
        {
            if (fallElapsed < FallAnimationSeconds) UpdateAcrobatFall(Time.deltaTime);
            UpdateAudio();
            return;
        }
        if (state != RunState.Playing) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            state = RunState.Paused;
            heldBalanceDirection = 0;
            balanceHoldSeconds = 0f;
            return;
        }

        float dt = Time.deltaTime;
        float previousDistance = distanceMeters;
        float speedProgress = Mathf.Clamp01(distanceMeters / SpeedRampMeters);
        distanceMeters += Mathf.Lerp(StartingSpeed, MaxSpeed, speedProgress) * dt;
        float difficulty = Mathf.Clamp01(distanceMeters / SpeedRampMeters);
        float stage = Mathf.Floor(distanceMeters / 100f);

        bool leftHeld = keyboard.leftArrowKey.isPressed;
        bool rightHeld = keyboard.rightArrowKey.isPressed;
        int direction = (rightHeld ? 1 : 0) - (leftHeld ? 1 : 0);
        float previousLean = leanAngle;


        bool crouching = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
        UpdateMovement(dt, keyboard.spaceKey.wasPressedThisFrame, crouching);

        if (course == Course.Canyon)
        {
            UpdateWind(dt, difficulty);
            UpdateRain(dt, stage);
            UpdateBird(dt, stage, previousDistance);
        }
        UpdateCrossing(difficulty, crouching);
        if (state == RunState.Fallen) return;
        UpdateBalanceMotion(direction, difficulty, dt);
        // Keep a large impact recoverable with a well-timed correction.
        leanAngle = Mathf.Clamp(leanAngle, -BalanceLimit - 5f, BalanceLimit + 5f);
        recoveryTimer = Mathf.Abs(leanAngle) >= BalanceLimit ? recoveryTimer + dt : 0f;
        UpdateBalanceCoach(previousLean, direction, leftHeld || rightHeld);
        UpdateAcrobatVisual(dt, crouching);
        UpdateCityChunks();
        UpdateWorldPresentation();
        UpdateAudio();

        if (recoveryTimer >= RecoveryTime) Fall();
    }

    private void BuildMaterials()
    {
        suitMaterial = MakeMaterial("Acrobat suit", new Color(.62f, .22f, .15f), .08f);
        skinMaterial = MakeMaterial("Warm skin", new Color(.72f, .48f, .34f), .04f);
        poleMaterial = MakeMaterial("Balance pole", new Color(.66f, .58f, .40f), .5f);
        wireMaterial = MakeMaterial("Braided steel wire", new Color(.30f, .37f, .42f), .8f);
        wireMaterial.EnableKeyword("_EMISSION");
        wireMaterial.SetColor("_EmissionColor", new Color(.085f, .10f, .11f));
        buildingMaterial = MakeMaterial("City concrete", new Color(.30f, .37f, .43f), .15f);
        windowMaterial = MakeMaterial("Blue glass", new Color(.18f, .36f, .47f), .26f);
        litWindowMaterial = MakeMaterial("Occupied windows", new Color(.28f, .36f, .40f), .10f);
        litWindowMaterial.EnableKeyword("_EMISSION");
        roadMaterial = MakeMaterial("Street asphalt", new Color(.11f, .14f, .17f), 0f);
        trimMaterial = MakeMaterial("Metal and rubber trim", new Color(.14f, .18f, .21f), .14f);
        birdMaterial = MakeMaterial("Bird plumage", new Color(.66f, .49f, .31f), .03f);
        birdWingMaterial = MakeMaterial("Pale wing markings", new Color(.93f, .81f, .60f), 0f);
        birdWingMaterial.EnableKeyword("_EMISSION");
        birdWingMaterial.SetColor("_EmissionColor", new Color(.27f, .17f, .073f));
        highBirdWingMaterial = MakeMaterial("High bird cyan markings", new Color(.42f, .88f, 1f), 0f);
        highBirdWingMaterial.EnableKeyword("_EMISSION");
        highBirdWingMaterial.SetColor("_EmissionColor", new Color(.08f, .34f, .49f));
        lowBirdWingMaterial = MakeMaterial("Low bird amber markings", new Color(1f, .65f, .23f), 0f);
        lowBirdWingMaterial.EnableKeyword("_EMISSION");
        lowBirdWingMaterial.SetColor("_EmissionColor", new Color(.48f, .19f, .04f));
        flagMaterial = MakeMaterial("Wind flags", new Color(.83f, .39f, .17f), .1f);
        districtMaterials = new Material[DistrictPalettes.Length];
        for (int i = 0; i < districtMaterials.Length; i++)
            districtMaterials[i] = MakeMaterial("District " + (i + 1), DistrictPalettes[i], .18f);
        BuildPresentationMaterials();

        Texture2D concrete = Resources.Load<Texture2D>("HighlineArt/concrete_wall_004_diff_1k");
        ApplyConcrete(buildingMaterial, concrete, new Vector2(3f, 2f));
        foreach (Material facade in districtMaterials)
            ApplyConcrete(facade, concrete, new Vector2(5f, 14f));

        towerWindows = new Mesh[3];
        for (int i = 0; i < towerWindows.Length; i++)
            towerWindows[i] = BuildWindowMesh(11 + i * 3, 4 + i);
    }

    private static void ApplyConcrete(Material material, Texture2D concrete, Vector2 tiling)
    {
        if (concrete == null) return;
        material.mainTexture = concrete;
        material.mainTextureScale = tiling;
        material.SetFloat("_Smoothness", .22f);
    }

    private Material MakeMaterial(string materialName, Color color, float metallic)
    {
        Material template = Resources.Load<Material>("HighlineArt/RuntimeLit");
        Shader shader = template != null ? template.shader : Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader) { name = materialName };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .42f);
        return material;
    }

    private void BuildWorld()
    {
        GameObject wireObject = new GameObject("Endless tightrope");
        wireObject.transform.SetParent(transform, false);
        wire = wireObject.AddComponent<LineRenderer>();
        wire.useWorldSpace = true;
        wire.positionCount = 61;
        wire.startWidth = .045f;
        wire.endWidth = .045f;
        wire.sharedMaterial = wireMaterial;
        wire.numCapVertices = 3;
        wire.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        BuildCourseArt();
        BuildStreetDetails();

        GameObject distantCity = new GameObject("Distant fictional skyline");
        skyline = distantCity.transform;
        distantCity.transform.SetParent(transform, false);
        for (int i = 0; i < 32; i++)
        {
            float x = (i % 2 == 0 ? -1f : 1f) * (39f + (i * 11 % 67));
            float z = 25f + i * 15f;
            float height = 48f + (i * 17 % 70);
            CreatePrimitive(PrimitiveType.Cube, "Distant tower", new Vector3(x, StreetHeight + height * .5f, z),
                new Vector3(8f + i % 9, height, 10f + i % 11), districtMaterials[i % districtMaterials.Length], distantCity.transform);
        }
    }

    private void BuildCityChunk(int chunkIndex)
    {
        Transform chunk = new GameObject("Skyline block " + chunkIndex).transform;
        chunk.SetParent(transform, false);
        chunk.position = new Vector3(0f, 0f, GetCityChunkCenter(chunkIndex));
        if (course != Course.City)
        {
            chunk.name = (InOrbit ? "Orbital bay " : "Ravine reach ") + chunkIndex;
            if (InOrbit) BuildOrbit(chunk, chunkIndex); else BuildCanyon(chunk, chunkIndex);
            cityChunks.Add(chunk);
            return;
        }
        DressCityCourse(chunk, chunkIndex);
        int zone = Mathf.Max(0, chunkIndex) / ChunksPerDistrict;
        CityDistrict district = (CityDistrict)(zone % districtMaterials.Length);
        if (district == CityDistrict.Riverfront)
            BuildRiverfront(chunk, chunkIndex);
        else
            BuildStreet(chunk, chunkIndex);

        for (int side = -1; side <= 1; side += 2)
        {
            BuildDistrictBlock(chunk, chunkIndex, district, side);
        }
        cityChunks.Add(chunk);
    }

    private static float GetCityChunkCenter(int chunkIndex)
    {
        return (chunkIndex + .5f) * CityChunkMeters;
    }

    private static Mesh BuildWindowMesh(int floors, int columns)
    {
        var vertices = new List<Vector3>();
        var glass = new List<int>();
        var lit = new List<int>();
        for (int face = 0; face < 4; face++)
        {
            Vector3 outward = Quaternion.Euler(0f, 90f * face, 0f) * Vector3.forward;
            Vector3 across = Vector3.Cross(Vector3.up, outward);
            int panes = face % 2 == 0 ? columns : columns + 2;
            for (int floor = 0; floor < floors; floor++)
            for (int pane = 0; pane < panes; pane++)
            {
                Vector3 center = outward * .503f +
                    across * (((pane + .5f) / panes - .5f) * .90f) +
                    Vector3.up * (((floor + .5f) / floors - .5f) * .94f);
                Vector3 halfWidth = across * (.34f / panes);
                Vector3 halfHeight = Vector3.up * (.32f / floors);
                int start = vertices.Count;
                vertices.Add(center - halfWidth - halfHeight);
                vertices.Add(center + halfWidth - halfHeight);
                vertices.Add(center + halfWidth + halfHeight);
                vertices.Add(center - halfWidth + halfHeight);
                List<int> triangles = (face * 3 + floor * 11 + pane * 7 + floor * pane) % 13 < 4 ? lit : glass;
                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }
        }
        var mesh = new Mesh { name = "Modular high-rise windows", subMeshCount = 2 };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(glass, 0);
        mesh.SetTriangles(lit, 1);
        mesh.RecalculateNormals();
        return mesh;
    }

    private void BuildAcrobat()
    {
        acrobatRoot = new GameObject("Tightrope acrobat").transform;
        acrobatRoot.SetParent(transform, false);
        acrobatRoot.position = new Vector3(0f, WireHeight, 0f);

        acrobatVisual = new GameObject("Acrobat body and balance pole").transform;
        acrobatVisual.SetParent(acrobatRoot, false);
        head = new GameObject("Head pivot").transform;
        head.SetParent(acrobatVisual, false);
        head.localPosition = new Vector3(0f, 1.42f, .02f);
        BuildAcrobatClothing();
        scarfTail = new GameObject("Scarf knot").transform;
        scarfTail.SetParent(acrobatVisual, false);
        scarfTail.localPosition = new Vector3(-.08f, 1.37f, -.10f);
        CreateLocalPrimitive(PrimitiveType.Cube, "Woven scarf end", new Vector3(0f, -.11f, -.025f),
            new Vector3(.09f, .24f, .018f), flagMaterial, scarfTail);
        leftLeg = BuildAcrobatLeg("Left", -1f);
        rightLeg = BuildAcrobatLeg("Right", 1f);
        leftSleeve = BuildAcrobatLimb("Left articulated sleeve", acrobatVisual, true);
        rightSleeve = BuildAcrobatLimb("Right articulated sleeve", acrobatVisual, true);

        polePivot = new GameObject("Balance pole pivot").transform;
        polePivot.SetParent(acrobatVisual, false);
        polePivot.localPosition = new Vector3(0f, 1.23f, .19f);
        leftHand = BuildAcrobatGrip("Left hand on grip", -.56f);
        rightHand = BuildAcrobatGrip("Right hand on grip", .56f);

        Transform pole = CreateLocalPrimitive(PrimitiveType.Cylinder, "Long balance pole", Vector3.zero,
            new Vector3(.045f, 1.95f, .045f), poleMaterial, polePivot);
        pole.localRotation = Quaternion.Euler(0f, 0f, 90f);
        CreateLocalPrimitive(PrimitiveType.Sphere, "Pole left weight", new Vector3(-1.95f, 0f, 0f),
            new Vector3(.11f, .11f, .11f), flagMaterial, polePivot);
        CreateLocalPrimitive(PrimitiveType.Sphere, "Pole right weight", new Vector3(1.95f, 0f, 0f),
            new Vector3(.11f, .11f, .11f), flagMaterial, polePivot);
        for (int side = -1; side <= 1; side += 2)
        {
            CreateLocalPrimitive(PrimitiveType.Cylinder, "Pole grip wrap", new Vector3(side * .56f, 0f, 0f),
                new Vector3(.061f, .15f, .061f), gloveMaterial, polePivot).localRotation = Quaternion.Euler(0f, 0f, 90f);
            CreateLocalPrimitive(PrimitiveType.Cylinder, "Pole reflective marker", new Vector3(side * 1.83f, 0f, 0f),
                new Vector3(.067f, .060f, .067f), poleSignalMaterial, polePivot).localRotation = Quaternion.Euler(0f, 0f, 90f);
        }
    }

    private Transform CreateLocalPrimitive(PrimitiveType type, string objectName, Vector3 localPosition, Vector3 scale, Material material, Transform parent)
    {
        Transform instance = CreatePrimitive(type, objectName, parent.position + localPosition, scale, material, parent);
        instance.localPosition = localPosition;
        instance.localRotation = Quaternion.identity;
        return instance;
    }

    private Transform CreatePrimitive(PrimitiveType type, string objectName, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        GameObject instance = GameObject.CreatePrimitive(type);
        instance.name = objectName;
        instance.transform.SetParent(parent, true);
        instance.transform.position = position;
        instance.transform.localScale = scale;
        Renderer renderer = instance.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        Collider collider = instance.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        return instance.transform;
    }

    private void SetupCameraAndLighting()
    {
        gameCamera = Camera.main;
        if (gameCamera == null)
        {
            GameObject cameraObject = new GameObject("Highline Camera");
            cameraObject.tag = "MainCamera";
            gameCamera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }
        gameCamera.clearFlags = CameraClearFlags.SolidColor;
        gameCamera.fieldOfView = 66f;
        gameCamera.allowMSAA = true;
        gameCamera.nearClipPlane = .1f;
        gameCamera.farClipPlane = 600f;

        sun = FindAnyObjectByType<Light>();
        if (sun == null)
        {
            GameObject lightObject = new GameObject("Highline sunlight");
            sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
        }
        sun.transform.rotation = Quaternion.Euler(34f, -28f, 0f);
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = .0032f;
        SetupPresentationLighting();
    }

    private void SetupRain()
    {
        GameObject rainObject = new GameObject("Rain ambience");
        rainObject.transform.SetParent(transform, false);
        rain = rainObject.AddComponent<ParticleSystem>();
        var main = rain.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = 1.5f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(.018f, .036f);
        main.startColor = new Color(.66f, .80f, .94f, .62f);
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emission = rain.emission;
        emission.rateOverTime = 320f;
        var shape = rain.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(28f, .10f, 9f);
        var velocity = rain.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.y = -18f;
        var renderer = rain.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 3f;
        renderer.velocityScale = .027f;
        renderer.cameraVelocityScale = 0f;
        Shader rainShader = Shader.Find("Sprites/Default");
        if (rainShader != null)
        {
            rainMaterial = new Material(rainShader) { name = "Translucent rain" };
            renderer.sharedMaterial = rainMaterial;
        }
        rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        PositionRain();
    }

    private void PositionRain()
    {
        if (rain == null || gameCamera == null) return;
        Transform view = gameCamera.transform;
        // Local down matches screen down, including when the camera looks down into the city.
        float topAtFarEdge = Mathf.Tan(gameCamera.fieldOfView * .5f * Mathf.Deg2Rad) * 12.5f + .4f;
        var shape = rain.shape;
        shape.scale = new Vector3((topAtFarEdge * gameCamera.aspect + .5f) * 2f, .10f, 9f);
        rain.transform.SetPositionAndRotation(view.position + view.forward * 8f + view.up * topAtFarEdge, view.rotation);
    }
    private void UpdateMovement(float dt, bool jumpPressed, bool crouching)
    {
        if (jumpPressed && jumpTimer <= 0f && perchTimer <= 0f)
        {
            jumpTimer = JumpDuration;
            PlayMovementSound(MovementSound.Jump);
        }
        else if (crouching && !crouchHeld && jumpTimer <= 0f)
            PlayMovementSound(MovementSound.Crouch);
        crouchHeld = crouching;

        landingTimer = Mathf.Max(0f, landingTimer - dt);
        if (jumpTimer <= 0f) return;
        jumpTimer = Mathf.Max(0f, jumpTimer - dt);
        if (jumpTimer == 0f)
        {
            landingTimer = LandingDuration;
            PlayMovementSound(MovementSound.Land);
        }
    }

    private void PlayMovementSound(MovementSound sound)
    {
        PlayEffect(movementSounds[(int)course, (int)sound]);
    }

    private void SetupAudio()
    {
        foreach (Course zone in System.Enum.GetValues(typeof(Course)))
        foreach (MovementSound sound in System.Enum.GetValues(typeof(MovementSound)))
            movementSounds[(int)zone, (int)sound] = Resources.Load<AudioClip>("HighlineAudio/" + zone + sound);

        windAudio = gameObject.AddComponent<AudioSource>();
        rainAudio = gameObject.AddComponent<AudioSource>();
        effectAudio = gameObject.AddComponent<AudioSource>();
        windAudio.loop = true;
        rainAudio.loop = true;
        windAudio.spatialBlend = 0f;
        rainAudio.spatialBlend = 0f;
        effectAudio.spatialBlend = 0f;
        windClip = MakeNoiseClip("Wind ambience", 2f, 240f, 12f, .12f);
        rainClip = MakeNoiseClip("Rain ambience", 2f, 1800f, 1100f, .085f);
        warningClip = MakeToneClip("Weather warning", 620f, .13f);
        catchClip = MakeWireCatchClip();
        birdClip = Resources.Load<AudioClip>("HighlineAudio/CanopyCall");
        windAudio.clip = windClip;
        windAudio.volume = .32f;
        windAudio.Play();
    }

    private static AudioClip MakeWireCatchClip()
    {
        const int rate = 22050;
        var samples = new float[rate / 4];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate;
            float phase = 2f * Mathf.PI * (181f * t + .16f * (1f - Mathf.Exp(-36f * t)));
            float envelope = Mathf.Min(1f, t * 450f) * Mathf.Exp(-24f * t);
            samples[i] = envelope * (.15f * Mathf.Sin(phase) + .06f * Mathf.Sin(phase * 3.02f));
        }
        var clip = AudioClip.Create("Wire tension", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip MakeNoiseClip(string clipName, float seconds, float lowPassHz, float highPassHz, float volume)
    {
        int sampleRate = 22050;
        int count = Mathf.CeilToInt(sampleRate * seconds);
        float[] samples = new float[count];
        System.Random random = new System.Random(173);
        float smooth = 0f;
        for (int i = 0; i < count; i++)
        {
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            smooth = Mathf.Lerp(smooth, noise, Mathf.Clamp01(lowPassHz / sampleRate));
            float high = noise - smooth;
            samples[i] = (smooth * .7f + high * Mathf.Clamp01(highPassHz / 5000f)) * volume;
        }
        AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip MakeToneClip(string clipName, float frequency, float seconds)
    {
        int sampleRate = 22050;
        int count = Mathf.CeilToInt(sampleRate * seconds);
        float[] samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = Mathf.Sin(Mathf.PI * i / count);
            samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * .08f;
        }
        AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void SetupGui()
    {
        panelTexture = MakeUiTexture(new Color(.035f, .058f, .09f, .91f));
        primaryButtonTexture = MakeUiTexture(new Color(.98f, .70f, .38f));
        primaryHoverTexture = MakeUiTexture(new Color(1f, .82f, .55f));
        secondaryButtonTexture = MakeUiTexture(new Color(.09f, .15f, .20f, .96f));
        secondaryHoverTexture = MakeUiTexture(new Color(.15f, .23f, .29f));
        titleScrim = new Texture2D(96, 1, TextureFormat.RGBA32, false);
        titleScrim.wrapMode = TextureWrapMode.Clamp;
        for (int i = 0; i < 96; i++)
        {
            float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.16f, .99f, i / 95f));
            titleScrim.SetPixel(i, 0, new Color(.024f, .036f, .060f, alpha * .97f));
        }
        titleScrim.Apply(false, true);
    }

    private static Texture2D MakeUiTexture(Color color)
    {
        var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.SetPixel(0, 0, color);
        texture.Apply(false, true);
        return texture;
    }

    private void ResetRun(bool beginPlaying)
    {
        bool fromTitle = beginPlaying && state == RunState.Title;
        showLaunchTitle = fromTitle;
        recordTarget = bestMeters;
        recordGlow = 0f;
        recordSign.position = new Vector3(-3.5f, WireHeight + .35f, recordTarget);
        recordLettering.text = Mathf.FloorToInt(recordTarget) + " m";
        recordSign.gameObject.SetActive(false);
        if (!fromTitle) morningBus.position = new Vector3(4f, 1.5f, 96f);
        morningBus.gameObject.SetActive(course == Course.City);
        distanceMeters = 0f;
        ResetCrossings();
        weatherCover = 0f;
        leanAngle = 0f;
        heldBalanceDirection = 0;
        balanceHoldSeconds = 0f;
        recoveryTimer = 0f;
        leanVelocity = 0f;
        catchArmed = false;
        gustRate = 0f;
        secondPulsePending = false;
        patternSeed = UnityEngine.Random.Range(0, 65536);
        dangerPose = 0f;
        dangerPoseVelocity = 0f;
        fallElapsed = 0f;
        bodyLean = 0f;
        bodyLeanVelocity = 0f;
        poleLean = 0f;
        poleLeanVelocity = 0f;
        poseCrouch = 0f;
        crouchVelocity = 0f;
        strideWeight = 0f;
        strideVelocity = 0f;
        balanceTime = 0f;
        balancePhase = UnityEngine.Random.value < .5f ? Mathf.PI * .5f : Mathf.PI * 1.5f;
        jumpTimer = 0f;
        landingTimer = 0f;
        crouchHeld = false;
        raining = false;
        rainWarningShown = false;
        rainEndDistance = 0f;
        nextRainDistance = 210f;
        rainPulseTimer = 2f;
        windDirection = UnityEngine.Random.value > .5f ? 1 : -1;
        upcomingWindDirection = windDirection;
        nextWindDistance = 28f;
        gustTimer = 0f;
        gustWarningTimer = 0f;
        gustActive = false;
        windStrength = .15f;
        nextBirdDistance = 108f;
        birdWarningShown = false;
        birdHit = false;
        perchTimer = 0f;
        if (currentBird != null) Destroy(currentBird.gameObject);
        currentBird = null;
        if (rain != null) rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (rainAudio != null && rainAudio.isPlaying) rainAudio.Stop();
        if (acrobatRoot != null) acrobatRoot.SetPositionAndRotation(new Vector3(0f, WireHeight, 0f), Quaternion.identity);
        if (acrobatVisual != null)
        {
            acrobatVisual.localRotation = Quaternion.identity;
            acrobatVisual.localScale = Vector3.one;
        }
        if (polePivot != null) polePivot.localRotation = Quaternion.identity;
        state = beginPlaying ? RunState.Playing : RunState.Title;
        ResetBalanceCoach();
        alertText = "";
        alertUntil = 0f;
        newRecord = false;
        districtIndex = 0;
        districtBannerUntil = 0f;
        if (!fromTitle && (cityChunks.Count != 8 || nextChunkIndex != 7))
        {
            for (int i = cityChunks.Count - 1; i >= 0; i--)
                if (cityChunks[i] != null) RemoveChunk(cityChunks[i]);
            cityChunks.Clear();
            for (int i = -1; i < 7; i++) BuildCityChunk(i);
            nextChunkIndex = 7;
        }
        UpdateAcrobatVisual(0f, false);
        UpdateCamera(snap: !fromTitle);
    }

    private void StartRun()
    {
        ResetRun(true);
    }

    private void UpdateBalanceMotion(int direction, float difficulty, float dt)
    {
        if (direction != heldBalanceDirection)
        {
            heldBalanceDirection = direction;
            balanceHoldSeconds = 0f;
        }
        // Short integration steps keep press, release and coasting consistent across frame rates.
        while (dt > 0f)
        {
            float step = Mathf.Min(dt, 1f / 90f);
            dt -= step;
            balanceTime += step;
            float sway = Mathf.Sin(balanceTime * (1.14f + difficulty * .56f) + balancePhase) * 15f
                + Mathf.Sin(balanceTime * 3.85f + balancePhase) * 4.8f;
            float tilt = Mathf.Clamp01(Mathf.Abs(leanAngle) / BalanceLimit);
            float drift = leanAngle * (.62f + tilt * .49f + difficulty * .30f);
            float control = direction * Mathf.SmoothStep(34f, 60f, balanceHoldSeconds / BalanceHoldRampSeconds);
            balanceHoldSeconds = Mathf.Min(BalanceHoldRampSeconds, balanceHoldSeconds + step);
            // Full opposite input retains steering authority during the strongest wet gust.
            float openingWeight = Mathf.Lerp(.65f, 1f, Mathf.SmoothStep(0f, 1f, balanceTime / 2.5f));
            float disturbance = sway * openingWeight * Mathf.Lerp(1f, 1.75f, difficulty) + drift + gustRate;
            if (InOrbit)
            {
                if (direction * orbitRoll < 0f)
                    orbitRoll = Mathf.MoveTowards(orbitRoll, 0f, 57f * step);
                disturbance += orbitRoll;
            }
            float targetRate = Mathf.Clamp(disturbance, -49f, 49f) + control;
            float response = direction == 0 && InOrbit ? 2.9f : direction == 0 && raining ? 3.35f : 6.8f;
            leanVelocity = Mathf.Lerp(leanVelocity, targetRate, 1f - Mathf.Exp(-response * step));
            leanAngle += leanVelocity * step;
            if (Mathf.Abs(leanAngle) > BalanceLimit * .68f && direction * leanAngle < 0f)
                catchArmed = true;
            if (catchArmed && Mathf.Abs(leanAngle) < 5f)
            {
                catchArmed = false;
                PlayEffect(catchClip);
            }
        }
    }

    private bool BirdFirst(int block)
    {
        return (Mathf.PerlinNoise(patternSeed * .031f, block * .73f) > .5f);
    }

    private void UpdateWind(float dt, float difficulty)
    {
        gustRate = 0f;
        if (gustActive)
        {
            gustTimer -= dt;
            float progress = 1f - Mathf.Clamp01(gustTimer / gustDuration);
            float envelope = Mathf.SmoothStep(0f, 1f, Mathf.Min(progress * 5f, (1f - progress) * 5f));
            float rainBoost = raining ? 1.25f : 1f;
            gustRate = windDirection * windStrength * envelope * rainBoost;
            if (gustTimer <= 0f)
            {
                gustActive = false;
                windStrength = .15f;
                if (secondPulsePending)
                {
                    secondPulsePending = false;
                    gustWarningTimer = .75f;
                    alertText = "같은 방향 · 두 번째 돌풍";
                    alertUntil = Time.time + gustWarningTimer;
                }
            }
            return;
        }

        if (gustWarningTimer > 0f)
        {
            gustWarningTimer -= dt;
            if (gustWarningTimer <= 0f)
            {
                gustActive = true;
                gustDuration = Mathf.Lerp(2.65f, 3.25f, difficulty);
                gustTimer = gustDuration;
                windStrength = Mathf.Lerp(16f, 27f, difficulty);
                alertText = windDirection < 0 ? "돌풍! 왼쪽으로 밀립니다" : "돌풍! 오른쪽으로 밀립니다";
                alertUntil = Time.time + 1.5f;
                PlayEffect(warningClip);
            }
            return;
        }

        if (distanceMeters >= nextWindDistance)
        {
            windDirection = upcomingWindDirection;
            upcomingWindDirection = UnityEngine.Random.value > .5f ? 1 : -1;
            int block = Mathf.FloorToInt(nextWindDistance / 100f);
            secondPulsePending = block >= 1 && !BirdFirst(block);
            int nextBlock = block + 1;
            nextWindDistance = nextBlock * 100f + (BirdFirst(nextBlock) ? 69f : 23f);
            gustWarningTimer = 1.18f;
            alertText = windDirection < 0 ? "돌풍 예보 · 왼쪽으로 밀립니다" : "돌풍 예보 · 오른쪽으로 밀립니다";
            if (secondPulsePending) alertText += " · 두 차례";
            alertUntil = Time.time + gustWarningTimer;
        }

    }

    private void UpdateRain(float dt, float stage)
    {
        if (!raining && distanceMeters >= nextRainDistance - 10f && !rainWarningShown)
        {
            rainWarningShown = true;
            alertText = "비 예보 · 줄이 미끄러워집니다";
            alertUntil = Time.time + 2f;
            PlayEffect(warningClip);
        }
        if (!raining && distanceMeters >= nextRainDistance)
        {
            raining = true;
            rainEndDistance = nextRainDistance + 90f;
            rainPulseTimer = 1.2f;
            if (rain != null && !InOrbit)
            {
                PositionRain();
                rain.Play();
            }
            if (rainAudio != null && rainClip != null && !InOrbit)
            {
                rainAudio.clip = rainClip;
                rainAudio.volume = .45f;
                rainAudio.Play();
            }
            alertText = "비가 내립니다 · 균형을 자주 보정하세요";
            alertUntil = Time.time + 2f;
        }
        if (raining)
        {
            rainPulseTimer -= dt;
            if (rainPulseTimer <= 0f)
            {
                leanVelocity += UnityEngine.Random.Range(-8f, 8f) * (1f + Mathf.Min(stage, 10f) * .04f);
                rainPulseTimer = UnityEngine.Random.Range(.46f, .95f);
            }
            if (distanceMeters >= rainEndDistance)
            {
                raining = false;
                rainWarningShown = false;
                nextRainDistance += UnityEngine.Random.Range(2, 4) * 100f;
                if (rain != null) rain.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (rainAudio != null) rainAudio.Stop();
                alertText = "비가 그쳤습니다";
                alertUntil = Time.time + 1.5f;
            }
        }
    }

    private void UpdateBird(float dt, float stage, float previousDistance)
    {
        if (currentBird == null)
        {
            if (distanceMeters >= nextBirdDistance - 14f && !birdWarningShown)
            {
                birdWarningShown = true;
                SelectBird(stage);
                alertText = currentBirdKind == BirdKind.High ? "높은 새 예고 · Ctrl 숙이기" :
                    currentBirdKind == BirdKind.Low ? "낮은 새 예고 · Space 점프" : "균형봉에 앉는 새 접근";
                alertUntil = Time.time + 1.5f;
                PlayEffect(birdClip);
            }
            if (distanceMeters >= nextBirdDistance)
            {
                SpawnBird();
                birdStartDistance = distanceMeters;
                birdCrossDistance = distanceMeters + BirdFlightMeters *
                    (currentBirdKind == BirdKind.Perching ? 1f : .5f);
                currentBird.position = new Vector3(-7.5f, GetBirdFlightHeight(0f), birdCrossDistance);
            }
            return;
        }

        if (currentBirdKind == BirdKind.Perching && birdHit)
        {
            perchTimer -= dt;
            if (perchTimer <= 0f)
            {
                Destroy(currentBird.gameObject);
                currentBird = null;
                birdHit = false;
                birdWarningShown = false;
                ScheduleNextBird();
            }
            else leanAngle -= 3.4f * dt;
            return;
        }

        float progress = Mathf.Clamp01((distanceMeters - birdStartDistance) / BirdFlightMeters);
        float crossX = Mathf.Lerp(-7.5f, 7.5f, progress);
        float bob = Mathf.Sin(Time.time * 8f) * (currentBirdKind == BirdKind.Low ? .026f : .085f);
        float flightHeight = GetBirdFlightHeight(progress) + bob;
        Vector3 flightPosition = new Vector3(crossX, flightHeight, birdCrossDistance);
        if (currentBirdKind == BirdKind.Perching)
        {
            Vector3 approach = new Vector3(Mathf.Lerp(-7.5f, -1.8f, progress),
                flightHeight, birdCrossDistance);
            flightPosition = Vector3.Lerp(approach, polePivot.TransformPoint(new Vector3(-1.8f, .15f, 0f)),
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.52f, 1f, progress)));
        }
        currentBird.position = flightPosition;
        currentBird.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 9f) * 6f);
        float flap = Mathf.Sin(Time.time * 22f) * (currentBirdKind == BirdKind.Low ? 14f : 30f);
        leftWing.localRotation = Quaternion.Euler(flap, 0f, 0f);
        rightWing.localRotation = Quaternion.Euler(-flap, 0f, 0f);

        if (currentBirdKind != BirdKind.Perching && previousDistance < birdCrossDistance && distanceMeters >= birdCrossDistance)
        {
            bool airborne = jumpTimer > .08f;
            bool ducking = Keyboard.current != null && (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed);
            bool avoided = currentBirdKind == BirdKind.High ? ducking : airborne;
            if (!avoided)
            {
                birdHit = true;
                leanAngle += Mathf.Lerp(16f, 23f, Mathf.Clamp01(stage / 10f));
                alertText = "새와 부딪혔습니다 · 균형을 회복하세요";
                alertUntil = Time.time + 1.8f;
                PlayEffect(warningClip);
            }
        }

        if (progress >= 1f)
        {
            if (currentBirdKind == BirdKind.Perching && !birdHit)
            {
                birdHit = true;
                perchTimer = 1.8f;
                currentBird.SetParent(polePivot, false);
                currentBird.localPosition = new Vector3(-1.8f, .15f, 0f);
                currentBird.localRotation = Quaternion.identity;
                leftWing.localRotation = Quaternion.Euler(21f, 0f, 0f);
                rightWing.localRotation = Quaternion.Euler(-21f, 0f, 0f);
                leanAngle -= 12f;
                alertText = "새가 균형봉에 앉았습니다! 반대쪽으로 보정하세요";
                alertUntil = Time.time + 2f;
                return;
            }
            Destroy(currentBird.gameObject);
            currentBird = null;
            birdHit = false;
            birdWarningShown = false;
            ScheduleNextBird();
        }
    }

    private float GetBirdFlightHeight(float progress)
    {
        if (currentBirdKind == BirdKind.High)
        {
            // Dip to head height only at the point where the bird crosses the rope.
            float distanceFromCrossing = Mathf.Abs(progress - .5f) * 2f;
            return WireHeight + Mathf.SmoothStep(1.90f, 2.90f, distanceFromCrossing);
        }
        return WireHeight + (currentBirdKind == BirdKind.Perching ? 1.8f : .24f);
    }

    private void ScheduleNextBird()
    {
        int nextBlock = Mathf.FloorToInt(nextBirdDistance / 100f) + 1;
        nextBirdDistance = nextBlock * 100f + (BirdFirst(nextBlock) ? 35f : 79f);
    }

    private void SelectBird(float stage)
    {
        currentBirdKind = stage >= 2f && UnityEngine.Random.value < .22f ? BirdKind.Perching :
            (UnityEngine.Random.value > .5f ? BirdKind.High : BirdKind.Low);
    }

    private void SpawnBird()
    {
        currentBird = new GameObject("Approaching bird").transform;
        currentBird.SetParent(transform, false);
        currentBird.localScale = Vector3.one * (currentBirdKind == BirdKind.Perching ? 1.65f : 2.2f);
        CreateLocalPrimitive(PrimitiveType.Sphere, "Bird body", Vector3.zero, new Vector3(.46f, .25f, .23f), birdMaterial, currentBird);
        CreateLocalPrimitive(PrimitiveType.Sphere, "Bird head", new Vector3(.22f, .07f, .02f), new Vector3(.16f, .16f, .15f), birdMaterial, currentBird);
        CreateLocalPrimitive(PrimitiveType.Cube, "Bird beak", new Vector3(.34f, .04f, .03f), new Vector3(.12f, .055f, .06f), flagMaterial, currentBird);
        CreateLocalPrimitive(PrimitiveType.Capsule, "Tail feathers", new Vector3(-.25f, .01f, 0f),
            new Vector3(.12f, .14f, .06f), birdMaterial, currentBird).localRotation = Quaternion.Euler(0f, 0f, 90f);
        leftWing = BuildBirdWing(-1f);
        rightWing = BuildBirdWing(1f);

        if (currentBirdKind == BirdKind.Perching)
        {
            alertText = "새가 균형봉으로 다가옵니다";
            alertUntil = Time.time + 1.8f;
        }
        else if (currentBirdKind == BirdKind.High)
        {
            alertText = "높은 새 접근 · Ctrl로 숙이세요";
            alertUntil = Time.time + 2.2f;
        }
        else
        {
            alertText = "낮은 새 접근 · Space로 점프하세요";
            alertUntil = Time.time + 2.2f;
        }
    }

    private Transform BuildBirdWing(float side)
    {
        Transform wing = new GameObject("Wing joint").transform;
        wing.SetParent(currentBird, false);
        wing.localPosition = new Vector3(0f, .05f, side * .07f);
        CreateLocalPrimitive(PrimitiveType.Capsule, "Wing feathers", new Vector3(-.06f, 0f, side * .20f),
            new Vector3(.30f, .22f, .068f), birdMaterial, wing).localRotation = Quaternion.Euler(90f, 0f, 0f);
        Material tips = currentBirdKind == BirdKind.High ? highBirdWingMaterial :
            currentBirdKind == BirdKind.Low ? lowBirdWingMaterial : birdWingMaterial;
        CreateLocalPrimitive(PrimitiveType.Capsule, "Coloured wing tips", new Vector3(-.12f, .012f, side * .35f),
            new Vector3(.18f, .12f, .06f), tips, wing).localRotation = Quaternion.Euler(90f, 0f, 0f);
        return wing;
    }

    private void UpdateAcrobatVisual(float dt, bool crouching)
    {
        if (acrobatRoot == null) return;
        float jumpProgress = Mathf.Clamp01(1f - jumpTimer / JumpDuration);
        float jumpHeight = 4.4f * jumpProgress * (1f - jumpProgress);
        float gait = distanceMeters / GaitCycleMeters;
        float step = gait * (2f * Mathf.PI);
        float flightBlend = jumpTimer > 0f ? Mathf.Pow(Mathf.Sin(Mathf.PI * jumpProgress), 2f) : 0f;
        float landing = Mathf.Sin(Mathf.PI * landingTimer / LandingDuration);
        if (dt > 0f)
        {
            bodyLean = Mathf.SmoothDamp(bodyLean, leanAngle, ref bodyLeanVelocity, .11f, Mathf.Infinity, dt);
            poseCrouch = Mathf.SmoothDamp(poseCrouch, crouching ? 1f : 0f, ref crouchVelocity, .16f, Mathf.Infinity, dt);
            float strideTarget = state == RunState.Playing ? 1f : 0f;
            strideWeight = Mathf.SmoothDamp(strideWeight, strideTarget, ref strideVelocity, .18f, Mathf.Infinity, dt);
            float poleTarget = bodyLean * .52f + Mathf.Sin(step) * 1.6f * strideWeight;
            poleLean = Mathf.SmoothDamp(poleLean, poleTarget, ref poleLeanVelocity, .19f, Mathf.Infinity, dt);
            float danger = Mathf.InverseLerp(BalanceLimit * .55f, BalanceLimit, Mathf.Abs(bodyLean));
            dangerPose = Mathf.SmoothDamp(dangerPose, danger, ref dangerPoseVelocity, .12f, Mathf.Infinity, dt);
        }

        float deflection = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LaunchEdge, LaunchEdge + 2f, distanceMeters))
            * (.075f + .035f * Mathf.Cos(step * 2f)) * (1f - flightBlend);
        acrobatRoot.position = new Vector3(0f, WireHeight + jumpHeight - deflection, distanceMeters);
        float supportBlend = strideWeight * (1f - flightBlend);
        float hipBob = -Mathf.Cos(step * 2f) * .024f * supportBlend;
        float hipSway = Mathf.Sin(step) * .034f * supportBlend;
        Quaternion torsoPose = Quaternion.Euler(2f + poseCrouch * 19f + landing * 8f,
            Mathf.Sin(step) * 3.2f * supportBlend, -bodyLean * (1f + .20f * dangerPose));
        Vector3 hipAtRest = new Vector3(0f, .82f, 0f);
        Vector3 hip = hipAtRest + new Vector3(hipSway + leanAngle * .0038f,
            hipBob - poseCrouch * .19f - landing * .13f, -.08f * poseCrouch);
        acrobatVisual.localRotation = torsoPose;
        acrobatVisual.localPosition = hip - torsoPose * hipAtRest;
        head.localRotation = Quaternion.Euler(-poseCrouch * 11f - landing * 4f, -Mathf.Sin(step) * 2f * supportBlend, bodyLean * .45f);

        PoseLeg(leftLeg, gait, hip, torsoPose, flightBlend);
        PoseLeg(rightLeg, gait + .5f, hip, torsoPose, flightBlend);
        polePivot.localPosition = new Vector3(0f, 1.23f + .091f * dangerPose, .19f);
        polePivot.localRotation = Quaternion.Euler(0f, 0f, poleLean * 1.55f + bodyLean * .35f * dangerPose);
        if (poleSignalMaterial != null)
            poleSignalMaterial.SetColor("_EmissionColor", new Color(1f, .33f, .055f) * Mathf.Lerp(.26f, 1.34f, dangerPose));
        PoseArm(leftSleeve, new Vector3(-.18f, 1.23f, 0f), leftHand);
        PoseArm(rightSleeve, new Vector3(.18f, 1.23f, 0f), rightHand);

        if (wire != null)
        {
            wire.SetPosition(0, new Vector3(0f, WireHeight, Mathf.Max(LineAnchor, distanceMeters - 22f)));
            for (int i = 0; i < 59; i++)
            {
                float offset = (i - 5) * .65f;
                float dip = deflection * Mathf.Exp(-offset * offset * .75f);
                wire.SetPosition(i + 1, new Vector3(0f, WireHeight - dip + CableWave(distanceMeters + offset), distanceMeters + offset));
            }
            wire.SetPosition(60, new Vector3(0f, WireHeight, distanceMeters + 125f));
        }
        if (state == RunState.Playing) AnimateStreetAndScarf(dt);
    }

    private void BuildStreetDetails()
    {
        morningBus = new GameObject("Morning city bus").transform;
        morningBus.SetParent(transform, false);
        CreateLocalPrimitive(PrimitiveType.Cube, "Painted chassis", Vector3.up * 1.24f,
            new Vector3(2.4f, 1.85f, 9.2f), flagMaterial, morningBus);
        CreateLocalPrimitive(PrimitiveType.Cube, "Panoramic glazing", Vector3.up * 2.18f,
            new Vector3(2.38f, .84f, 9.1f), windowMaterial, morningBus);
        CreateLocalPrimitive(PrimitiveType.Cube, "Bus roof", Vector3.up * 2.69f,
            new Vector3(2.42f, .19f, 9.22f), poleMaterial, morningBus);

        morningBus.name="Last elevated train";
        for(int car=1;car<=2;car++)
        {
            Vector3 pos=Vector3.forward*car*9.65f;
            CreateLocalPrimitive(PrimitiveType.Cube,"Passenger coach",pos+Vector3.up*1.4f,new Vector3(2.4f,2.2f,9.2f),flagMaterial,morningBus);
            CreateLocalPrimitive(PrimitiveType.Cube,"Lit passenger windows",pos+Vector3.up*2.02f,new Vector3(2.42f,.65f,8.9f),litWindowMaterial,morningBus);
            CreateLocalPrimitive(PrimitiveType.Cube,"Coach roof",pos+Vector3.up*2.63f,new Vector3(2.45f,.2f,9.2f),poleMaterial,morningBus);
        }
        recordSign = new GameObject("Personal best course marker").transform;
        recordSign.SetParent(transform, false);
        CreateLocalPrimitive(PrimitiveType.Cube, "Brass rim", Vector3.zero,
            new Vector3(1.62f, .66f, .12f), flagMaterial, recordSign);
        CreateLocalPrimitive(PrimitiveType.Cube, "Enamel face", Vector3.back * .073f,
            new Vector3(1.54f, .58f, .034f), trimMaterial, recordSign);
        CreateLocalPrimitive(PrimitiveType.Cube, "Facade bracket", new Vector3(-9f, -.25f, .09f),
            new Vector3(18f, .10f, .10f), wireMaterial, recordSign);
        var lettering = new GameObject("Engraved distance");
        lettering.transform.SetParent(recordSign, false);
        lettering.transform.localPosition = Vector3.back * .10f;
        recordLettering = lettering.AddComponent<TextMesh>();
        recordLettering.anchor = TextAnchor.MiddleCenter;
        recordLettering.fontSize = 64;
        recordLettering.characterSize = .065f;
        var font = Resources.Load<Font>("HighlineUI/BarlowCondensed-ExtraBold");
        if (font != null)
        {
            recordLettering.font = font;
            lettering.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }
    }

    private void AnimateStreetAndScarf(float dt)
    {
        float flutter = Mathf.Sin(Time.time * 4.6f) + .35f * Mathf.Sin(Time.time * 8.2f);
        scarfTail.localRotation = Quaternion.Euler(18f + flutter * 7f, 0f, windDirection * (9f + windStrength * 5f) + flutter * 5f);
        if (morningBus.gameObject.activeSelf)
        {
            morningBus.position += Vector3.back * (4.3f * dt);
            if (morningBus.position.z < 40f && state != RunState.Playing)
                morningBus.position += Vector3.forward * 100f;
            if (distanceMeters > 110f) morningBus.gameObject.SetActive(false);
        }
        float ahead = recordTarget - distanceMeters;
        bool visible = state == RunState.Playing && recordTarget > 0f && ahead < 70f && ahead > -8f;
        if (recordSign.gameObject.activeSelf != visible) recordSign.gameObject.SetActive(visible);
        if (!visible) return;
        recordGlow = ahead <= 0f ? Mathf.MoveTowards(recordGlow, 1f, dt * 2.2f) : 0f;
        recordLettering.color = Color.Lerp(UiAmber, Color.white, Mathf.Sin(recordGlow * Mathf.PI));
    }

    private void PoseLeg(Leg leg, float gait, Vector3 hip, Quaternion torsoPose, float flightBlend)
    {
        float phase = Mathf.Repeat(gait, 1f);
        float swing = Mathf.InverseLerp(StanceFraction, 1f, phase);
        float swingTravel = swing * swing * swing * (10f + swing * (-15f + swing * 6f));
        // During stance this exactly cancels forward motion, keeping the shoe on the rope.
        float alongRope = GaitCycleMeters * (StanceFraction * .5f - phase + swingTravel);
        float shoeLift = Mathf.Sin(swing * Mathf.PI);
        shoeLift *= shoeLift;

        Vector3 standing = new Vector3(leg.Side * .034f, .065f, -leg.Side * .16f);
        Vector3 walking = new Vector3(leg.Side * .034f, .065f + shoeLift * .21f, alongRope);
        Vector3 tucked = new Vector3(leg.Side * .10f, .38f, .13f - leg.Side * .12f);
        Vector3 ankle = Vector3.Lerp(Vector3.Lerp(standing, walking, strideWeight), tucked, flightBlend);
        float searchingStep = dangerPose * shoeLift * strideWeight * (1f - flightBlend);
        ankle.x += Mathf.Sign(bodyLean) * .16f * searchingStep;
        ankle.y += .064f * searchingStep;

        Vector3 legHip = hip + torsoPose * new Vector3(leg.Side * .12f, 0f, 0f);
        Vector3 toAnkle = ankle - legHip;
        float reach = Mathf.Clamp(toAnkle.magnitude, .05f, 2f * LegSegmentLength - .008f);
        Vector3 axis = toAnkle.normalized;
        Vector3 bend = (Vector3.forward - Vector3.Dot(Vector3.forward, axis) * axis).normalized;
        float kneeOffset = Mathf.Sqrt(LegSegmentLength * LegSegmentLength - reach * reach * .25f);
        Vector3 knee = legHip + axis * (reach * .5f) + bend * kneeOffset;
        ankle = legHip + axis * reach;
        PoseAcrobatLimb(leg.Fabric, legHip, knee, ankle, Vector3.right);

        float toePitch = Mathf.Sin(swing * Mathf.PI * 2f) * shoeLift * 22f * strideWeight;
        Quaternion shoePose = Quaternion.Euler(toePitch * (1f - flightBlend) + 12f * flightBlend, 0f, 0f);
        leg.Shoe.localPosition = ankle;
        leg.Shoe.localRotation = shoePose;
    }

    private void PoseArm(AcrobatLimb sleeve, Vector3 shoulder, Transform hand)
    {
        Vector3 handPosition = polePivot.localPosition + polePivot.localRotation * hand.localPosition;
        Vector3 reach = handPosition - shoulder;
        Vector3 axis = reach.normalized;
        Vector3 elbowDirection = (Vector3.down - Vector3.Dot(Vector3.down, axis) * axis).normalized;
        float bend = Mathf.Sqrt(Mathf.Max(0f, .255f * .255f - reach.sqrMagnitude * .25f));
        Vector3 elbow = shoulder + reach * .5f + elbowDirection * bend;
        PoseAcrobatLimb(sleeve, shoulder, elbow, handPosition, Vector3.forward);
    }

    private void UpdateCityChunks()
    {
        float furthestGenerated = GetCityChunkCenter(nextChunkIndex - 1);
        while (furthestGenerated < distanceMeters + 230f)
        {
            BuildCityChunk(nextChunkIndex++);
            furthestGenerated = GetCityChunkCenter(nextChunkIndex - 1);
        }

        for (int i = cityChunks.Count - 1; i >= 0; i--)
        {
            Transform chunk = cityChunks[i];
            if (chunk == null) { cityChunks.RemoveAt(i); continue; }
            if (chunk.position.z < distanceMeters - 65f)
            {
                RemoveChunk(chunk);
                cityChunks.RemoveAt(i);
            }
        }
    }

    private void LateUpdate()
    {
        if (state == RunState.Paused) return;
        UpdateCamera();
        UpdateCourseSignals(Time.deltaTime);
        if (raining || (rain != null && rain.IsAlive(false))) PositionRain();
    }

    private void UpdateCamera(bool snap = false)
    {
        if (gameCamera == null || acrobatRoot == null) return;
        bool menu = state == RunState.Title || state == RunState.Controls || state == RunState.Settings;
        Vector3 targetPosition = new Vector3(menu ? -3.1f : 0f, WireHeight + 3.25f, acrobatRoot.position.z - 7.4f);
        float blend = 1f - Mathf.Exp(-Time.deltaTime * 4.5f);
        float cameraX = snap ? targetPosition.x : Mathf.Lerp(gameCamera.transform.position.x, targetPosition.x, blend);
        gameCamera.transform.position = new Vector3(cameraX, targetPosition.y, targetPosition.z);
        Vector3 lookAt = new Vector3(menu ? -3.9f : 0f, WireHeight - .4f, acrobatRoot.position.z + 8f);
        Quaternion targetRotation = Quaternion.LookRotation(lookAt - targetPosition, Vector3.up);
        gameCamera.transform.rotation = snap ? targetRotation :
            Quaternion.Slerp(gameCamera.transform.rotation, targetRotation, blend);
    }

    private void UpdateWorldPresentation()
    {
        float cycle = (distanceMeters % DayCycleMeters) / DayCycleMeters;
        if (course == Course.City) cycle = Mathf.Repeat(cycle + .74f, 1f);
        Color dawn = new Color(.66f, .43f, .36f);
        Color day = new Color(.42f, .64f, .78f);
        Color dusk = new Color(.73f, .37f, .29f);
        Color night = new Color(.045f, .075f, .13f);
        Color sky;
        float sunIntensity;
        if (cycle < .22f) { sky = Color.Lerp(dawn, day, cycle / .22f); timeOfDay = "아침"; sunIntensity = Mathf.Lerp(.7f, 1.25f, cycle / .22f); }
        else if (cycle < .48f) { sky = Color.Lerp(day, new Color(.52f, .70f, .80f), (cycle - .22f) / .26f); timeOfDay = "낮"; sunIntensity = 1.25f; }
        else if (cycle < .66f) { sky = Color.Lerp(new Color(.52f, .70f, .80f), dusk, (cycle - .48f) / .18f); timeOfDay = "저녁"; sunIntensity = Mathf.Lerp(1.25f, .55f, (cycle - .48f) / .18f); }
        else if (cycle < .88f) { sky = Color.Lerp(dusk, night, (cycle - .66f) / .22f); timeOfDay = "밤"; sunIntensity = Mathf.Lerp(.55f, .22f, (cycle - .66f) / .22f); }
        else { sky = Color.Lerp(night, dawn, (cycle - .88f) / .12f); timeOfDay = "새벽"; sunIntensity = Mathf.Lerp(.22f, .7f, (cycle - .88f) / .12f); }
        if (gameCamera != null) gameCamera.backgroundColor = sky;
        if (sun != null)
        {
            sun.color = Color.Lerp(new Color(.62f, .72f, .92f), new Color(1f, .78f, .59f), Mathf.Clamp01((sunIntensity - .2f) / 1.1f));
        }
        UpdateAtmosphere(sky, sunIntensity, cycle, Time.deltaTime);
        if (InOrbit)
        {
            RenderSettings.fogDensity=.0008f;
            RenderSettings.fogColor=new Color(.028f,.043f,.09f);
            sun.intensity=1.38f;
            sun.color=new Color(.84f,.91f,1f);
            timeOfDay="저궤도";
        }
        else if(course==Course.Canyon)
        {
            RenderSettings.fogColor=Color.Lerp(RenderSettings.fogColor,new Color(.54f,.73f,.75f),.55f);
            RenderSettings.fogDensity=Mathf.Lerp(.005f,.012f,weatherCover);
        }
        wireMaterial.SetFloat("_Smoothness", Mathf.Lerp(.42f,.95f,weatherCover));
        int newDistrict = Mathf.FloorToInt(distanceMeters / DistrictMeters);
        if (newDistrict != districtIndex)
        {
            districtIndex = newDistrict;
            if (state == RunState.Playing)
            {
                districtBannerUntil = balanceTime + 3.2f;
            }
        }
    }

    private string GetDistrictName(int index)
    {
        if(InOrbit) return "궤도 정거장";
        if(course==Course.Canyon) return "운해 협곡";
        string[] names = { "중앙 업무 지구", "고층 공사 구역", "주거 타워 지구", "강변 고층 지구" };
        return names[index % names.Length];
    }

    private void UpdateAudio()
    {
        MixScore();
        if (effectAudio != null) effectAudio.mute = !ambienceEnabled;
        if (courseAudio != null) courseAudio.volume = ambienceEnabled ? .48f : 0f;
        if (windAudio != null) windAudio.volume = ambienceEnabled && !InOrbit ? Mathf.Lerp(.22f, .48f, Mathf.Clamp01(windStrength / 9f)) : 0f;
        if (rainAudio != null && !ambienceEnabled) rainAudio.volume = 0f;
    }

    private void PlayEffect(AudioClip clip)
    {
        if (ambienceEnabled && effectAudio != null && clip != null) effectAudio.PlayOneShot(clip);
    }

    private void Fall(string reason = "추락")
    {
        if (state != RunState.Playing) return;
        fallReason = reason;
        fallSide = Mathf.Sign(leanAngle);
        fallOrigin = acrobatRoot.position;
        fallPoleAngle = polePivot.localEulerAngles.z;
        fallElapsed = 0f;
        newRecord = distanceMeters > bestMeters;
        if (newRecord)
        {
            bestMeters = distanceMeters;
            PlayerPrefs.SetFloat(RecordKey, bestMeters);
            PlayerPrefs.Save();
        }
        state = RunState.Fallen;
        alertText = "";
        if (rainAudio != null) rainAudio.Stop();
    }

    private void OnGUI()
    {
        if (Screen.width < 1 || Screen.height < 1) return;
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        if (titleStyle == null || !Mathf.Approximately(interfaceScale, scale))
        {
            interfaceScale = scale;
            SetupInterfaceStyles();
        }
        float width = Screen.width / scale;
        float height = Screen.height / scale;

        if (state == RunState.Title) DrawTitle(width, height);
        else if (state == RunState.Controls) DrawControls(width, height);
        else if (state == RunState.Settings) DrawSettings(width, height);
        else if (state == RunState.Playing)
        {
            DrawHud(width);
            DrawBirdCue(width, height);
            DrawDistrictBanner(width, height);
            DrawBalanceCoach(width, height);
            if (showLaunchTitle && distanceMeters < 6f)
            {
                Color previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 1f - Mathf.SmoothStep(0f, 1f, distanceMeters / 6f));
                DrawLabel(new Rect(Mathf.Min(width * .062f, 112f) - 3f, (height - 540f) * .5f + 20f, 610f, 146f), "HIGHLINE", wordmarkStyle);
                GUI.color = previous;
            }
        }
        else if (state == RunState.Paused) DrawPause(width, height);
        else if (state == RunState.Fallen && fallElapsed >= FallAnimationSeconds) DrawResults(width, height);
    }

    private void DrawTitle(float width, float height)
    {
        GUI.DrawTexture(PixelRect(new Rect(0f, 0f, width * .73f, height)), titleScrim);
        float left = Mathf.Min(width * .062f, 112f);
        float top = (height - 540f) * .5f;
        FillRect(new Rect(left, top + 12f, 38f, 3f), UiAmber);
        FillRect(new Rect(left + 38f, top + 13f, 301f, 1f), UiKeyline);
        DrawLabel(new Rect(left - 3f, top + 20f, 610f, 146f), "HIGHLINE", wordmarkStyle);
        DrawLabel(new Rect(left + 1f, top + 159f, 335f, 26f), Walkers[(int)course], titleDetailStyle);

        if(DrawButton(new Rect(left,top+200f,54f,40f),"‹",buttonStyle)) ChangeCourse(-1);
        DrawLabel(new Rect(left+49f,top+200f,242f,40f),CourseNames[(int)course],subtitleStyle);
        if(DrawButton(new Rect(left+286f,top+200f,54f,40f),"›",buttonStyle)) ChangeCourse(1);
        var record = new Rect(left, top + 260f, 340f, 68f);
        DrawInstrumentPanel(record, UiTeal);
        DrawLabel(new Rect(left + 16f, top + 273f, 105f, 40f), "최고 기록", captionStyle);
        FillRect(new Rect(left + 114f, top + 275f, 1f, 37f), UiKeyline);
        DrawLabel(new Rect(left + 129f, top + 264f, 195f, 55f), Mathf.FloorToInt(bestMeters) + " m", distanceStyle);

        if (DrawTitleButton(new Rect(left, top + 353f, 340f, 54f), "줄타기 시작", true)) StartRun();
        if (DrawTitleButton(new Rect(left, top + 419f, 340f, 47f), "조작 방법", false)) state = RunState.Controls;
        if (DrawTitleButton(new Rect(left, top + 477f, 164f, 47f), "설정", false)) state = RunState.Settings;
        if (DrawTitleButton(new Rect(left + 176f, top + 477f, 164f, 47f), "종료", false)) Application.Quit();
    }

    private void DrawControls(float width, float height)
    {
        DrawPanel(new Rect(width * .31f, height * .19f, width * .38f, height * .62f));
        DrawLabel(new Rect(width * .34f, height * .23f, width * .32f, 58f), "조작 방법", titleStyle);
        DrawLabel(new Rect(width * .37f, height * .36f, width * .26f, 190f),
            "자동 전진 · 멀리 갈수록 빨라집니다\n왼쪽으로 기울면 → · 오른쪽으로 기울면 ←\n반대 방향키로 되돌리고 중심 직전에 떼세요\nSpace  점프 · Ctrl  숙이기\nEsc  일시정지", subtitleStyle);
        if (DrawButton(new Rect(width * .40f, height * .68f, width * .20f, 46f), "돌아가기", buttonStyle)) state = RunState.Title;
    }

    private void DrawSettings(float width, float height)
    {
        DrawPanel(new Rect(width * .34f, height * .25f, width * .32f, height * .50f));
        DrawLabel(new Rect(width * .36f, height * .29f, width * .28f, 58f), "설정", titleStyle);
        if (DrawButton(new Rect(width * .38f, height * .41f, width * .24f, 45f),
            musicEnabled ? "배경음악   켜짐" : "배경음악   꺼짐", buttonStyle))
        {
            musicEnabled = !musicEnabled;
            PlayerPrefs.SetInt("HIGHLINE_Music", musicEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }
        if (DrawButton(new Rect(width * .38f, height * .51f, width * .24f, 45f),
            ambienceEnabled ? "환경음 · 효과음   켜짐" : "환경음 · 효과음   꺼짐", buttonStyle))
        {
            ambienceEnabled = !ambienceEnabled;
            PlayerPrefs.SetInt("HIGHLINE_Ambience", ambienceEnabled ? 1 : 0);
            PlayerPrefs.Save();
            if (rainAudio != null && !ambienceEnabled) rainAudio.Stop();
            if (windAudio != null && ambienceEnabled && !windAudio.isPlaying) windAudio.Play();
        }
        if (DrawButton(new Rect(width * .40f, height * .61f, width * .20f, 46f), "돌아가기", buttonStyle)) state = RunState.Title;
    }

    private void DrawHud(float width)
    {
        DrawDistanceInstrument();
        DrawBalanceInstrument(width);
        DrawWeatherInstrument(width);
        if (!string.IsNullOrEmpty(alertText) && Time.time < alertUntil)
        {
            var warning = new Rect(width * .28f, 145f, width * .44f, 40f);
            DrawInstrumentPanel(warning, UiAmber);
            DrawLabel(warning, alertText, alertStyle);
        }
    }

    private void DrawBirdCue(float width, float height)
    {
        if (currentBird == null || gameCamera == null || birdHit || distanceMeters >= birdCrossDistance)
            return;

        Vector3 projected = gameCamera.WorldToViewportPoint(currentBird.position + Vector3.up * .30f);
        if (projected.z <= 0f) return;

        const float cueWidth = 210f;
        float rawX = projected.x * width;
        float x = Mathf.Clamp(rawX, cueWidth * .5f + 12f, width - cueWidth * .5f - 12f);
        bool low = currentBirdKind == BirdKind.Low;
        float y = Mathf.Clamp((1f - projected.y) * height + (low ? 31f : -46f), 195f, height - 54f);
        string action = currentBirdKind == BirdKind.High ? "높은 새 · Ctrl 숙이기" :
            low ? "낮은 새 · Space 점프" : "새 · 균형봉 접근";
        if (rawX < 0f) action = "←  " + action;
        if (rawX > width) action += "  →";
        var rect = new Rect(x - cueWidth * .5f, y, cueWidth, 30f);
        DrawPanel(rect);
        Color accent = currentBirdKind == BirdKind.High ? new Color(.42f, .88f, 1f) :
            low ? new Color(1f, .65f, .23f) : new Color(.93f, .81f, .60f);
        FillRect(new Rect(rect.x, rect.y, 3f, rect.height), accent);
        DrawLabel(rect, action, subtitleStyle);
    }

    private void DrawPause(float width, float height)
    {
        DrawPanel(new Rect(width * .36f, height * .27f, width * .28f, height * .45f));
        DrawLabel(new Rect(width * .38f, height * .32f, width * .24f, 60f), "일시정지", titleStyle);
        if (DrawButton(new Rect(width * .40f, height * .46f, width * .20f, 48f), "계속하기", buttonStyle)) state = RunState.Playing;
        if (DrawButton(new Rect(width * .40f, height * .56f, width * .20f, 48f), "처음으로", buttonStyle)) ResetRun(false);
    }

    private void DrawResults(float width, float height)
    {
        FillRect(new Rect(0f, 0f, width, height), new Color(.021f, .032f, .05f, .45f));
        DrawPanel(new Rect(width * .34f, height * .20f, width * .32f, height * .61f));
        FillRect(new Rect(width * .34f, height * .20f, width * .32f, 3f), new Color(.98f, .70f, .38f));
        DrawLabel(new Rect(width * .36f, height * .25f, width * .28f, 58f), fallReason, titleStyle);
        DrawLabel(new Rect(width * .36f, height * .36f, width * .28f, 56f), Mathf.FloorToInt(distanceMeters) + " m", largeNumberStyle);
        DrawLabel(new Rect(width * .37f, height * .45f, width * .26f, 30f), newRecord ? "새로운 최고 기록!" : "최고 기록  " + Mathf.FloorToInt(bestMeters) + " m", subtitleStyle);
        if (DrawButton(new Rect(width * .40f, height * .55f, width * .20f, 50f), "다시 도전", primaryButtonStyle)) StartRun();
        if (DrawButton(new Rect(width * .40f, height * .65f, width * .20f, 44f), "시작 화면", buttonStyle)) ResetRun(false);
    }

    private void DrawPanel(Rect rect)
    {
        Color old = GUI.color;
        GUI.color = Color.white;
        GUI.DrawTexture(PixelRect(rect), panelTexture);
        GUI.color = old;
    }

    private void FillRect(Rect rect, Color color)
    {
        Color previousColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(PixelRect(rect), Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    private void OnDestroy()
    {
        DisposeWorlds();
        DisposePresentation();
        DisposeAcrobatModel();
        DisposeCourseArt();
        if (panelTexture != null) Destroy(panelTexture);
        if (titleScrim != null) Destroy(titleScrim);
        if (primaryButtonTexture != null) Destroy(primaryButtonTexture);
        if (primaryHoverTexture != null) Destroy(primaryHoverTexture);
        if (secondaryButtonTexture != null) Destroy(secondaryButtonTexture);
        if (secondaryHoverTexture != null) Destroy(secondaryHoverTexture);
        if (windClip != null) Destroy(windClip);
        if (rainClip != null) Destroy(rainClip);
        if (warningClip != null) Destroy(warningClip);
        if (catchClip != null) Destroy(catchClip);
        if (rainMaterial != null) Destroy(rainMaterial);
        if (highBirdWingMaterial != null) Destroy(highBirdWingMaterial);
        if (lowBirdWingMaterial != null) Destroy(lowBirdWingMaterial);
        if (towerWindows != null)
            foreach (Mesh mesh in towerWindows)
                if (mesh != null) Destroy(mesh);
    }
}
