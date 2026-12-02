using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class HamsterArenaArt
{
    private const string Art = "Assets/HamsterSprint/";

    public static void Apply(EnemyMovement guard, GameObject player)
    {
        SetColor("Arena Floor", new Color32(117, 104, 152, 255));
        SetColor("Walls", new Color32(151, 124, 222, 255));
        SetColor("Static Obstacles", new Color32(89, 70, 143, 255));
        SetColor("Dynamic Obstacles", new Color32(118, 208, 192, 255));
        SetColor("Enemy", new Color32(73, 53, 108, 255));
        Camera.main.backgroundColor = new Color32(29, 24, 48, 255);

        var rails = MaterialFor("Ball rail", new Color32(187, 156, 255, 255), .7f);
        var mint = MaterialFor("Ball seam", new Color32(144, 247, 207, 255), .6f);
        var honey = MaterialFor("Hamster fur", new Color32(231, 138, 69, 255), .29f);
        var cream = MaterialFor("Hamster cream", new Color32(255, 221, 175, 255), .24f);
        var dark = MaterialFor("Hamster eyes", new Color32(36, 25, 42, 255), .81f);
        var blush = MaterialFor("Hamster blush", new Color32(239, 117, 137, 255), .4f);
        var orange = MaterialFor("Carrot", new Color32(255, 130, 61, 255), .4f);
        var leaf = MaterialFor("Carrot leaf", new Color32(142, 233, 142, 255), .28f);
        var signal = MaterialFor("Guard light", new Color32(180, 249, 222, 255), .4f);
        signal.EnableKeyword("_EMISSION");
        signal.SetColor("_EmissionColor", new Color32(180, 249, 222, 255));
        EditorUtility.SetDirty(signal);

        var glass = MaterialFor("Ball shell", new Color32(193, 169, 255, 34), .89f);
        glass.SetFloat("_Surface", 1);
        glass.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        glass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        glass.SetFloat("_ZWrite", 0);
        glass.SetOverrideTag("RenderType", "Transparent");
        glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        glass.renderQueue = (int)RenderQueue.Transparent;
        player.GetComponent<MeshRenderer>().sharedMaterial = glass;

        var railMesh = MakeTorus();
        MeshObject("Equator", player.transform, railMesh, rails, Vector3.zero, Vector3.one);
        var meridian = MeshObject("Meridian", player.transform, railMesh, mint, Vector3.zero, Vector3.one);
        meridian.transform.localRotation = Quaternion.Euler(90, 0, 0);

        var avatar = new GameObject("Hamster Avatar", typeof(HamsterAvatar));
        avatar.transform.position = player.transform.position;
        avatar.GetComponent<HamsterAvatar>().Configure(player.GetComponent<Rigidbody>());
        Shape("Body", avatar.transform, PrimitiveType.Sphere, honey, new Vector3(0, -.08f, 0), new Vector3(.49f, .47f, .44f));
        Shape("Belly", avatar.transform, PrimitiveType.Sphere, cream, new Vector3(0, -.08f, .16f), new Vector3(.34f, .36f, .2f));
        Shape("Head", avatar.transform, PrimitiveType.Sphere, honey, new Vector3(0, .11f, .031f), new Vector3(.54f, .38f, .43f));
        foreach (int side in new[] { -1, 1 })
        {
            Shape("Ear", avatar.transform, PrimitiveType.Sphere, honey, new Vector3(side * .198f, .275f, .031f), new Vector3(.169f, .177f, .127f));
            Shape("Ear lining", avatar.transform, PrimitiveType.Sphere, blush, new Vector3(side * .204f, .282f, .081f), new Vector3(.106f, .128f, .055f));
            Shape("Cheek", avatar.transform, PrimitiveType.Sphere, cream, new Vector3(side * .125f, .056f, .177f), new Vector3(.24f, .175f, .162f));
            Shape("Eye", avatar.transform, PrimitiveType.Sphere, dark, new Vector3(side * .126f, .15f, .22f), new Vector3(.081f, .091f, .051f));
            Shape("Paw", avatar.transform, PrimitiveType.Sphere, honey, new Vector3(side * .13f, -.11f, .21f), new Vector3(.128f, .094f, .117f));
        }
        Shape("Nose", avatar.transform, PrimitiveType.Sphere, blush, new Vector3(0, .086f, .259f), new Vector3(.088f, .05f, .05f));

        var guardBody = guard.transform.Find("EnemyBody");
        Shape("Guard visor", guardBody, PrimitiveType.Sphere, dark, new Vector3(0, .21f, .35f), new Vector3(.89f, .46f, .48f));
        Shape("Guard Signal", guardBody, PrimitiveType.Sphere, signal, new Vector3(0, .25f, .557f), new Vector3(.58f, .15f, .085f));
        MeshObject("Guard base ring", guardBody, railMesh, rails, new Vector3(0, -.42f, 0), new Vector3(.97f, 1.4f, .97f));

        const string pickUp = "Assets/Prefabs/PickUp.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(pickUp);
        try
        {
            prefab.GetComponent<MeshRenderer>().enabled = false;
            var carrot = Shape("Carrot root", prefab.transform, PrimitiveType.Sphere, orange, Vector3.zero, new Vector3(.53f, 1.3f, .52f));
            carrot.transform.localRotation = Quaternion.Euler(0, 0, -19);
            for (int i = -1; i <= 1; i++)
            {
                var stem = Shape("Carrot leaf", prefab.transform, PrimitiveType.Sphere, leaf, new Vector3(.19f + i * .15f, .59f, 0), new Vector3(.16f, .49f, .14f));
                stem.transform.localRotation = Quaternion.Euler(0, 0, -18 - i * 29);
            }
            PrefabUtility.SaveAsPrefabAsset(prefab, pickUp);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefab);
        }

        var decor = new GameObject("Arena floor markings").transform;
        var stripe = MaterialFor("Barrier markings", new Color32(142, 120, 191, 255), .26f);
        foreach (float x in new[] { -8.8f, 8.8f })
        {
            for (int z = -8; z <= 8; z += 2)
                Shape("Lane dash", decor, PrimitiveType.Cube, stripe, new Vector3(x, .012f, z), new Vector3(.16f, .024f, .53f));
        }
    }

    private static Mesh MakeTorus()
    {
        const string path = Art + "BallRail.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null)
            return existing;

        const int segments = 48;
        const int sides = 10;
        var vertices = new Vector3[segments * sides];
        var triangles = new int[segments * sides * 6];
        int t = 0;
        for (int i = 0; i < segments; i++)
        for (int j = 0; j < sides; j++)
        {
            float u = i * Mathf.PI * 2f / segments;
            float v = j * Mathf.PI * 2f / sides;
            float radius = .487f + .016f * Mathf.Cos(v);
            int current = i * sides + j;
            int around = ((i + 1) % segments) * sides + j;
            int across = i * sides + (j + 1) % sides;
            int opposite = ((i + 1) % segments) * sides + (j + 1) % sides;
            vertices[current] = new Vector3(radius * Mathf.Cos(u), .016f * Mathf.Sin(v), radius * Mathf.Sin(u));
            triangles[t++] = current;
            triangles[t++] = across;
            triangles[t++] = around;
            triangles[t++] = around;
            triangles[t++] = across;
            triangles[t++] = opposite;
        }

        var mesh = new Mesh { name = "Ball Rail", vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material, Vector3 location, Vector3 scale)
    {
        var item = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        Position(item.transform, parent, location, scale);
        item.GetComponent<MeshFilter>().sharedMesh = mesh;
        item.GetComponent<MeshRenderer>().sharedMaterial = material;
        return item;
    }

    private static GameObject Shape(string name, Transform parent, PrimitiveType type, Material material, Vector3 location, Vector3 scale)
    {
        var item = GameObject.CreatePrimitive(type);
        item.name = name;
        Object.DestroyImmediate(item.GetComponent<Collider>());
        Position(item.transform, parent, location, scale);
        item.GetComponent<MeshRenderer>().sharedMaterial = material;
        return item;
    }

    private static void Position(Transform item, Transform parent, Vector3 location, Vector3 scale)
    {
        item.SetParent(parent, false);
        item.localPosition = location;
        item.localScale = scale;
    }

    private static Material MaterialFor(string name, Color color, float gloss)
    {
        string path = Art + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
            return existing;

        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        material.SetFloat("_Smoothness", gloss);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void SetColor(string asset, Color color)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/{asset}.mat");
        material.color = color;
        EditorUtility.SetDirty(material);
    }
}
