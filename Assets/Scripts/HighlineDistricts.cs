using UnityEngine;

public sealed partial class HighlineGame
{
    private enum CityDistrict { Downtown, Construction, Residential, Riverfront }

    private float districtBannerUntil;

    private void BuildDistrictBlock(Transform chunk, int index, CityDistrict district, int side)
    {
        int variation = Mathf.Abs(index * 7 + side * 3);
        int style = Mathf.Abs(index + (side == 1 ? 1 : 0)) % towerWindows.Length;
        float width = 11f + variation % 7;
        float depth = 15f + variation % 13;
        float z = (variation % 7 - 3) * 2.2f;
        float nearEdge = 10.8f + variation * 3 % 9;
        if (district == CityDistrict.Construction && (index + (side == 1 ? 1 : 0)) % 3 != 0)
        {
            BuildConstructionSite(chunk, index, side, nearEdge, z);
            return;
        }
        if (district == CityDistrict.Riverfront && side == 1)
        {
            if (index % 2 == 0)
                BuildTower(chunk, new Vector3(113f, StreetHeight, z), new Vector3(width * 1.35f,
                    45f + variation % 29, depth), district, style, side, variation);
            return;
        }

        float height;
        if (district == CityDistrict.Residential)
        {
            nearEdge = 15f + variation % 6;
            height = 38f + variation % 18;
        }
        else if (district == CityDistrict.Riverfront)
        {
            nearEdge = 21f + variation % 7;
            height = 43f + variation % 24;
        }
        else
        {
            height = 50f + variation * 3 % 47;
        }

        Vector3 basePosition = new Vector3(side * (nearEdge + width * .5f), StreetHeight, z);
        BuildTower(chunk, basePosition, new Vector3(width, height, depth), district, style, side, variation);
        if (district == CityDistrict.Residential)
        {
            BuildTree(chunk, new Vector3(side * 10.0f, StreetHeight + .12f, z - 6f), 1.15f);
            BuildTree(chunk, new Vector3(side * 10.7f, StreetHeight + .12f, z + 4f), .86f);
        }
    }

    private void BuildTower(Transform chunk, Vector3 basePosition, Vector3 size,
        CityDistrict district, int style, int side, int variation)
    {
        Vector3 center = basePosition + Vector3.up * size.y * .5f;
        CreateLocalPrimitive(PrimitiveType.Cube, "Tower structure", center, size, districtMaterials[(int)district], chunk);

        Transform windows = new GameObject("Glass facade").transform;
        windows.SetParent(chunk, false);
        windows.localPosition = center;
        windows.localScale = size;
        windows.gameObject.AddComponent<MeshFilter>().sharedMesh = towerWindows[style];
        MeshRenderer glass = windows.gameObject.AddComponent<MeshRenderer>();
        glass.sharedMaterials = new[] { windowMaterial, litWindowMaterial };
        glass.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Vector3 roof = basePosition + Vector3.up * size.y;
        CreateLocalPrimitive(PrimitiveType.Cube, "Roof coping", roof,
            new Vector3(size.x + .45f, .42f, size.z + .45f), trimMaterial, chunk);
        CreateLocalPrimitive(PrimitiveType.Cube, "Mechanical penthouse", roof + Vector3.up * 1.3f,
            new Vector3(size.x * .53f, 2.6f, size.z * .46f), buildingMaterial, chunk);
        if (style == 2)
            CreateLocalPrimitive(PrimitiveType.Cylinder, "Rooftop mast", roof + Vector3.up * 5f,
                new Vector3(.11f, 2.5f, .11f), trimMaterial, chunk);
        DressTower(chunk, side, style, roof, size.x, size.z, variation);
        BuildTowerWindStation(chunk, basePosition, size, side);

        if (district == CityDistrict.Downtown && style == 1)
        {
            CreateLocalPrimitive(PrimitiveType.Cube, "Stepped glass crown", roof + new Vector3(0f, 4.1f, 0f),
                new Vector3(size.x * .58f, 7.5f, size.z * .55f), windowMaterial, chunk);
            CreateLocalPrimitive(PrimitiveType.Cube, "Crown light", roof + new Vector3(0f, 7.9f, 0f),
                new Vector3(size.x * .60f, .13f, size.z * .57f), streetLampMaterial, chunk);
        }
        else if (district == CityDistrict.Residential)
        {
            float edge = basePosition.x - side * (size.x * .5f + .41f);
            for (int floor = 2; floor <= 7; floor++)
            {
                float y = basePosition.y + size.y * floor / 9f;
                CreateLocalPrimitive(PrimitiveType.Cube, "Apartment balcony slab", new Vector3(edge, y, basePosition.z),
                    new Vector3(1.25f, .22f, size.z * .73f), buildingMaterial, chunk);
                CreateLocalPrimitive(PrimitiveType.Cube, "Balcony railing",
                    new Vector3(edge - side * .54f, y + .45f, basePosition.z),
                    new Vector3(.10f, .72f, size.z * .73f), trimMaterial, chunk);
            }
            BuildTree(chunk, roof + new Vector3(side * size.x * .36f, .19f, size.z * .28f), .67f);
        }
    }

