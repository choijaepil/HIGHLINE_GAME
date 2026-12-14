using System.Collections.Generic;
using UnityEngine;

public sealed partial class HighlineGame
{
    private const int ModelRadialSides = 16;
    private const float FallAnimationSeconds = .72f;

    private sealed class AcrobatLimb
    {
        public Mesh Mesh;
        public Vector3[] Vertices;
        public Vector3[] Normals;
        public Vector4[] Profile;
    }

    private readonly List<Mesh> acrobatMeshes = new List<Mesh>();
    private Material trouserMaterial;
    private Material gloveMaterial;
    private Material bootUpperMaterial;
    private Material bootSoleMaterial;
    private float dangerPose;
    private float dangerPoseVelocity;
    private float fallElapsed;
    private float fallSide;
    private Vector3 fallOrigin;
    private float fallPoleAngle;

    private void BuildAcrobatClothing()
    {
        trouserMaterial = MakeMaterial("Acrobat charcoal technical fabric", new Color(.12f, .17f, .22f), 0f);
        gloveMaterial = MakeMaterial("Grip gloves", new Color(.17f, .21f, .24f), 0f);
        bootUpperMaterial = MakeMaterial("Tightrope shoe upper", new Color(.31f, .23f, .20f), 0f);
        bootSoleMaterial = MakeMaterial("Tightrope shoe rubber", new Color(.045f, .058f, .066f), 0f);
        suitMaterial.SetFloat("_Smoothness", .22f);
        trouserMaterial.SetFloat("_Smoothness", .18f);

        // Each ring is height, width radius, depth radius, and forward offset.
        BuildProfileMesh("Hip and waistband", acrobatVisual, Vector3.zero, trouserMaterial,
            new Vector4(.695f, .13f, .09f, -.012f), new Vector4(.735f, .205f, .119f, -.015f),
            new Vector4(.84f, .216f, .124f, -.012f), new Vector4(.91f, .175f, .108f, 0f),
            new Vector4(.919f, .012f, .012f, 0f));
        BuildProfileMesh("Fitted wind jacket", acrobatVisual, Vector3.zero, suitMaterial,
            new Vector4(.807f, .168f, .113f, 0f), new Vector4(.844f, .189f, .128f, 0f),
            new Vector4(.96f, .164f, .113f, 0f), new Vector4(1.08f, .205f, .133f, .006f),
            new Vector4(1.19f, .223f, .135f, .009f), new Vector4(1.243f, .193f, .112f, .012f),
            new Vector4(1.295f, .100f, .093f, .011f), new Vector4(1.302f, .009f, .009f, .011f));
        BuildProfileMesh("Raised jacket collar", acrobatVisual, Vector3.zero, gloveMaterial,
            new Vector4(1.254f, .127f, .081f, .012f), new Vector4(1.289f, .114f, .084f, .012f),
            new Vector4(1.411f, .084f, .077f, .014f), new Vector4(1.415f, .009f, .009f, .014f));
        BuildProfileMesh("Head and jaw", head, Vector3.zero, skinMaterial,
            new Vector4(-.065f, .04f, .045f, .021f), new Vector4(-.026f, .081f, .072f, .028f),
            new Vector4(.044f, .102f, .096f, .016f), new Vector4(.111f, .111f, .109f, .007f),
            new Vector4(.171f, .106f, .102f, .001f), new Vector4(.231f, .073f, .076f, -.007f),
            new Vector4(.249f, .006f, .006f, -.007f));
        BuildProfileMesh("Softshell beanie", head, Vector3.zero, trimMaterial,
            new Vector4(.114f, .117f, .114f, 0f), new Vector4(.141f, .122f, .118f, 0f),
            new Vector4(.189f, .114f, .112f, -.003f), new Vector4(.234f, .092f, .095f, -.009f),
            new Vector4(.269f, .053f, .059f, -.017f), new Vector4(.279f, .006f, .006f, -.020f));

        for (int side = -1; side <= 1; side += 2)
        {
            CreateLocalPrimitive(PrimitiveType.Sphere, "Ear", new Vector3(side * .105f, .055f, 0f),
                new Vector3(.041f, .067f, .038f), skinMaterial, head);
            Transform shoulderStripe = CreateLocalPrimitive(PrimitiveType.Cube, "Reflective shoulder seam",
                new Vector3(side * .139f, 1.186f, -.108f), new Vector3(.098f, .019f, .012f),
                safetyTapeMaterial, acrobatVisual);
            shoulderStripe.localRotation = Quaternion.Euler(0f, -side * 22f, side * 17f);
            Transform backSeam = CreateLocalPrimitive(PrimitiveType.Cube, "Back panel seam",
                new Vector3(side * .088f, 1.034f, -.121f), new Vector3(.012f, .171f, .010f),
                flagMaterial, acrobatVisual);
            backSeam.localRotation = Quaternion.Euler(0f, -side * 12f, -side * 7f);
        }
        CreateLocalPrimitive(PrimitiveType.Sphere, "Folded jacket hood", new Vector3(0f, 1.232f, -.095f),
            new Vector3(.227f, .159f, .146f), suitMaterial, acrobatVisual);
        CreateLocalPrimitive(PrimitiveType.Cube, "Reflective nape tab", new Vector3(0f, 1.245f, -.169f),
            new Vector3(.050f, .032f, .012f), safetyTapeMaterial, acrobatVisual);
    }

