using System;
using System.IO;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class RollABallSetup
{
    private const string ScenePath = "Assets/Scenes/Roll-a-Ball.unity";
    private const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    public static void Prepare()
    {
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        settings.FindProperty("activeInputHandler").intValue = 1;
        settings.ApplyModifiedPropertiesWithoutUndo();
        PlayerSettings.productName = "Roll-a-Ball";
        PlayerSettings.companyName = "Unity Learn Exercise";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 960;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.unitylearn.rollaball");

        if (!File.Exists(TmpFontPath))
        {
            var ugui = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
            string path = Path.Combine(ugui.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            AssetDatabase.ImportPackage(path, false);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("ROLL_A_BALL_PREPARED");
    }

    public static void CreateAndBuild()
    {
        CreateScene();
        BuildWindows();
    }

    public static void ApplyEnemyTriggerAndBuild()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject.Find("EnemyBody").GetComponent<CapsuleCollider>().isTrigger = true;
        EditorSceneManager.SaveScene(scene);
        BuildWindows();
    }

    public static void BuildWindows()
    {
        string output = Path.GetFullPath("../Roll-a-Ball-Windows/Roll-a-Ball.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
            throw new InvalidOperationException($"Build failed: {report.summary.result}, {report.summary.totalErrors} errors.");

        Debug.Log($"ROLL_A_BALL_BUILD_PASSED: {output} ({report.summary.totalErrors} errors)");
    }

    private static void CreateScene()
    {
        if (File.Exists(ScenePath))
            return;

        foreach (string folder in new[] { "Scenes", "Materials", "Prefabs", "Settings" })
            Directory.CreateDirectory("Assets/" + folder);

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        AddTag("PickUp");
        AddTag("Enemy");
        SetupPipeline();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 1. Floor, player, lighting, and materials.
        var floorMaterial = MakeMaterial("Arena Floor", new Color32(48, 74, 90, 255));
        var ballMaterial = MakeMaterial("Player", new Color32(114, 238, 190, 255));
        var wallsMaterial = MakeMaterial("Walls", new Color32(91, 117, 137, 255));
        var pickupMaterial = MakeMaterial("Gold", new Color32(255, 202, 55, 255));
        var enemyMaterial = MakeMaterial("Enemy", new Color32(244, 93, 102, 255));
        var staticMaterial = MakeMaterial("Static Obstacles", new Color32(112, 112, 147, 255));
        var boxMaterial = MakeMaterial("Dynamic Obstacles", new Color32(85, 162, 242, 255));

        var ground = Primitive(PrimitiveType.Plane, "Ground", Vector3.zero, new Vector3(2, 1, 2), floorMaterial);
        var sun = new GameObject("Directional Light", typeof(Light));
        sun.transform.rotation = Quaternion.Euler(49, -32, 0);
        var light = sun.GetComponent<Light>();
        light.type = LightType.Directional;
        light.color = Color.white;
        light.intensity = 1.3f;
        light.shadows = LightShadows.Soft;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.57f, 0.62f, 0.72f);

        var player = Primitive(PrimitiveType.Sphere, "Player", new Vector3(0, .5f, 0), Vector3.one, ballMaterial);
        player.tag = "Player";

        // 2. Rigidbody and input.
        var body = player.AddComponent<Rigidbody>();
        body.linearDamping = 1.4f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var input = player.AddComponent<PlayerInput>();
        input.actions = CreateInputActions();
        input.defaultActionMap = "Player";
        input.notificationBehavior = PlayerNotifications.SendMessages;
        var controller = player.AddComponent<PlayerController>();

        // 3. Camera with a constant follow offset.
        var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CameraController));
        camera.tag = "MainCamera";
        camera.transform.SetPositionAndRotation(new Vector3(0, 12.5f, -12.5f), Quaternion.Euler(44, 0, 0));
        var view = camera.GetComponent<Camera>();
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color32(22, 32, 47, 255);
        view.fieldOfView = 55f;
        camera.GetComponent<CameraController>().Configure(player.transform);

        // 4. Arena walls.
        var walls = new GameObject("Walls").transform;
        Cube("North Wall", new Vector3(0, .5f, 9.75f), new Vector3(20, 1, .5f), wallsMaterial, walls);
        Cube("South Wall", new Vector3(0, .5f, -9.75f), new Vector3(20, 1, .5f), wallsMaterial, walls);
        Cube("West Wall", new Vector3(-9.75f, .5f, 0), new Vector3(.5f, 1, 19), wallsMaterial, walls);
        Cube("East Wall", new Vector3(9.75f, .5f, 0), new Vector3(.5f, 1, 19), wallsMaterial, walls);

        // 5–6. Rotating pickup prefab and trigger detection.
        var pickup = Cube("PickUp", Vector3.zero, Vector3.one * .49f, pickupMaterial);
        pickup.tag = "PickUp";
        pickup.GetComponent<BoxCollider>().isTrigger = true;
        var pickupBody = pickup.AddComponent<Rigidbody>();
        pickupBody.useGravity = false;
        pickupBody.isKinematic = true;
        pickup.AddComponent<Rotator>();
        var pickupPrefab = PrefabUtility.SaveAsPrefabAsset(pickup, "Assets/Prefabs/PickUp.prefab");
        UnityEngine.Object.DestroyImmediate(pickup);

        var pickupRoot = new GameObject("PickUps").transform;
        const int pickupCount = 12;
        for (int i = 0; i < pickupCount; i++)
        {
            float angle = (i + .5f) * Mathf.PI * 2f / pickupCount;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(pickupPrefab, pickupRoot);
            instance.name = $"PickUp {i + 1:00}";
            instance.transform.SetPositionAndRotation(
                new Vector3(Mathf.Sin(angle) * 7.3f, .55f, Mathf.Cos(angle) * 7.3f),
                Quaternion.Euler(45, 45, 45));
        }

        // 7. Score and end-of-round UI.
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
        if (font == null)
            throw new InvalidOperationException($"TextMeshPro font asset missing at {TmpFontPath}.");

        var hud = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
        hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960, 720);
        var score = Label(hud.transform, font, "Count Text", new Vector2(0, 1),
            new Vector2(0, 1), new Vector2(24, -18), new Vector2(340, 54), 33, TextAlignmentOptions.MidlineLeft);
        var result = Label(hud.transform, font, "Result Text", new Vector2(.5f, .5f),
            new Vector2(.5f, .5f), Vector2.zero, new Vector2(560, 92), 64, TextAlignmentOptions.Center);
        result.text = "You Win!";
        result.gameObject.SetActive(false);

        // 8. Static geometry for the bake, plus movable carved obstacles.
        var obstacles = new GameObject("Static Obstacles").transform;
        Cube("Barrier A", new Vector3(-3.2f, .68f, 1.8f), new Vector3(1.2f, 1.36f, 3.4f), staticMaterial, obstacles);
        Cube("Barrier B", new Vector3(3, .6f, -2.1f), new Vector3(3.1f, 1.2f, 1.15f), staticMaterial, obstacles);
        var ramp = Cube("Ramp", new Vector3(2.8f, .55f, 3.25f), new Vector3(1.7f, .25f, 3.45f), staticMaterial, obstacles);
        ramp.transform.rotation = Quaternion.Euler(-20, 0, 0);

        var surface = ground.AddComponent<NavMeshSurface>();
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        if (surface.navMeshData == null || NavMesh.CalculateTriangulation().indices.Length == 0)
            throw new InvalidOperationException("The arena NavMesh did not bake.");
        AssetDatabase.CreateAsset(surface.navMeshData, "Assets/Scenes/ArenaNavMesh.asset");

        var enemy = new GameObject("Enemy");
        enemy.transform.position = new Vector3(0, 0, 8.7f);
        var enemyPhysics = enemy.AddComponent<Rigidbody>();
        enemyPhysics.isKinematic = true;
        enemyPhysics.useGravity = false;
        var agent = enemy.AddComponent<NavMeshAgent>();
        agent.radius = .45f;
        agent.height = 1.55f;
        agent.speed = 2.05f;
        agent.acceleration = 9f;
        agent.stoppingDistance = .1f;
        var enemyBody = Primitive(PrimitiveType.Capsule, "EnemyBody", enemy.transform.position + Vector3.up * .78f,
            new Vector3(.9f, .78f, .9f), enemyMaterial, enemy.transform);
        enemyBody.tag = "Enemy";
        enemyBody.GetComponent<CapsuleCollider>().isTrigger = true;
        enemy.AddComponent<EnemyMovement>().Configure(player.transform);
        controller.Configure(score, result, enemy, pickupCount);

        var box = Cube("DynamicBox", Vector3.zero, Vector3.one * .9f, boxMaterial);
        box.AddComponent<Rigidbody>().mass = .1f;
        var carving = box.AddComponent<NavMeshObstacle>();
        carving.shape = NavMeshObstacleShape.Box;
        carving.size = Vector3.one;
        carving.carving = true;
        var boxPrefab = PrefabUtility.SaveAsPrefabAsset(box, "Assets/Prefabs/DynamicBox.prefab");
        UnityEngine.Object.DestroyImmediate(box);

        var boxes = new GameObject("Dynamic Boxes").transform;
        foreach (var position in new[] { new Vector3(-4.9f, .46f, -3), new Vector3(4.7f, .46f, 1.2f), new Vector3(.8f, .46f, 5.35f) })
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(boxPrefab, boxes);
            instance.transform.position = position;
        }

        // 9. Saved entry scene for the standalone Windows build.
        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException("Could not save the arena scene.");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }

    private static void AddTag(string name)
    {
        var manager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = manager.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == name)
                return;

        int index = tags.arraySize++;
        tags.GetArrayElementAtIndex(index).stringValue = name;
        manager.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetupPipeline()
    {
        var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
        AssetDatabase.CreateAsset(renderer, "Assets/Settings/ArenaRenderer.asset");
        var pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
        var settings = new SerializedObject(pipeline);
        var renderers = settings.FindProperty("m_RendererDataList");
        renderers.arraySize = 1;
        renderers.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(pipeline, "Assets/Settings/ArenaPipeline.asset");
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
    }

    private static InputActionAsset CreateInputActions()
    {
        var actions = ScriptableObject.CreateInstance<InputActionAsset>();
        var map = actions.AddActionMap("Player");
        var move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        move.AddBinding("<Gamepad>/leftStick");
        AssetDatabase.CreateAsset(actions, "Assets/Settings/PlayerControls.asset");
        return actions;
    }

    private static Material MakeMaterial(string name, Color color)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        material.SetFloat("_Smoothness", .25f);
        AssetDatabase.CreateAsset(material, $"Assets/Materials/{name}.mat");
        return material;
    }

    private static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material, Transform parent = null)
        => Primitive(PrimitiveType.Cube, name, position, scale, material, parent);

    private static GameObject Primitive(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material, Transform parent = null)
    {
        var item = GameObject.CreatePrimitive(type);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.position = position;
        item.transform.localScale = scale;
        item.GetComponent<Renderer>().sharedMaterial = material;
        return item;
    }

    private static TextMeshProUGUI Label(Transform parent, TMP_FontAsset font, string name, Vector2 anchor,
        Vector2 pivot, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(parent, false);
        var rect = label.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var text = label.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.color = new Color32(245, 249, 255, 255);
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }
}