    private void BuildConstructionSite(Transform chunk, int index, int side, float setback, float z)
    {
        const float width = 13f;
        const float depth = 16f;
        int decks = 7 + Mathf.Abs(index + side) % 4;
        Vector3 foundation = new Vector3(side * (setback + width * .5f + 1f), StreetHeight, z);
        float top = decks * 5.1f;
        for (int deck = 0; deck <= decks; deck++)
        {
            Vector3 position = foundation + Vector3.up * (deck * 5.1f);
            CreateLocalPrimitive(PrimitiveType.Cube, "Unfinished concrete deck", position,
                new Vector3(width, .45f, depth), buildingMaterial, chunk);
            if (deck == 0) continue;
            CreateLocalPrimitive(PrimitiveType.Cube, "Temporary edge barrier",
                position + new Vector3(-side * (width * .5f - .12f), .51f, 0f),
                new Vector3(.14f, .64f, depth * .91f), flagMaterial, chunk);
        }

        for (int x = -1; x <= 1; x += 2)
        for (int zSide = -1; zSide <= 1; zSide += 2)
            CreateLocalPrimitive(PrimitiveType.Cube, "Exposed concrete column",
                foundation + new Vector3(x * (width * .5f - .64f), top * .5f, zSide * (depth * .5f - .67f)),
                new Vector3(.87f, top, .87f), buildingMaterial, chunk);
        CreateLocalPrimitive(PrimitiveType.Cube, "Elevator core", foundation + new Vector3(side * 2.1f, top * .5f, 1f),
            new Vector3(3.8f, top + 2.2f, 6.2f), districtMaterials[(int)CityDistrict.Construction], chunk);

        if ((index + (side == 1 ? 2 : 0)) % 4 == 0)
            BuildCrane(chunk, foundation + new Vector3(side * 8f, 0f, -6.8f), top + 15f, side);
    }

    private void BuildCrane(Transform chunk, Vector3 foot, float height, int side)
    {
        Vector3 head = foot + Vector3.up * height;
        for (int edge = -1; edge <= 1; edge += 2)
        {
            Vector3 offset = Vector3.right * (edge * .76f);
            BuildCityBeam(chunk, "Crane mast upright", foot + offset, head + offset, .22f, flagMaterial);
        }
        for (int segment = 0; segment < 9; segment++)
        {
            float y = height * segment / 9f;
            float nextY = height * (segment + 1) / 9f;
            float direction = segment % 2 == 0 ? 1f : -1f;
            BuildCityBeam(chunk, "Crane mast bracing", foot + new Vector3(direction * .76f, y, 0f),
                foot + new Vector3(-direction * .76f, nextY, 0f), .16f, flagMaterial);
        }
        // Run the boom down the same side of the avenue, clear of the tightrope.
        Vector3 tip = head + new Vector3(-side * 6f, 0f, 16f);
        Vector3 tail = head + Vector3.back * 6f;
        BuildCityBeam(chunk, "Crane boom", tail, tip, .53f, flagMaterial);
        BuildCityBeam(chunk, "Crane boom stay", head + Vector3.up * 3.9f, tip, .14f, flagMaterial);
        BuildCityBeam(chunk, "Crane hook cable", tip, tip + Vector3.down * 8f, .07f, trimMaterial);
        CreateLocalPrimitive(PrimitiveType.Cube, "Crane counterweight", tail + Vector3.down * .45f,
            new Vector3(2.1f, .92f, 2.1f), trimMaterial, chunk);
        CreateLocalPrimitive(PrimitiveType.Sphere, "Crane warning lamp", head + Vector3.up * 3.9f,
            new Vector3(.43f, .28f, .43f), towerBeaconMaterial, chunk);
    }