    private Transform BuildAcrobatGrip(string gripName, float x)
    {
        Transform grip = CreateLocalPrimitive(PrimitiveType.Sphere, gripName, new Vector3(x, 0f, 0f),
            new Vector3(.091f, .097f, .108f), gloveMaterial, polePivot);
        CreateLocalPrimitive(PrimitiveType.Sphere, "Glove knuckle pad", new Vector3(0f, .30f, .04f),
            new Vector3(.86f, .42f, .66f), trimMaterial, grip);
        return grip;
    }

    private Leg BuildAcrobatLeg(string namePrefix, float side)
    {
        Transform shoe = new GameObject(namePrefix + " shoe pivot").transform;
        shoe.SetParent(acrobatRoot, false);
        BuildProfileMesh(namePrefix + " rubber sole", shoe, Vector3.zero, bootSoleMaterial,
            new Vector4(-.065f, .058f, .121f, .045f), new Vector4(-.057f, .065f, .129f, .045f),
            new Vector4(-.031f, .065f, .129f, .045f), new Vector4(-.023f, .058f, .121f, .045f));
        BuildProfileMesh(namePrefix + " shoe upper", shoe, Vector3.zero, bootUpperMaterial,
            new Vector4(-.031f, .061f, .123f, .045f), new Vector4(-.006f, .060f, .116f, .044f),
            new Vector4(.024f, .054f, .084f, .018f), new Vector4(.061f, .046f, .051f, -.016f),
            new Vector4(.065f, .008f, .010f, -.016f));
        CreateLocalPrimitive(PrimitiveType.Cube, "Heel pull tab", new Vector3(0f, .029f, -.067f),
            new Vector3(.029f, .052f, .011f), safetyTapeMaterial, shoe);
        return new Leg { Side = side, Shoe = shoe, Fabric = BuildAcrobatLimb(namePrefix + " trouser leg", acrobatRoot, false) };
    }

    private AcrobatLimb BuildAcrobatLimb(string name, Transform parent, bool sleeve)
    {
        // Profile values are fractions along the bend, two radii, and a small seam offset.
        Vector4[] profile = sleeve
            ? new[] { new Vector4(0f,.060f,.062f,0f), new Vector4(.10f,.079f,.075f,0f),
                new Vector4(.29f,.071f,.065f,0f), new Vector4(.42f,.057f,.052f,0f),
                new Vector4(.5f,.056f,.051f,0f), new Vector4(.58f,.056f,.051f,0f),
                new Vector4(.73f,.052f,.047f,0f), new Vector4(.91f,.042f,.036f,0f),
                new Vector4(1f,.036f,.031f,0f) }
            : new[] { new Vector4(0f,.090f,.092f,0f), new Vector4(.11f,.102f,.100f,0f),
                new Vector4(.29f,.084f,.081f,0f), new Vector4(.42f,.072f,.067f,0f),
                new Vector4(.5f,.070f,.066f,0f), new Vector4(.58f,.071f,.066f,0f),
                new Vector4(.74f,.067f,.063f,0f), new Vector4(.91f,.054f,.049f,0f),
                new Vector4(1f,.045f,.044f,0f) };
        Mesh mesh = CreateAcrobatMesh(name, parent, sleeve ? suitMaterial : trouserMaterial);
        mesh.MarkDynamic();
        int vertexCount = profile.Length * ModelRadialSides;
        var limb = new AcrobatLimb { Mesh = mesh, Profile = profile, Vertices = new Vector3[vertexCount], Normals = new Vector3[vertexCount] };
        mesh.vertices = limb.Vertices;
        mesh.triangles = CreateRingIndices(profile.Length);
        mesh.bounds = new Bounds(Vector3.up, new Vector3(3f, 4f, 3f));
        return limb;
    }

