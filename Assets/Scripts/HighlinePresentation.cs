using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed partial class HighlineGame
{
    private Material citySky;
    private Material previousSky;
    private Material streetLampMaterial;
    private Material towerBeaconMaterial;
    private Material safetyTapeMaterial;
    private Material riverMaterial;
    private Material treeMaterial;
    private VolumeProfile presentationProfile;
    private float weatherCover;

    private void BuildPresentationMaterials()
    {
        streetLampMaterial = MakeMaterial("Street lamp glass", new Color(1f, .79f, .49f), 0f);
        streetLampMaterial.EnableKeyword("_EMISSION");
        towerBeaconMaterial = MakeMaterial("Tower warning lamps", new Color(.88f, .16f, .11f), 0f);
        towerBeaconMaterial.EnableKeyword("_EMISSION");
        safetyTapeMaterial = MakeMaterial("Reflective copper stitching", new Color(1f, .49f, .22f), .20f);
        safetyTapeMaterial.EnableKeyword("_EMISSION");
        safetyTapeMaterial.SetColor("_EmissionColor", new Color(.19f, .065f, .018f));
        treeMaterial = MakeMaterial("Park canopy", new Color(.18f, .40f, .29f), .02f);
        Shader riverShader = Resources.Load<Shader>("HighlineArt/HighlineRiver");
        riverMaterial = riverShader != null && riverShader.isSupported
            ? new Material(riverShader) { name = "Highline river surface" }
            : MakeMaterial("Highline river surface", new Color(.21f, .41f, .49f), .24f);
    }

    private void SetupPresentationLighting()
    {
        Shader skyShader = Resources.Load<Shader>("HighlineArt/HighlineSky");
        if (skyShader != null && skyShader.isSupported)
        {
            previousSky = RenderSettings.skybox;
            citySky = new Material(skyShader) { name = "Highline atmosphere" };
            RenderSettings.skybox = citySky;
            gameCamera.clearFlags = CameraClearFlags.Skybox;
        }

        var cameraData = gameCamera.GetComponent<UniversalAdditionalCameraData>();
        if (cameraData == null) return;
        cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        cameraData.antialiasingQuality = AntialiasingQuality.High;
        cameraData.renderPostProcessing = true;

        Volume volume = gameObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        presentationProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        volume.sharedProfile = presentationProfile;
        var bloom = presentationProfile.Add<Bloom>();
        bloom.threshold.Override(1.08f);
        bloom.intensity.Override(.23f);
        bloom.scatter.Override(.52f);
        var tonemapping = presentationProfile.Add<Tonemapping>();
        tonemapping.mode.Override(TonemappingMode.Neutral);
        var vignette = presentationProfile.Add<Vignette>();
        vignette.intensity.Override(.13f);
        vignette.smoothness.Override(.52f);
    }

    private void UpdateAtmosphere(Color horizon, float sunIntensity, float cycle, float dt)
    {
        weatherCover = Mathf.MoveTowards(weatherCover, raining ? 1f : 0f, dt * .75f);
        float dark = Mathf.InverseLerp(.83f, .22f, sunIntensity);
        Color haze = Color.Lerp(horizon, new Color(.29f, .36f, .43f), weatherCover * .66f);
        RenderSettings.fogColor = Color.Lerp(haze, new Color(.12f, .18f, .28f), dark * .42f);
        RenderSettings.fogDensity = Mathf.Lerp(.0038f, .009f, weatherCover);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(.28f, .37f, .54f), new Color(.61f, .68f, .76f), 1f - dark);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.18f, .23f, .35f), haze, .50f);
        RenderSettings.ambientGroundColor = new Color(.15f, .15f, .18f);
        Color warmLamp = new Color(1f, .61f, .29f);
        litWindowMaterial.SetColor("_EmissionColor", warmLamp * (.10f + dark * 1.45f + weatherCover * .16f));
        streetLampMaterial.SetColor("_EmissionColor", warmLamp * (.12f + dark * 2.1f + weatherCover * .25f));
        towerBeaconMaterial.SetColor("_EmissionColor", new Color(1f, .16f, .08f) * (.25f + dark * 1.6f));
        roadMaterial.SetFloat("_Smoothness", Mathf.Lerp(.13f, .53f, weatherCover));
        if (riverMaterial.HasProperty("_RiverSky"))
        {
            riverMaterial.SetColor("_RiverSky", haze);
            riverMaterial.SetFloat("_RiverNight", dark);
            riverMaterial.SetFloat("_RiverRain", weatherCover);
        }
        sun.intensity = sunIntensity * Mathf.Lerp(1f, .64f, weatherCover);

        if (citySky == null) return;
        float solarAngle = (cycle + .04f) * (2f * Mathf.PI);
        var lightDirection = new Vector4(Mathf.Lerp(-.46f, .48f, cycle), .11f + Mathf.Abs(Mathf.Sin(solarAngle)) * .29f, .92f, 0f);
        Color zenith = Color.Lerp(new Color(.22f, .43f, .68f), new Color(.055f, .097f, .20f), dark);
        citySky.SetColor("_Zenith", Color.Lerp(zenith, new Color(.21f, .28f, .37f), weatherCover * .80f));
        citySky.SetColor("_Horizon", haze);
        citySky.SetColor("_LowHaze", RenderSettings.fogColor);
        citySky.SetColor("_LightColor", Color.Lerp(new Color(1f, .74f, .46f), new Color(.62f, .78f, 1f), dark));
        citySky.SetVector("_LightDirection", lightDirection);
        citySky.SetFloat("_Night", dark);
        citySky.SetFloat("_Overcast", weatherCover);
        citySky.SetFloat("_CloudOffset", Time.time * .009f);
    }

    private void BuildStreet(Transform chunk, int index)
    {
        CreateLocalPrimitive(PrimitiveType.Cube, "Avenue", new Vector3(0f, StreetHeight - .31f, 0f),
            new Vector3(88f, .6f, CityChunkMeters), roadMaterial, chunk);
        for (int side = -1; side <= 1; side += 2)
        {
            CreateLocalPrimitive(PrimitiveType.Cube, "Raised sidewalk", new Vector3(side * 7.9f, StreetHeight + .045f, 0f),
                new Vector3(3f, .22f, CityChunkMeters), buildingMaterial, chunk);
            CreateLocalPrimitive(PrimitiveType.Cube, "Road edge", new Vector3(side * 5.5f, StreetHeight + .015f, 0f),
                new Vector3(.11f, .024f, CityChunkMeters), poleMaterial, chunk);

            float z = side * 9f;
            CreateLocalPrimitive(PrimitiveType.Cylinder, "Street lamp post", new Vector3(side * 6.9f, StreetHeight + 2.8f, z),
                new Vector3(.09f, 2.8f, .09f), trimMaterial, chunk);
            CreateLocalPrimitive(PrimitiveType.Cube, "Street lamp arm", new Vector3(side * 6.3f, StreetHeight + 5.58f, z),
                new Vector3(1.30f, .12f, .13f), trimMaterial, chunk);
            CreateLocalPrimitive(PrimitiveType.Cube, "Street lamp diffuser", new Vector3(side * 5.65f, StreetHeight + 5.51f, z),
                new Vector3(.62f, .085f, .26f), streetLampMaterial, chunk);
        }
        for (int i = -2; i <= 2; i++)
            CreateLocalPrimitive(PrimitiveType.Cube, "Lane stripe", new Vector3(0f, StreetHeight + .015f, i * 8f),
                new Vector3(.14f, .024f, 3.6f), poleMaterial, chunk);
        if (index % 3 != 0) return;
        for (int i = -4; i <= 4; i++)
            CreateLocalPrimitive(PrimitiveType.Cube, "Crosswalk stripe", new Vector3(i * 1.15f, StreetHeight + .021f, 18.7f),
                new Vector3(.58f, .025f, 2.4f), poleMaterial, chunk);
    }

    private void DressTower(Transform chunk, int side, int style, Vector3 roof, float width, float depth, int variation)
    {
        float parapetX = (width + .45f) * .5f;
        float parapetZ = (depth + .45f) * .5f;
        for (int edge = -1; edge <= 1; edge += 2)
        {
            CreateLocalPrimitive(PrimitiveType.Cube, "Roof side parapet", roof + new Vector3(edge * parapetX, .55f, 0f),
                new Vector3(.24f, .94f, depth + .62f), buildingMaterial, chunk);
            CreateLocalPrimitive(PrimitiveType.Cube, "Roof end parapet", roof + new Vector3(0f, .55f, edge * parapetZ),
                new Vector3(width + .62f, .94f, .24f), buildingMaterial, chunk);
        }

        Vector3 plant = roof + new Vector3(side * width * .32f, .68f, -depth * .30f);
        CreateLocalPrimitive(PrimitiveType.Cube, "HVAC housing", plant, new Vector3(2.1f, 1.16f, 2.5f), trimMaterial, chunk);
        for (int vent = -1; vent <= 1; vent++)
            CreateLocalPrimitive(PrimitiveType.Cube, "Roof vent", plant + new Vector3(vent * .51f, .60f, 0f),
                new Vector3(.32f, .045f, 1.9f), buildingMaterial, chunk);

        float beaconHeight = style == 2 ? 7.52f : 2.68f;
        CreateLocalPrimitive(PrimitiveType.Sphere, "Aviation beacon", roof + Vector3.up * beaconHeight,
            new Vector3(.26f, .18f, .26f), towerBeaconMaterial, chunk);
        if (variation % 3 != 1) return;

        Vector3 annex = new Vector3(roof.x + side * (width * .53f + 3.4f), StreetHeight + 15f, roof.z + 5f);
        CreateLocalPrimitive(PrimitiveType.Cube, "Building podium", annex, new Vector3(7f, 30f, depth * .84f), buildingMaterial, chunk);
        CreateLocalPrimitive(PrimitiveType.Cube, "Podium roof trim", annex + Vector3.up * 15f,
            new Vector3(7.3f, .4f, depth * .84f + .3f), trimMaterial, chunk);
    }

    private void DisposePresentation()
    {
        if (citySky != null)
        {
            if (RenderSettings.skybox == citySky) RenderSettings.skybox = previousSky;
            Destroy(citySky);
        }
        if (streetLampMaterial != null) Destroy(streetLampMaterial);
        if (towerBeaconMaterial != null) Destroy(towerBeaconMaterial);
        if (safetyTapeMaterial != null) Destroy(safetyTapeMaterial);
        if (riverMaterial != null) Destroy(riverMaterial);
        if (treeMaterial != null) Destroy(treeMaterial);
        if (presentationProfile != null)
        {
            foreach (VolumeComponent component in presentationProfile.components)
                if (component != null) Destroy(component);
            Destroy(presentationProfile);
        }
    }
}