    private void BuildRiverfront(Transform chunk, int index)
    {
        CreateLocalPrimitive(PrimitiveType.Cube, "Quayside avenue", new Vector3(-18f, StreetHeight - .31f, 0f),
            new Vector3(51.8f, .6f, CityChunkMeters), roadMaterial, chunk);
        CreateLocalPrimitive(PrimitiveType.Cube, "River promenade", new Vector3(6.2f, StreetHeight + .14f, 0f),
            new Vector3(3.5f, .36f, CityChunkMeters), buildingMaterial, chunk);
        CreateLocalPrimitive(PrimitiveType.Cube, "Quay wall", new Vector3(8.0f, StreetHeight - 1.65f, 0f),
            new Vector3(.47f, 3.9f, CityChunkMeters), trimMaterial, chunk);
        CreateLocalPrimitive(PrimitiveType.Cube, "River", new Vector3(54f, StreetHeight - 2.5f, 0f),
            new Vector3(92f, .08f, CityChunkMeters), riverMaterial, chunk);
        CreateLocalPrimitive(PrimitiveType.Cube, "Far bank", new Vector3(119f, StreetHeight - .48f, 0f),
            new Vector3(38f, .9f, CityChunkMeters), buildingMaterial, chunk);
        CreateLocalPrimitive(PrimitiveType.Cube, "Promenade railing", new Vector3(7.83f, StreetHeight + 1.10f, 0f),
            new Vector3(.12f, .14f, CityChunkMeters), trimMaterial, chunk);
        for (int i = -2; i <= 2; i++)
        {
            CreateLocalPrimitive(PrimitiveType.Cube, "Railing post", new Vector3(7.83f, StreetHeight + .72f, i * 8.3f),
                new Vector3(.14f, .82f, .15f), trimMaterial, chunk);
            CreateLocalPrimitive(PrimitiveType.Cube, "Quay light", new Vector3(7.83f, StreetHeight + .59f, i * 8.3f),
                new Vector3(.18f, .16f, .33f), streetLampMaterial, chunk);
        }
        BuildTree(chunk, new Vector3(4.5f, StreetHeight + .28f, -10f), .83f);
        BuildTree(chunk, new Vector3(4.5f, StreetHeight + .28f, 11f), 1.06f);
        if (index % 3 != 0) return;

        Vector3 vessel = new Vector3(30f + index % 5 * 5f, StreetHeight - 2.2f, -3f);
        CreateLocalPrimitive(PrimitiveType.Capsule, "River shuttle hull", vessel,
            new Vector3(4.3f, 7.1f, 1.18f), trimMaterial, chunk).localRotation = Quaternion.Euler(90f, 0f, 0f);
        CreateLocalPrimitive(PrimitiveType.Cube, "River shuttle cabin", vessel + Vector3.up * .86f,
            new Vector3(3.1f, 1.75f, 8.6f), buildingMaterial, chunk);
        CreateLocalPrimitive(PrimitiveType.Cube, "River shuttle windows", vessel + Vector3.up * 1.23f,
            new Vector3(3.13f, .58f, 8.63f), windowMaterial, chunk);
    }

    private void BuildTree(Transform chunk, Vector3 basePosition, float scale)
    {
        CreateLocalPrimitive(PrimitiveType.Cylinder, "Tree trunk", basePosition + Vector3.up * (scale * .8f),
            new Vector3(.15f, .83f, .15f) * scale, trimMaterial, chunk);
        CreateLocalPrimitive(PrimitiveType.Sphere, "Tree canopy", basePosition + Vector3.up * (scale * 2.04f),
            new Vector3(2.28f, 2.71f, 2.22f) * scale, treeMaterial, chunk);
    }

    private void BuildCityBeam(Transform chunk, string objectName, Vector3 from, Vector3 to, float width, Material material)
    {
        Vector3 axis = to - from;
        Transform beam = CreateLocalPrimitive(PrimitiveType.Cube, objectName, (from + to) * .5f,
            new Vector3(width, axis.magnitude, width), material, chunk);
        beam.localRotation = Quaternion.FromToRotation(Vector3.up, axis);
    }

    private void DrawDistrictBanner(float width, float height)
    {
        if (balanceTime >= districtBannerUntil) return;
        float alpha = Mathf.Min(Mathf.SmoothStep(0f, 1f, (3.2f - districtBannerUntil + balanceTime) / .24f),
            Mathf.SmoothStep(0f, 1f, (districtBannerUntil - balanceTime) / .42f));
        var rect = new Rect(width * .5f - 185f, height - 103f, 370f, 57f);
        Color previous = GUI.color;
        GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * alpha);
        GUI.DrawTexture(PixelRect(rect), panelTexture);
        DrawLabel(rect, GetDistrictName(districtIndex), alertStyle);
        GUI.color = previous;
    }
}