    private static void PoseAcrobatLimb(AcrobatLimb limb, Vector3 start, Vector3 joint, Vector3 end, Vector3 reference)
    {
        const float bendStart = .35f;
        const float bendEnd = .65f;
        Vector3 before = Vector3.Lerp(start, joint, bendStart * 2f);
        Vector3 after = Vector3.Lerp(joint, end, (bendEnd - .5f) * 2f);
        for (int ring = 0; ring < limb.Profile.Length; ring++)
        {
            Vector4 profile = limb.Profile[ring];
            Vector3 center;
            Vector3 tangent;
            if (profile.x <= bendStart)
            {
                center = Vector3.LerpUnclamped(start, joint, profile.x * 2f);
                tangent = joint - start;
            }
            else if (profile.x >= bendEnd)
            {
                center = Vector3.LerpUnclamped(joint, end, (profile.x - .5f) * 2f);
                tangent = end - joint;
            }
            else
            {
                float bend = (profile.x - bendStart) / (bendEnd - bendStart);
                Vector3 first = Vector3.Lerp(before, joint, bend);
                Vector3 second = Vector3.Lerp(joint, after, bend);
                center = Vector3.Lerp(first, second, bend);
                tangent = second - first;
            }
            Vector3 axis = tangent.normalized;
            Vector3 across = (reference - Vector3.Dot(reference, axis) * axis).normalized;
            Vector3 outward = Vector3.Cross(axis, across);
            WriteRing(limb.Vertices, limb.Normals, ring, center, across, outward, profile.y, profile.z);
        }
        limb.Mesh.SetVertices(limb.Vertices, 0, limb.Vertices.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
        limb.Mesh.SetNormals(limb.Normals);
    }

    private void BuildProfileMesh(string name, Transform parent, Vector3 offset, Material material, params Vector4[] profile)
    {
        Mesh mesh = CreateAcrobatMesh(name, parent, material);
        var vertices = new Vector3[profile.Length * ModelRadialSides];
        int lastRing = profile.Length - 1;
        for (int ring = 0; ring < profile.Length; ring++)
        {
            Vector4 shape = profile[ring];
            WriteRing(vertices, null, ring, offset + new Vector3(0f, shape.x, shape.w),
                Vector3.right, Vector3.back, shape.y, shape.z);
        }
        mesh.vertices = vertices;
        mesh.triangles = CreateRingIndices(lastRing + 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    private Mesh CreateAcrobatMesh(string name, Transform parent, Material material)
    {
        var part = new GameObject(name);
        part.transform.SetParent(parent, false);
        var mesh = new Mesh { name = name };
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterial = material;
        acrobatMeshes.Add(mesh);
        return mesh;
    }

    private static void WriteRing(Vector3[] vertices, Vector3[] normals, int ring, Vector3 center,
        Vector3 across, Vector3 outward, float radiusX, float radiusZ)
    {
        for (int side = 0; side < ModelRadialSides; side++)
        {
            float angle = side * (2f * Mathf.PI / ModelRadialSides);
            float x = Mathf.Cos(angle);
            float z = Mathf.Sin(angle);
            int index = ring * ModelRadialSides + side;
            vertices[index] = center + across * (x * radiusX) + outward * (z * radiusZ);
            if (normals != null)
                normals[index] = (across * (x / radiusX) + outward * (z / radiusZ)).normalized;
        }
    }

    private static int[] CreateRingIndices(int ringCount)
    {
        var triangles = new int[(ringCount - 1) * ModelRadialSides * 6 + (ModelRadialSides - 2) * 6];
        int index = 0;
        for (int ring = 0; ring < ringCount - 1; ring++)
        for (int side = 0; side < ModelRadialSides; side++)
        {
            int a = ring * ModelRadialSides + side;
            int b = ring * ModelRadialSides + (side + 1) % ModelRadialSides;
            triangles[index++] = a;
            triangles[index++] = b;
            triangles[index++] = a + ModelRadialSides;
            triangles[index++] = b;
            triangles[index++] = b + ModelRadialSides;
            triangles[index++] = a + ModelRadialSides;
        }
        int last = (ringCount - 1) * ModelRadialSides;
        for (int side = 1; side < ModelRadialSides - 1; side++)
        {
            triangles[index++] = 0;
            triangles[index++] = side + 1;
            triangles[index++] = side;
            triangles[index++] = last;
            triangles[index++] = last + side;
            triangles[index++] = last + side + 1;
        }
        return triangles;
    }

    private void UpdateAcrobatFall(float dt)
    {
        fallElapsed = Mathf.Min(fallElapsed + dt, FallAnimationSeconds);
        float progress = fallElapsed / FallAnimationSeconds;
        float release = Mathf.SmoothStep(0f, 1f, progress);
        acrobatRoot.position = fallOrigin + new Vector3(fallSide * (.68f * release + .95f * progress * progress),
            -5.4f * progress * progress, .34f * release);
        acrobatRoot.localRotation = Quaternion.Euler(progress * 24f, fallSide * progress * 19f, -fallSide * release * 66f);
        polePivot.localRotation = Quaternion.Euler(-release * 19f, 0f, fallPoleAngle + fallSide * release * 24f);
        PoseArm(leftSleeve, new Vector3(-.18f, 1.23f, 0f), leftHand);
        PoseArm(rightSleeve, new Vector3(.18f, 1.23f, 0f), rightHand);
    }

    private void DisposeAcrobatModel()
    {
        foreach (Mesh mesh in acrobatMeshes)
            if (mesh != null) Destroy(mesh);
        if (trouserMaterial != null) Destroy(trouserMaterial);
        if (gloveMaterial != null) Destroy(gloveMaterial);
        if (bootUpperMaterial != null) Destroy(bootUpperMaterial);
        if (bootSoleMaterial != null) Destroy(bootSoleMaterial);
    }
}
