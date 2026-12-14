using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class HighlineGame
{
    private const float LaunchEdge = 3.2f;
    private const float LineAnchor = -3.8f;
    private const int WindStreakCount = 16;
    private const int FlagPanels = 12;
    private readonly List<Transform> courseFlags = new List<Transform>();
    private readonly List<LineRenderer> windStreaks = new List<LineRenderer>();
    private Transform launchRoof;
    private Material courseFlagMaterial;
    private Material windStreakMaterial;
    private Material poleSignalMaterial;
    private Mesh courseFlagMesh;
    private float visibleWind;
    private float visualWindClock;
    private float flagYaw;

    private void BuildCourseArt()
    {
        Shader flagShader = Resources.Load<Shader>("HighlineArt/HighlineWindFlag");
        if (flagShader != null && flagShader.isSupported)
            courseFlagMaterial = new Material(flagShader) { name = "Highline wind cloth" };
        poleSignalMaterial = MakeMaterial("Reflective balance pole tips", new Color(.93f, .62f, .29f), .12f);
        poleSignalMaterial.EnableKeyword("_EMISSION");
        poleSignalMaterial.SetColor("_EmissionColor", new Color(.26f, .11f, .022f));
        courseFlagMesh = CreateCourseFlagMesh();
        BuildLaunchRoof();
        BuildWindStreaks();
    }

    private void BuildLaunchRoof()
    {
        launchRoof = new GameObject("Launch rooftop").transform;
        launchRoof.SetParent(transform, false);
        const float deckHeight = WireHeight - .09f;
        const float deckLength = 22f;
        float deckCenter = LaunchEdge - deckLength * .5f;
        float buildingHeight = deckHeight - StreetHeight - .35f;
        Vector3 dimensions = new Vector3(14.8f, buildingHeight, deckLength);
        Vector3 center = new Vector3(0f, StreetHeight + buildingHeight * .5f, deckCenter);
        CreateLocalPrimitive(PrimitiveType.Cube, "Launch tower structure", center, dimensions, districtMaterials[0], launchRoof);
        Transform facade = new GameObject("Launch tower windows").transform;
        facade.SetParent(launchRoof, false);
        facade.localPosition = center;
        facade.localScale = dimensions;
        facade.gameObject.AddComponent<MeshFilter>().sharedMesh = towerWindows[1];
        MeshRenderer glass = facade.gameObject.AddComponent<MeshRenderer>();
        glass.sharedMaterials = new[] { windowMaterial, litWindowMaterial };
        glass.shadowCastingMode = ShadowCastingMode.Off;

        CreateLocalPrimitive(PrimitiveType.Cube, "Rooftop paving", new Vector3(0f, deckHeight - .19f, deckCenter),
            new Vector3(15f, .38f, deckLength), buildingMaterial, launchRoof);
        CreateLocalPrimitive(PrimitiveType.Cube, "Outer roof lip", new Vector3(0f, deckHeight - .16f, LaunchEdge),
            new Vector3(15.24f, .31f, .17f), trimMaterial, launchRoof);
        for (int row = 0; row < 8; row++)
        {
            float z = LaunchEdge - 1.4f - row * 2.7f;
            CreateLocalPrimitive(PrimitiveType.Cube, "Concrete expansion joint", new Vector3(0f, deckHeight + .003f, z),
                new Vector3(14.6f, .009f, .025f), trimMaterial, launchRoof);
        }

        for (int side = -1; side <= 1; side += 2)
        {
            float gutter = side * 7.07f;
            BuildCityBeam(launchRoof, "Side guardrail",
                new Vector3(gutter, deckHeight + 1.01f, -17.9f), new Vector3(gutter, deckHeight + 1.01f, LaunchEdge - .16f), .082f, trimMaterial);
            BuildCityBeam(launchRoof, "Edge rail beside launch opening",
                new Vector3(side * 1.26f, deckHeight + 1.01f, LaunchEdge - .16f),
                new Vector3(gutter, deckHeight + 1.01f, LaunchEdge - .16f), .082f, trimMaterial);
            for (int post = 0; post < 6; post++)
            {
                CreateLocalPrimitive(PrimitiveType.Cube, "Guardrail post",
                    new Vector3(gutter, deckHeight + .51f, LaunchEdge - .16f - post * 4.16f),
                    new Vector3(.095f, 1.02f, .095f), trimMaterial, launchRoof);
            }
            CreateLocalPrimitive(PrimitiveType.Cube, "Launch gate bollard",
                new Vector3(side * 1.26f, deckHeight + .53f, LaunchEdge - .16f),
                new Vector3(.19f, 1.06f, .19f), trimMaterial, launchRoof);
            CreateLocalPrimitive(PrimitiveType.Sphere, "Launch gate marker",
                new Vector3(side * 1.26f, deckHeight + 1.08f, LaunchEdge - .16f),
                new Vector3(.22f, .18f, .22f), streetLampMaterial, launchRoof);
            InstallWindFlag(launchRoof, new Vector3(side * 4.8f, deckHeight, LaunchEdge - .9f), 2.5f);
        }

        CreateLocalPrimitive(PrimitiveType.Cube, "Rope anchor mounting plate",
            new Vector3(0f, deckHeight + .018f, LineAnchor), new Vector3(1.1f, .07f, .81f), trimMaterial, launchRoof);
        for (int side = -1; side <= 1; side += 2)
        for (int end = -1; end <= 1; end += 2)
            CreateLocalPrimitive(PrimitiveType.Cylinder, "Anchor bolt",
                new Vector3(side * .43f, deckHeight + .07f, LineAnchor + end * .28f),
                new Vector3(.085f, .044f, .085f), wireMaterial, launchRoof);
        Transform eye = CreateLocalPrimitive(PrimitiveType.Cylinder, "Line anchor steel eye",
            new Vector3(0f, WireHeight - .025f, LineAnchor + .27f), new Vector3(.16f, .095f, .16f), wireMaterial, launchRoof);
        eye.localRotation = Quaternion.Euler(90f, 0f, 0f);
        CreateLocalPrimitive(PrimitiveType.Cube, "Rooftop access housing", new Vector3(-4.3f, deckHeight + 1.4f, -9.7f),
            new Vector3(3.0f, 2.8f, 4.5f), buildingMaterial, launchRoof);
        CreateLocalPrimitive(PrimitiveType.Cube, "Roof access door", new Vector3(-4.3f, deckHeight + 1.09f, -7.44f),
            new Vector3(1.06f, 2.18f, .045f), trimMaterial, launchRoof);
    }

    private void BuildTowerWindStation(Transform chunk, Vector3 towerBase, Vector3 towerSize, int side)
    {
        if (Mathf.Abs(towerBase.x) > 45f) return;
        if (towerBase.y + towerSize.y < WireHeight + .4f) return;
        float edge = towerBase.x - side * towerSize.x * .5f;
        float z = towerBase.z - towerSize.z * .30f;
        Vector3 wall = new Vector3(edge, WireHeight + .15f, z);
        Vector3 platform = wall - Vector3.right * side * 1.35f;
        BuildCityBeam(chunk, "Wind station bracket", wall, platform, .16f, trimMaterial);
        BuildCityBeam(chunk, "Wind station brace", wall - Vector3.up * .73f, platform, .085f, trimMaterial);
        float positionAlongRoute = chunk.position.z + z;
        bool openingStretch = positionAlongRoute > 12f && positionAlongRoute < 100f;
        InstallWindFlag(chunk, platform, openingStretch ? 2.35f : 1.65f);
        if (!openingStretch) return;

        Vector3 terrace = wall + new Vector3(-side * .76f, -.74f, 0f);
        CreateLocalPrimitive(PrimitiveType.Cube, "Opening stretch maintenance terrace", terrace,
            new Vector3(1.65f, .24f, 4.6f), trimMaterial, chunk);
        CreateLocalPrimitive(PrimitiveType.Cube, "Terrace light strip", terrace + new Vector3(-side * .84f, .025f, 0f),
            new Vector3(.095f, .13f, 4.0f), streetLampMaterial, chunk);
    }

    private void InstallWindFlag(Transform parent, Vector3 foot, float height)
    {
        CreateLocalPrimitive(PrimitiveType.Cylinder, "Anemometer flag pole", foot + Vector3.up * (height * .5f),
            new Vector3(.054f, height * .5f, .054f), wireMaterial, parent);
        Transform flag = new GameObject("Wind direction flag").transform;
        flag.SetParent(parent, false);
        flag.localPosition = foot + Vector3.up * (height - .10f);
        flag.localRotation = Quaternion.Euler(0f, flagYaw, 0f);
        flag.gameObject.AddComponent<MeshFilter>().sharedMesh = courseFlagMesh;
        MeshRenderer renderer = flag.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = courseFlagMaterial != null ? courseFlagMaterial : flagMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        courseFlags.Add(flag);
    }

    private static Mesh CreateCourseFlagMesh()
    {
        var points = new Vector3[(FlagPanels + 1) * 2];
        var uv = new Vector2[points.Length];
        var triangles = new int[FlagPanels * 6];
        for (int i = 0; i <= FlagPanels; i++)
        {
            float t = (float)i / FlagPanels;
            int v = i * 2;
            points[v] = new Vector3(t * 1.47f, -.04f - t * .14f, 0f);
            points[v + 1] = new Vector3(t * 1.47f, -.61f + t * .30f, 0f);
            uv[v] = new Vector2(t, 1f);
            uv[v + 1] = new Vector2(t, 0f);
            if (i == FlagPanels) continue;
            int j = i * 6;
            triangles[j] = v;
            triangles[j + 1] = v + 1;
            triangles[j + 2] = v + 2;
            triangles[j + 3] = v + 1;
            triangles[j + 4] = v + 3;
            triangles[j + 5] = v + 2;
        }
        var mesh = new Mesh { name = "Tapered wind pennant", vertices = points, uv = uv, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.bounds = new Bounds(new Vector3(.72f, -.42f, 0f), new Vector3(2f, 1.4f, .75f));
        return mesh;
    }

    private void BuildWindStreaks()
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) return;
        windStreakMaterial = new Material(shader) { name = "Highline visible gust streaks" };
        for (int i = 0; i < WindStreakCount; i++)
        {
            var streak = new GameObject("Gust trail").AddComponent<LineRenderer>();
            streak.transform.SetParent(transform, false);
            streak.sharedMaterial = windStreakMaterial;
            streak.shadowCastingMode = ShadowCastingMode.Off;
            streak.useWorldSpace = true;
            streak.positionCount = 3;
            streak.startWidth = .006f;
            streak.endWidth = .025f;
            streak.enabled = false;
            windStreaks.Add(streak);
        }
    }

    private void UpdateCourseSignals(float dt)
    {
        AnimateCourseSignals(dt);
        if (courseFlagMesh == null) return;
        bool running = state == RunState.Playing;
        bool warning = running && gustWarningTimer > 0f;
        bool blowing = running && gustActive;
        float targetWind = blowing ? 1f : warning ? .66f : .14f;
        visibleWind = Mathf.MoveTowards(visibleWind, targetWind, dt * 3.5f);
        visualWindClock += dt;
        flagYaw = Mathf.MoveTowardsAngle(flagYaw, windDirection < 0 ? 180f : 0f,
            (warning || blowing ? 630f : 120f) * dt);
        if (courseFlagMaterial != null)
        {
            courseFlagMaterial.SetFloat("_Wind", visibleWind);
            courseFlagMaterial.SetFloat("_Clock", visualWindClock);
        }
        Quaternion direction = Quaternion.Euler(0f, flagYaw, 0f);
        for (int i = courseFlags.Count - 1; i >= 0; i--)
        {
            Transform flag = courseFlags[i];
            if (flag == null) courseFlags.RemoveAt(i);
            else flag.localRotation = direction;
        }
        if (launchRoof != null && launchRoof.gameObject.activeSelf != (course == Course.City && distanceMeters < 103f))
            launchRoof.gameObject.SetActive(course == Course.City && distanceMeters < 103f);
        UpdateWindStreaks(warning, blowing);
    }

    private void UpdateWindStreaks(bool warning, bool blowing)
    {
        for (int i = 0; i < windStreaks.Count; i++)
        {
            LineRenderer streak = windStreaks[i];
            streak.enabled = (warning || blowing) && (blowing || i < WindStreakCount / 2);
            if (!streak.enabled) continue;
            float travel = Mathf.Repeat(visualWindClock * (blowing ? .86f : .56f) + i * .618034f, 1f);
            float x = windDirection * Mathf.Lerp(-10.5f, 10.5f, travel);
            float z = distanceMeters + 6f + (i * 7 % 20);
            float y = WireHeight + .25f + (i * 3 % 8) * .31f;
            float length = blowing ? 1.65f : 1.18f;
            float fade = Mathf.Sin(travel * Mathf.PI);
            Color tint = new Color(.80f, .92f, 1f, fade * (blowing ? .51f : .33f));
            streak.startColor = new Color(tint.r, tint.g, tint.b, 0f);
            streak.endColor = tint;
            streak.SetPosition(0, new Vector3(x - windDirection * length, y - .08f, z));
            streak.SetPosition(1, new Vector3(x - windDirection * length * .43f, y, z));
            streak.SetPosition(2, new Vector3(x, y + .025f, z + .14f));
        }
    }

    private void DisposeCourseArt()
    {
        if (courseFlagMesh != null) Destroy(courseFlagMesh);
        if (courseFlagMaterial != null) Destroy(courseFlagMaterial);
        if (windStreakMaterial != null) Destroy(windStreakMaterial);
        if (poleSignalMaterial != null) Destroy(poleSignalMaterial);
    }
}
