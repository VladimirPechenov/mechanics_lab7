using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Lab7SceneBuilder
{
    private const string ScenePath = "Assets/_Scenes/TerritoryScene.unity";
    private const string ScreenshotPath = "Reports/lab7_scene.png";

    [MenuItem("Lab7/Rebuild Territory Scene")]
    public static void RebuildTerritoryScene()
    {
        EnsureProjectFolders();
        EnsureTags("Enemy");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "TerritoryScene";

        Material groundMaterial = CreateMaterial("Ground_Mat", new Color(0.22f, 0.34f, 0.22f, 1f), false);
        Material playerMaterial = CreateMaterial("Player_Mat", new Color(0.1f, 0.42f, 1f, 1f), false);
        Material enemyMaterial = CreateMaterial("Enemy_Mat", new Color(0.95f, 0.16f, 0.12f, 1f), false);
        Material neutralZoneMaterial = CreateMaterial("Zone_Neutral_Mat", new Color(0.55f, 0.55f, 0.55f, 0.45f), true);

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(3.2f, 1f, 3.2f);
        ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;

        AddLighting();
        Camera mainCamera = CreatePlayer(playerMaterial);
        CreateTopDownOverviewCamera();

        CaptureZone[] zones = CreateZones(neutralZoneMaterial, mainCamera);
        CreateEnemy(enemyMaterial, zones);
        ResourceManager resourceManager = CreateOverlayHud(out GameObject winPanel, out Text winText);
        CreateGameManager(zones, resourceManager, winPanel, winText);
        BuildNavigationMesh();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    [MenuItem("Lab7/Capture Report Screenshot")]
    public static void CaptureReportScreenshot()
    {
        if (!File.Exists(ScenePath))
        {
            RebuildTerritoryScene();
        }

        EditorSceneManager.OpenScene(ScenePath);
        Camera camera = GameObject.Find("ReportCamera")?.GetComponent<Camera>() ?? Camera.main;
        if (camera == null)
        {
            Debug.LogError("No camera found for screenshot.");
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(ScreenshotPath));
        RenderTexture renderTexture = new RenderTexture(1600, 900, 24);
        Texture2D image = new Texture2D(1600, 900, TextureFormat.RGB24, false);

        camera.targetTexture = renderTexture;
        camera.Render();
        RenderTexture.active = renderTexture;
        image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        image.Apply();

        File.WriteAllBytes(ScreenshotPath, image.EncodeToPNG());

        camera.targetTexture = null;
        RenderTexture.active = null;
        Object.DestroyImmediate(image);
        Object.DestroyImmediate(renderTexture);
        AssetDatabase.Refresh();
    }

    private static void EnsureProjectFolders()
    {
        string[] folders =
        {
            "Assets/_Scripts",
            "Assets/_Prefabs",
            "Assets/_Scenes",
            "Assets/_Materials",
            "Assets/Editor",
            "Reports"
        };

        foreach (string folder in folders)
        {
            Directory.CreateDirectory(folder);
        }

        AssetDatabase.Refresh();
    }

    private static void EnsureTags(params string[] tags)
    {
        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tagsProperty = tagManager.FindProperty("tags");

        foreach (string tag in tags)
        {
            bool exists = false;
            for (int i = 0; i < tagsProperty.arraySize; i++)
            {
                if (tagsProperty.GetArrayElementAtIndex(i).stringValue == tag)
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                tagsProperty.InsertArrayElementAtIndex(tagsProperty.arraySize);
                tagsProperty.GetArrayElementAtIndex(tagsProperty.arraySize - 1).stringValue = tag;
            }
        }

        tagManager.ApplyModifiedProperties();
    }

    private static Material CreateMaterial(string name, Color color, bool transparent)
    {
        string path = $"Assets/_Materials/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.color = color;
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (transparent)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_AlphaClip", 0f);
            material.renderQueue = 3000;
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static void AddLighting()
    {
        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        lightObject.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.72f, 0.8f, 0.92f);
        RenderSettings.ambientEquatorColor = new Color(0.45f, 0.5f, 0.55f);
        RenderSettings.ambientGroundColor = new Color(0.2f, 0.24f, 0.2f);
    }

    private static Camera CreatePlayer(Material material)
    {
        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.tag = "Player";
        player.transform.position = new Vector3(-9f, 1f, -8f);
        player.GetComponent<Renderer>().sharedMaterial = material;

        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.45f;
        controller.center = Vector3.zero;

        GameObject cameraObject = new GameObject("PlayerCamera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(player.transform);
        cameraObject.transform.localPosition = new Vector3(0f, 0.75f, 0f);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 70f;
        cameraObject.AddComponent<AudioListener>();

        SimplePlayerController movement = player.AddComponent<SimplePlayerController>();
        movement.cameraPivot = cameraObject.transform;
        return camera;
    }

    private static void CreateTopDownOverviewCamera()
    {
        GameObject cameraObject = new GameObject("ReportCamera");
        cameraObject.transform.position = new Vector3(0f, 28f, 0f);
        cameraObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 15f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.42f, 0.47f, 0.52f);
        camera.cullingMask = ~(1 << LayerMask.NameToLayer("UI"));
        camera.enabled = false;
    }

    private static CaptureZone[] CreateZones(Material neutralZoneMaterial, Camera mainCamera)
    {
        Vector3[] positions =
        {
            new Vector3(-7f, 0f, 5f),
            new Vector3(7f, 0f, 5f),
            new Vector3(-5f, 0f, -5f),
            new Vector3(6f, 0f, -3f)
        };

        List<CaptureZone> zones = new List<CaptureZone>();
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject zoneObject = new GameObject($"CaptureZone_{i + 1}");
            zoneObject.transform.position = positions[i];

            SphereCollider trigger = zoneObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 3f;

            CaptureZone zone = zoneObject.AddComponent<CaptureZone>();
            zone.zoneName = $"Point {i + 1}";
            zone.captureTime = 5f;
            zone.pointsPerSecond = 10;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            visual.name = "ZoneVisual";
            visual.transform.SetParent(zoneObject.transform);
            visual.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            visual.transform.localScale = new Vector3(6f, 0.04f, 6f);
            visual.GetComponent<Renderer>().sharedMaterial = neutralZoneMaterial;
            Object.DestroyImmediate(visual.GetComponent<Collider>());

            CreateZoneWorldUi(zoneObject.transform, zone, mainCamera);
            zones.Add(zone);
        }

        return zones.ToArray();
    }

    private static void CreateZoneWorldUi(Transform parent, CaptureZone zone, Camera mainCamera)
    {
        GameObject canvasObject = new GameObject("ZoneCanvas", typeof(RectTransform));
        canvasObject.transform.SetParent(parent);
        canvasObject.transform.localPosition = new Vector3(0f, 2.8f, 0f);
        canvasObject.transform.localScale = Vector3.one * 0.012f;
        SetLayerRecursively(canvasObject, LayerMask.NameToLayer("UI"));

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = mainCamera;

        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(260f, 90f);

        ZoneUI zoneUi = canvasObject.AddComponent<ZoneUI>();
        zoneUi.zone = zone;
        zoneUi.mainCamera = mainCamera;

        Text label = CreateText("Label", canvasObject.transform, zone.zoneName, 20, TextAnchor.MiddleCenter, Color.white);
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 0.55f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        Slider slider = CreateSlider(canvasObject.transform);
        slider.value = zone.GetProgress();

        zoneUi.label = label;
        zoneUi.progressSlider = slider;
        zoneUi.fillImage = slider.fillRect.GetComponent<Image>();
    }

    private static Slider CreateSlider(Transform parent)
    {
        GameObject sliderObject = new GameObject("ProgressSlider", typeof(RectTransform));
        sliderObject.transform.SetParent(parent);
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.08f, 0.1f);
        sliderRect.anchorMax = new Vector2(0.92f, 0.45f);
        sliderRect.offsetMin = Vector2.zero;
        sliderRect.offsetMax = Vector2.zero;

        Slider slider = sliderObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.interactable = false;

        GameObject background = CreateUiImage("Background", sliderObject.transform, new Color(0f, 0f, 0f, 0.65f));
        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.offsetMin = Vector2.zero;
        backgroundRect.offsetMax = Vector2.zero;

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderObject.transform);
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        fillAreaRect.anchorMin = Vector2.zero;
        fillAreaRect.anchorMax = Vector2.one;
        fillAreaRect.offsetMin = new Vector2(6f, 6f);
        fillAreaRect.offsetMax = new Vector2(-6f, -6f);

        GameObject fill = CreateUiImage("Fill", fillArea.transform, Color.gray);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        slider.targetGraphic = fill.GetComponent<Image>();
        slider.fillRect = fillRect;
        return slider;
    }

    private static void CreateEnemy(Material material, CaptureZone[] zones)
    {
        GameObject enemy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        enemy.name = "Enemy";
        enemy.tag = "Enemy";
        enemy.transform.position = new Vector3(9f, 1f, 8f);
        enemy.GetComponent<Renderer>().sharedMaterial = material;

        NavMeshAgent agent = enemy.AddComponent<NavMeshAgent>();
        agent.speed = 3.2f;
        agent.angularSpeed = 360f;
        agent.acceleration = 8f;
        agent.stoppingDistance = 0.2f;

        EnemyAI ai = enemy.AddComponent<EnemyAI>();
        ai.zones = zones;
    }

    private static ResourceManager CreateOverlayHud(out GameObject winPanel, out Text winText)
    {
        GameObject canvasObject = new GameObject("HUD", typeof(RectTransform));
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObject.AddComponent<GraphicRaycaster>();

        Text playerText = CreateText("PlayerScore", canvasObject.transform, "Player: 0", 28, TextAnchor.UpperLeft, new Color(0.45f, 0.72f, 1f));
        SetOverlayRect(playerText.rectTransform, new Vector2(20f, -18f), new Vector2(300f, 44f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        Text enemyText = CreateText("EnemyScore", canvasObject.transform, "Enemy: 0", 28, TextAnchor.UpperRight, new Color(1f, 0.45f, 0.42f));
        SetOverlayRect(enemyText.rectTransform, new Vector2(-320f, -18f), new Vector2(300f, 44f), new Vector2(1f, 1f), new Vector2(1f, 1f));

        Text hintText = CreateText("Hint", canvasObject.transform, "WASD - move, Mouse - look, Shift - sprint", 20, TextAnchor.LowerCenter, Color.white);
        SetOverlayRect(hintText.rectTransform, new Vector2(-320f, 18f), new Vector2(640f, 36f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));

        winPanel = CreateUiImage("WinPanel", canvasObject.transform, new Color(0f, 0f, 0f, 0.75f));
        RectTransform panelRect = winPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.25f, 0.38f);
        panelRect.anchorMax = new Vector2(0.75f, 0.62f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        winText = CreateText("WinText", winPanel.transform, "", 36, TextAnchor.MiddleCenter, Color.white);
        RectTransform winRect = winText.rectTransform;
        winRect.anchorMin = Vector2.zero;
        winRect.anchorMax = Vector2.one;
        winRect.offsetMin = Vector2.zero;
        winRect.offsetMax = Vector2.zero;

        ResourceManager manager = canvasObject.AddComponent<ResourceManager>();
        manager.playerScoreText = playerText;
        manager.enemyScoreText = enemyText;
        return manager;
    }

    private static void CreateGameManager(CaptureZone[] zones, ResourceManager resourceManager, GameObject winPanel, Text winText)
    {
        GameObject gameManagerObject = new GameObject("GameManager");
        GameManager gameManager = gameManagerObject.AddComponent<GameManager>();
        gameManager.zones = zones;
        gameManager.resourceManager = resourceManager;
        gameManager.scoreToWin = 150;
        gameManager.winPanel = winPanel;
        gameManager.winText = winText;
    }

    private static Text CreateText(string name, Transform parent, string text, int size, TextAnchor alignment, Color color)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform));
        textObject.transform.SetParent(parent);

        Text uiText = textObject.AddComponent<Text>();
        uiText.text = text;
        uiText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        uiText.fontSize = size;
        uiText.alignment = alignment;
        uiText.color = color;
        uiText.horizontalOverflow = HorizontalWrapMode.Wrap;
        uiText.verticalOverflow = VerticalWrapMode.Overflow;
        return uiText;
    }

    private static GameObject CreateUiImage(string name, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform));
        imageObject.transform.SetParent(parent);
        Image image = imageObject.AddComponent<Image>();
        image.color = color;
        return imageObject;
    }

    private static void SetLayerRecursively(GameObject root, int layer)
    {
        if (layer < 0)
        {
            return;
        }

        root.layer = layer;
        foreach (Transform child in root.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }

    private static void SetOverlayRect(RectTransform rect, Vector2 position, Vector2 size, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void BuildNavigationMesh()
    {
        GameObject navMeshObject = new GameObject("NavMeshSurface");
        NavMeshSurface surface = navMeshObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.RenderMeshes;
        surface.BuildNavMesh();
    }
}
