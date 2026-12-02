using System;
using System.IO;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class HamsterSprintSetup
{
    private const string Arena = "Assets/Scenes/Roll-a-Ball.unity";
    private const string Menu = "Assets/Scenes/HamsterMenu.unity";
    private const string Art = "Assets/HamsterSprint/";
    private const int OccluderLayer = 8;

    private static readonly Color Ink = new Color32(20, 16, 36, 255);
    private static readonly Color Panel = new Color32(37, 32, 61, 255);
    private static readonly Color Edge = new Color32(74, 64, 108, 255);
    private static readonly Color White = new Color32(248, 241, 255, 255);
    private static readonly Color Muted = new Color32(186, 176, 213, 255);
    private static readonly Color Lavender = new Color32(187, 163, 255, 255);
    private static readonly Color Mint = new Color32(175, 245, 218, 255);
    private static readonly Color Orange = new Color32(255, 172, 114, 255);

    private static TMP_FontAsset font;
    private static Sprite rounded;
    private static AudioClip click;

    public static void Bake()
    {
        rounded = RoundSprite();
        font = LoadDisplayFont();
        click = RequireAsset<AudioClip>("click1.ogg");
        PlayerSettings.productName = "Hamster Sprint";
        PlayerSettings.companyName = "Hamster Sprint";
        PlayerSettings.bundleVersion = "3.2.0";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.hamstersprint.game");

        CreateMenu();
        UpdateArena();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(Menu, true),
            new EditorBuildSettingsScene(Arena, true)
        };
        AssetDatabase.SaveAssets();
        Debug.Log("HAMSTER_SPRINT_SCENES_READY");
    }

    [MenuItem("Hamster Sprint/Build Windows")]
    public static void Build()
    {
        string outputPath = Path.GetFullPath("../HamsterSprint-Windows/HamsterSprint.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { Menu, Arena },
            locationPathName = outputPath,
            target = BuildTarget.StandaloneWindows64
        });
        if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
            throw new InvalidOperationException($"Build failed: {report.summary.result} ({report.summary.totalErrors} errors).");

        File.Copy("Assets/HamsterSprint/Asset_Credits.txt", Path.Combine(Path.GetDirectoryName(outputPath), "Asset_Credits.txt"), true);
        File.Copy("Assets/HamsterSprint/SpaceGrotesk-OFL.txt", Path.Combine(Path.GetDirectoryName(outputPath), "SpaceGrotesk-OFL.txt"), true);
        Debug.Log($"HAMSTER_SPRINT_BUILD_PASSED: {report.summary.totalErrors} errors.");
    }

    private static void CreateMenu()
    {
        var hero = RequireAsset<Texture2D>("Hero.png");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Menu Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Ink;
        camera.cullingMask = 0;
        camera.eventMask = 0;
        AddEventSystem();

        var canvas = new GameObject("Main Menu Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        ConfigureCanvas(canvas);
        var screen = Center(canvas.transform, "Menu layout", 0, 0, 1280, 800);
        var brand = Box(screen, "Hamster mark", 90, 720, 52, 52, Panel);
        Picture(brand.rectTransform, "Twemoji hamster", RequireAsset<Texture2D>("HamsterIcon.png"), 0, 0, 33, 33);
        Label(screen, "Brand", "HAMSTER SPRINT", 251, 721, 246, 42, 19, White, true);

        Label(screen, "Title line 1", "Hamster", 308, 596, 484, 105, 107, White, true);
        Label(screen, "Title line 2", "Sprint.", 307, 507, 482, 108, 112, Lavender, true);
        Label(screen, "Summary", "Grab carrots. Beat the clock.", 300, 418, 474, 50, 24, Muted);
        var brandLine = Box(screen, "Accent", 100, 377, 72, 4, Mint);
        brandLine.raycastTarget = false;

        var trial = ActionButton(screen, "Time Trial", "Play Time Trial", "New map every 12 carrots", 288, 304, 440, 80, Mint, Ink);
        Picture(trial.transform, "Carrot icon", RequireAsset<Texture2D>("CarrotIcon.png"), 166, 0, 32, 32);
        var instructions = Box(screen, "Trial instructions", 288, 196, 440, 94, Panel);
        Label(instructions.transform, "Timing", "5 MIN START  /  CLOCK +10s", 0, 16, 384, 32, 20, Mint, true);
        Label(instructions.transform, "Pickup points", "1 point per carrot", 0, -17, 384, 27, 17, Muted);
        Label(screen, "Personal best", HamsterRun.BestLabel(), 219, 123, 300, 28, 17, Lavender, true);

        var quit = ActionButton(screen, "Quit", "Quit", null, 119, 71, 106, 38, Panel, Muted);
        Label(screen, "Controls", "WASD / ARROWS  ·  GAMEPAD", 333, 70, 284, 44, 17, Muted);
        LinkNavigation(trial, null, quit);
        LinkNavigation(quit, trial, null);

        var frame = Box(screen, "Hero frame", 904, 407, 624, 684, Lavender);
        var mask = Box(frame.transform, "Hero mask", 0, 0, 616, 676, White);
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        if (hero == null)
            throw new InvalidOperationException("Menu artwork is missing.");
        Picture(mask.transform, "Hamster ball artwork", hero, 0, 0, 616, 687);
        var footer = Box(mask.transform, "Objective caption", 0, -298, 547, 52, new Color32(26, 19, 49, 230));
        Picture(footer.transform, "Carrot icon", RequireAsset<Texture2D>("CarrotIcon.png"), -242, 0, 29, 29);
        Label(footer.transform, "Objective", "+1 POINT", -144, 0, 144, 38, 16, Mint, true);
        Label(footer.transform, "Enemy", "1 GUARD", 191, 0, 105, 38, 16, White, true, TextAlignmentOptions.MidlineRight);

        var menu = new GameObject("Hamster Menu", typeof(HamsterMenu));
        menu.GetComponent<HamsterMenu>().Configure(trial, quit,
            screen.Find("Personal best").GetComponent<TMP_Text>(), MakeAudio(menu));
        EditorSceneManager.SaveScene(scene, Menu);
    }

    private static void UpdateArena()
    {
        var scene = EditorSceneManager.OpenScene(Arena);
        var guard = GameObject.Find("Enemy").GetComponent<EnemyMovement>();
        var player = GameObject.FindWithTag("Player").GetComponent<PlayerController>();
        var canvas = GameObject.Find("Canvas");
        var score = canvas.GetComponentInChildren<TMP_Text>(true);
        foreach (var label in canvas.GetComponentsInChildren<TMP_Text>(true))
        {
            if (label.name == "Count Text")
                score = label;
        }
        score.transform.SetParent(canvas.transform, false);
        foreach (string oldPanel in new[] { "Game HUD", "Run Result" })
        {
            var previous = canvas.transform.Find(oldPanel);
            if (previous != null)
                UnityEngine.Object.DestroyImmediate(previous.gameObject);
        }

        var previousPickups = GameObject.Find("PickUps");
        if (previousPickups != null)
            previousPickups.SetActive(false);
        var previousRun = GameObject.Find("Hamster Run");
        if (previousRun != null)
            UnityEngine.Object.DestroyImmediate(previousRun);

        ConfigureCanvas(canvas);
        var screen = Center(canvas.transform, "Game HUD", 0, 0, 1280, 800);
        var stats = Box(screen, "Score card", 156, 731, 245, 82, Ink);
        Picture(stats.transform, "Twemoji carrot", RequireAsset<Texture2D>("CarrotIcon.png"), -88, 0, 38, 38);
        score.transform.SetParent(stats.transform, false);
        Place(score.rectTransform, 26, 0, 155, 53);
        score.alignment = TextAlignmentOptions.MidlineLeft;
        score.fontSize = 39;
        score.color = White;
        score.text = "0";

        var clockCard = Box(screen, "Mode card", 1109, 703, 260, 138, Ink);
        var mapLabel = Label(clockCard.transform, "Mode", "MAP 1  /  0/12", 0, 41, 215, 34, 20, Lavender, true, TextAlignmentOptions.Center);
        var timer = Label(clockCard.transform, "Timer", "05:00.0", 0, 1, 216, 47, 40, White, true, TextAlignmentOptions.Center);
        var record = Label(clockCard.transform, "Record", "BEST 0", 0, -43, 216, 30, 18, Mint, true, TextAlignmentOptions.Center);
        var tip = Box(screen, "Bonus card", 1109, 600, 190, 44, Panel);
        Label(tip.transform, "Time bonus", "+10s", 0, 0, 165, 38, 24, Mint, true, TextAlignmentOptions.Center);
        tip.gameObject.SetActive(false);
        var help = Box(screen, "Controls card", 640, 42, 360, 44, Ink);
        Label(help.transform, "Controls", "WASD / ARROWS   ·   ESC MENU", 0, 0, 335, 38, 16, Muted, true, TextAlignmentOptions.Center);

        var overlay = new GameObject("Run Result", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        overlay.transform.SetParent(canvas.transform, false);
        overlay.rectTransform.anchorMin = Vector2.zero;
        overlay.rectTransform.anchorMax = Vector2.one;
        overlay.rectTransform.sizeDelta = Vector2.zero;
        overlay.color = new Color32(12, 9, 26, 188);
        var result = Box(overlay.transform, "Result Card", 0, 15, 608, 358, Panel);
        Box(result.transform, "Result accent", 0, 119, 71, 4, Lavender);
        var resultTitle = Label(result.transform, "Result Title", "", 0, 74, 555, 78, 54, Mint, true, TextAlignmentOptions.Center);
        var resultDetail = Label(result.transform, "Result Detail", "", 0, -9, 520, 90, 22, White, true, TextAlignmentOptions.Center);
        var retry = ActionButton(result.transform, "Retry", "Retry", null, -120, -105, 212, 60, Mint, Ink);
        var menu = ActionButton(result.transform, "Menu", "Main Menu", null, 120, -105, 212, 60, Edge, White);
        LinkHorizontal(retry, menu);
        Label(result.transform, "Shortcuts", "R RETRY   ·   ESC MENU", 0, -154, 492, 29, 15, Muted, true, TextAlignmentOptions.Center);
        overlay.gameObject.SetActive(false);

        var runObject = new GameObject("Hamster Run", typeof(HamsterRun), typeof(TrialArena));
        var run = runObject.GetComponent<HamsterRun>();
        var arena = runObject.GetComponent<TrialArena>();
        var carrotPath = "Assets/Prefabs/PickUp.prefab";
        var contents = PrefabUtility.LoadPrefabContents(carrotPath);
        if (contents.GetComponent<TrialPickup>() == null)
        {
            contents.AddComponent<TrialPickup>();
            PrefabUtility.SaveAsPrefabAsset(contents, carrotPath);
        }
        PrefabUtility.UnloadPrefabContents(contents);
        var carrot = AssetDatabase.LoadAssetAtPath<GameObject>(carrotPath).GetComponent<TrialPickup>();
        arena.Configure(GameObject.Find("Ground").GetComponent<NavMeshSurface>(),
            GameObject.Find("Static Obstacles").transform, GameObject.Find("Dynamic Boxes").transform,
            player.transform, guard.transform, carrot, CreateClock(), 1 << OccluderLayer);
        run.Configure(score, mapLabel, timer, record, tip.gameObject, overlay.gameObject, resultTitle, resultDetail, retry, menu,
            guard, player, arena, MakeAudio(runObject));
        player.SetRun(run);

        EditorSceneManager.SaveScene(scene);
    }

    private static TrialPickup CreateClock()
    {
        const string path = "Assets/Prefabs/TimeBonus.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab != null)
            return prefab.GetComponent<TrialPickup>();

        var shell = ClockMaterial("Clock Mint", Mint);
        var face = ClockMaterial("Clock Face", Ink);
        var clock = new GameObject("Time Bonus", typeof(TrialPickup), typeof(SphereCollider));
        var trigger = clock.GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = .43f;
        clock.GetComponent<TrialPickup>().SetTimeBonus();

        ClockShape(PrimitiveType.Cylinder, clock.transform, shell, Vector3.zero, new Vector3(.82f, .095f, .82f));
        ClockShape(PrimitiveType.Cylinder, clock.transform, face, Vector3.up * .105f, new Vector3(.64f, .025f, .64f));
        ClockShape(PrimitiveType.Cube, clock.transform, shell, new Vector3(0, .147f, .093f), new Vector3(.048f, .028f, .23f));
        ClockShape(PrimitiveType.Cube, clock.transform, shell, new Vector3(.086f, .147f, 0), new Vector3(.19f, .028f, .048f));
        ClockShape(PrimitiveType.Cube, clock.transform, shell, new Vector3(0, 0, .425f), new Vector3(.21f, .12f, .15f));
        prefab = PrefabUtility.SaveAsPrefabAsset(clock, path);
        UnityEngine.Object.DestroyImmediate(clock);
        return prefab.GetComponent<TrialPickup>();
    }

    private static Material ClockMaterial(string name, Color color)
    {
        var path = Art + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
            return material;

        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void ClockShape(PrimitiveType shape, Transform parent, Material material, Vector3 position, Vector3 size)
    {
        var visual = GameObject.CreatePrimitive(shape);
        UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
        visual.transform.SetParent(parent, false);
        visual.transform.localPosition = position;
        visual.transform.localScale = size;
        visual.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static void ConfigureCanvas(GameObject canvas)
    {
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(1280, 800);
        if (canvas.GetComponent<GraphicRaycaster>() == null)
            canvas.AddComponent<GraphicRaycaster>();
    }

    private static void AddEventSystem() =>
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

    private static AudioSource MakeAudio(GameObject host)
    {
        var source = host.AddComponent<AudioSource>();
        source.clip = click;
        source.playOnAwake = false;
        source.volume = .5f;
        return source;
    }

    private static void LinkNavigation(Button button, Button previous, Button next)
    {
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnUp = previous;
        navigation.selectOnDown = next;
        button.navigation = navigation;
    }

    private static void LinkHorizontal(Button left, Button right)
    {
        left.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = right };
        right.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left };
    }

    private static Button ActionButton(Transform parent, string name, string title, string detail,
        float x, float y, float w, float h, Color background, Color foreground)
    {
        var image = Box(parent, name, x, y, w, h, Color.white);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = background;
        colors.selectedColor = Color.Lerp(background, Lavender, .35f);
        colors.highlightedColor = Color.Lerp(background, White, .25f);
        colors.pressedColor = Color.Lerp(background, Ink, .2f);
        button.colors = colors;
        if (detail == null)
        {
            Label(image.transform, "Button title", title, 0, 0, w - 24, h, h < 48 ? 17 : 22, foreground, true, TextAlignmentOptions.Center);
        }
        else
        {
            Label(image.transform, "Button title", title, -w / 2 + 25, 14, w - 70, 31, 26, foreground, true);
            Label(image.transform, "Button description", detail, -w / 2 + 25, -17, w - 68, 27, 17, foreground);
        }

        return button;
    }

    private static RectTransform Center(Transform parent, string name, float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        Place(rect, x, y, width, height);
        return rect;
    }

    // Screen coordinates for the 1280 × 800 composition, local offsets inside cards.
    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        if (rect.parent.name is "Menu layout" or "Game HUD")
        {
            x -= 640;
            y -= 400;
        }
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static Image Box(Transform parent, string name, float x, float y, float width, float height, Color color)
    {
        var rect = Center(parent, name, x, y, width, height);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.color = color;
        return image;
    }

    private static RawImage Picture(Transform parent, string name, Texture texture, float x, float y, float width, float height)
    {
        var image = Center(parent, name, x, y, width, height).gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Label(Transform parent, string name, string content, float x, float y,
        float width, float height, int size, Color color, bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        var rect = Center(parent, name, x, y, width, height);
        if (parent.GetComponent<Button>() != null && alignment == TextAlignmentOptions.MidlineLeft)
        {
            rect.pivot = new Vector2(0, .5f);
            rect.anchoredPosition = new Vector2(x, y);
        }
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.font = font;
        text.fontSize = size;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.color = color;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    private static Sprite RoundSprite()
    {
        const string path = Art + "RoundedUI.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null)
            return existing;

        const int size = 64;
        const float radius = 22f;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.name = "Rounded UI Texture";
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Max(0, Mathf.Abs(x + .5f - 32f) - (32f - radius));
            float dy = Mathf.Max(0, Mathf.Abs(y + .5f - 32f) - (32f - radius));
            byte alpha = (byte)(255f * Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy)));
            pixels[y * size + x] = new Color32(255, 255, 255, alpha);
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(23, 23, 23, 23));
        sprite.name = "Rounded UI";
        AssetDatabase.CreateAsset(texture, path);
        AssetDatabase.AddObjectToAsset(sprite, texture);
        return sprite;
    }

    private static TMP_FontAsset LoadDisplayFont()
    {
        const string path = Art + "SpaceGrotesk SDF.asset";
        var current = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (current != null)
        {
            if (!current.HasCharacter('+'))
            {
                current.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                current.TryAddCharacters("+");
                current.atlasPopulationMode = AtlasPopulationMode.Static;
                EditorUtility.SetDirty(current);
                EditorUtility.SetDirty(current.atlasTexture);
            }
            return current;
        }

        var source = RequireAsset<Font>("SpaceGrotesk.ttf");
        var created = TMP_FontAsset.CreateFontAsset(source, 84, 8, GlyphRenderMode.SDFAA, 1024, 1024,
            AtlasPopulationMode.Dynamic, false);
        if (created == null)
            throw new InvalidOperationException("Could not create the Space Grotesk font atlas.");
        created.name = "Space Grotesk SDF";
        created.TryAddCharacters(" !+./:-0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz·");
        created.atlasPopulationMode = AtlasPopulationMode.Static;
        AssetDatabase.CreateAsset(created, path);
        AssetDatabase.AddObjectToAsset(created.atlasTexture, created);
        AssetDatabase.AddObjectToAsset(created.material, created);
        return created;
    }

    private static T RequireAsset<T>(string name) where T : UnityEngine.Object
        => AssetDatabase.LoadAssetAtPath<T>(Art + name) ?? throw new InvalidOperationException($"Missing {name}.");

}
