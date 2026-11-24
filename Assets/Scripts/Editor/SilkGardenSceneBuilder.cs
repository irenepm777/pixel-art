using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Herramienta de editor: menú "Silk Garden > Build Scene".
// Configura los sprites como pixel art y monta la escena jugable a partir del JSON del nivel.
// No forma parte del juego: solo ahorra colocar a mano colliders, capas y objetos.
public static class SilkGardenSceneBuilder
{
    private const float PixelsPerUnit = 16f;
    private const float ViewHeightPixels = 360f;   // resolución base 640x360, como en Blasphemous
    private const string GroundLayerName = "Ground";
    private const string LevelDataName = "level01_silk_garden";
    private const string ReferenceSpriteName = "t_bg_far";
    private const string MaterialsFolder = "Assets/Art/Materials";
    private const string SceneFolder = "Assets/Scenes/01_SilkGarden";
    private const string ScenePath = SceneFolder + "/01_SilkGarden.unity";
    private const string PlayerSprite = "t_player_silhouette";

    // Se buscan al empezar, por si las carpetas no han quedado exactamente donde se esperaba.
    private static string _spritesFolder;

    [MenuItem("Silk Garden/Build Scene")]
    public static void BuildScene()
    {
        string levelDataPath = FindAssetPath(LevelDataName, "TextAsset");
        string referenceSpritePath = FindAssetPath(ReferenceSpriteName, "Texture2D");
        if (levelDataPath == null || referenceSpritePath == null)
        {
            EditorUtility.DisplayDialog("Silk Garden",
                "No encuentro " + LevelDataName + ".json o " + ReferenceSpriteName + ".png en el proyecto.\n\n" +
                "Comprueba en la ventana Project que están dentro de Assets y que no hay errores en la Console.",
                "Vale");
            return;
        }

        if (levelDataPath.StartsWith("Assets/Assets/"))
        {
            Debug.LogWarning("La carpeta Assets del zip ha quedado dentro de tu Assets (Assets/Assets). " +
                             "Funciona igual, pero conviene mover su contenido un nivel arriba.");
        }

        _spritesFolder = System.IO.Path.GetDirectoryName(referenceSpritePath).Replace('\\', '/');
        TextAsset levelJson = AssetDatabase.LoadAssetAtPath<TextAsset>(levelDataPath);

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        LevelData data = JsonUtility.FromJson<LevelData>(levelJson.text);
        int groundLayer = EnsureLayer(GroundLayerName);
        ConfigureAllSprites(data);
        Material spriteMaterial = GetOrCreateSpriteMaterial();

        UnityEngine.SceneManagement.Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Transform level = new GameObject("Level").transform;
        CreateBackgroundsAndDecor(data, level, spriteMaterial);
        CreateColliders(data, level, groundLayer);
        GameObject goalMessage = CreateUserInterface();
        CreateGoal(data, level, goalMessage);
        CreateTrampolines(data, level, spriteMaterial, groundLayer);
        CreateCheckpoints(data, level);
        Transform player = CreatePlayer(data, spriteMaterial, groundLayer);
        CreateCamera(data, player);

        System.IO.Directory.CreateDirectory(SceneFolder);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuild(ScenePath);

        EditorUtility.DisplayDialog("Silk Garden",
            "Escena guardada en " + ScenePath + ".\n\nPon la vista Game en 16:9 (1920x1080) y dale a Play.", "¡Genial!");
    }

    // ------------------------------------------------------------------ objetos de la escena

    private static void CreateBackgroundsAndDecor(LevelData data, Transform level, Material spriteMaterial)
    {
        Transform layers = CreateChild("Layers", level);
        Vector2 levelCenter = new Vector2(data.width / 2f, data.height / 2f);

        foreach (LayerInfo layer in data.layers)
        {
            GameObject layerObject = CreateSpriteObject(ToPascalCase(layer.file), layers, layer.file, layer.order, spriteMaterial);
            if (layer.parallax > 0f)
            {
                Parallax parallax = layerObject.AddComponent<Parallax>();
                SetField(parallax, "_factor", layer.parallax);
                SetField(parallax, "_referencePoint", levelCenter);
            }
        }
    }

    private static void CreateColliders(LevelData data, Transform level, int groundLayer)
    {
        Transform colliders = CreateChild("Colliders", level);

        for (int i = 0; i < data.terrain.Length; i++)
        {
            GameObject ground = CreateChild("Ground" + (i + 1).ToString("00"), colliders).gameObject;
            ground.layer = groundLayer;
            ground.AddComponent<PolygonCollider2D>().points = data.terrain[i].points;
        }

        foreach (PointList path in data.oneWay)
        {
            // Lomo del dragón: plataforma de un solo sentido (se atraviesa saltando desde abajo).
            GameObject dragonBack = CreateChild("DragonBackPlatform", colliders).gameObject;
            dragonBack.layer = groundLayer;
            EdgeCollider2D edge = dragonBack.AddComponent<EdgeCollider2D>();
            edge.points = path.points;
            edge.usedByEffector = true;
            dragonBack.AddComponent<PlatformEffector2D>().useOneWay = true;
        }

        // Paredes invisibles en los bordes (en la capa Default para que no cuenten como suelo).
        Vector2 wallSize = new Vector2(1f, data.height * 3f);
        CreateBox("LeftWall", colliders, new Vector2(-0.5f, data.height), wallSize, false);
        CreateBox("RightWall", colliders, new Vector2(data.width + 0.5f, data.height), wallSize, false);

        for (int i = 0; i < data.killZones.Length; i++)
        {
            RectInfo zone = data.killZones[i];
            CreateBox("KillZone" + (i + 1).ToString("00"), colliders, zone.Center, zone.Size, true).AddComponent<KillZone>();
        }
    }

    private static void CreateGoal(LevelData data, Transform level, GameObject goalMessage)
    {
        Goal goal = CreateBox("GazeboGoal", level, data.goal.Center, data.goal.Size, true).AddComponent<Goal>();
        SetField(goal, "_goalMessage", goalMessage);
    }

    private static void CreateTrampolines(LevelData data, Transform level, Material spriteMaterial, int groundLayer)
    {
        Transform trampolines = CreateChild("Trampolines", level);

        foreach (TrampolineInfo info in data.trampolines)
        {
            GameObject flower = CreateSpriteObject(ToPascalCase(info.sprite), trampolines, info.sprite, data.flowerOrder, spriteMaterial);
            flower.transform.position = info.pos;

            GameObject pad = CreateBox(ToPascalCase(info.sprite) + "Pad", trampolines, info.top.Center, info.top.Size, false);
            pad.layer = groundLayer;
            pad.GetComponent<BoxCollider2D>().usedByEffector = true;
            pad.AddComponent<PlatformEffector2D>().useOneWay = true;

            Trampoline trampoline = pad.AddComponent<Trampoline>();
            SetField(trampoline, "_bounceSpeed", info.bounce);
            SetField(trampoline, "_flowerSprite", flower.transform);
        }
    }

    private static void CreateCheckpoints(LevelData data, Transform level)
    {
        Transform checkpoints = CreateChild("Checkpoints", level);

        // El primero es la salida: el jugador ya empieza en él.
        for (int i = 1; i < data.checkpoints.Length; i++)
        {
            GameObject checkpoint = CreateChild("Checkpoint" + i.ToString("00"), checkpoints).gameObject;
            checkpoint.transform.position = data.checkpoints[i];
            BoxCollider2D trigger = checkpoint.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1f, 6f);
            trigger.offset = new Vector2(0f, 3f);
            checkpoint.AddComponent<Checkpoint>();
        }
    }

    private static Transform CreatePlayer(LevelData data, Material spriteMaterial, int groundLayer)
    {
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = data.spawn;

        SpriteRenderer spriteRenderer = player.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = LoadSprite(PlayerSprite);
        spriteRenderer.sortingOrder = data.playerOrder;
        spriteRenderer.sharedMaterial = spriteMaterial;

        Rigidbody2D body = player.AddComponent<Rigidbody2D>();
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.sharedMaterial = GetOrCreateNoFrictionMaterial();

        // Cápsula: sube las cuestas con suavidad y no se engancha en las esquinas.
        CapsuleCollider2D capsule = player.AddComponent<CapsuleCollider2D>();
        capsule.size = new Vector2(10f / PixelsPerUnit, 28f / PixelsPerUnit);
        capsule.offset = new Vector2(0f, 14f / PixelsPerUnit + 0.01f);

        Transform groundCheck = CreateChild("GroundCheck", player.transform);
        groundCheck.localPosition = Vector3.zero;

        PlayerController controller = player.AddComponent<PlayerController>();
        SetField(controller, "_groundCheck", groundCheck);
        SetLayerMaskField(controller, "_groundLayer", 1 << groundLayer);
        player.AddComponent<PlayerRespawn>();

        // Si ya existe la hoja de animación del personaje, se usa en lugar de la silueta.
        PlayerAnimationBuilder.ApplyTo(player);

        return player.transform;
    }

    private static void CreateCamera(LevelData data, Transform player)
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(data.spawn.x, data.spawn.y, -10f);

        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = ViewHeightPixels / 2f / PixelsPerUnit;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(0xcd, 0xbd, 0xe9, 0xff);
        cameraObject.AddComponent<AudioListener>();

        CameraFollow follow = cameraObject.AddComponent<CameraFollow>();
        SetField(follow, "_target", player);
        SetField(follow, "_levelBounds", new Rect(0f, 0f, data.width, data.height));
    }

    private static GameObject CreateUserInterface()
    {
        GameObject canvasObject = new GameObject("UICanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(640f, 360f);

        GameObject controlsHint = CreateText("ControlsHint", canvasObject.transform,
            "A / D o flechas: moverse   ·   Espacio: saltar   ·   R: volver al punto de control",
            12, new Vector2(0f, -16f), TextAnchor.UpperCenter);
        controlsHint.AddComponent<HideAfterDelay>();

        GameObject goalMessage = CreateText("GoalMessage", canvasObject.transform,
            "¡Has llegado a la glorieta!\nPulsa R para volver a empezar", 22, new Vector2(0f, 60f), TextAnchor.MiddleCenter);
        goalMessage.SetActive(false);
        return goalMessage;
    }

    // ------------------------------------------------------------------ utilidades

    private static Transform CreateChild(string name, Transform parent)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent, false);
        return child.transform;
    }

    private static GameObject CreateSpriteObject(string name, Transform parent, string spriteFile, int order, Material material)
    {
        GameObject spriteObject = CreateChild(name, parent).gameObject;
        SpriteRenderer spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = LoadSprite(spriteFile);
        spriteRenderer.sortingOrder = order;
        spriteRenderer.sharedMaterial = material;
        return spriteObject;
    }

    private static GameObject CreateBox(string name, Transform parent, Vector2 center, Vector2 size, bool isTrigger)
    {
        GameObject box = CreateChild(name, parent).gameObject;
        box.transform.position = center;
        BoxCollider2D collider = box.AddComponent<BoxCollider2D>();
        collider.size = size;
        collider.isTrigger = isTrigger;
        return box;
    }

    private static GameObject CreateText(string name, Transform parent, string message, int fontSize,
                                         Vector2 position, TextAnchor anchor)
    {
        GameObject textObject = CreateChild(name, parent).gameObject;
        Text text = textObject.AddComponent<Text>();
        text.text = message;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        textObject.AddComponent<Shadow>().effectColor = new Color32(0x3a, 0x2e, 0x5a, 0xff);

        RectTransform rect = text.rectTransform;
        Vector2 anchorPoint = anchor == TextAnchor.UpperCenter ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0.5f);
        rect.anchorMin = anchorPoint;
        rect.anchorMax = anchorPoint;
        rect.sizeDelta = new Vector2(620f, 80f);
        rect.anchoredPosition = position;
        return textObject;
    }

    private static void ConfigureAllSprites(LevelData data)
    {
        foreach (LayerInfo layer in data.layers)
        {
            ConfigureSprite(layer.file, SpriteAlignment.BottomLeft);
        }

        foreach (TrampolineInfo trampoline in data.trampolines)
        {
            ConfigureSprite(trampoline.sprite, SpriteAlignment.BottomLeft);
        }

        ConfigureSprite(PlayerSprite, SpriteAlignment.BottomCenter);
    }

    // Ajustes de importación para pixel art: 16 px por unidad, sin filtrado ni compresión.
    private static void ConfigureSprite(string fileName, SpriteAlignment pivot)
    {
        string path = _spritesFolder + "/" + fileName + ".png";
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("No encuentro el sprite " + path);
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)pivot;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }

    private static Sprite LoadSprite(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(_spritesFolder + "/" + fileName + ".png");
    }

    // Material sin iluminación: los colores del pixel art se ven tal cual aunque no haya luces 2D.
    private static Material GetOrCreateSpriteMaterial()
    {
        string path = MaterialsFolder + "/m_sprite_unlit.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
        {
            return material;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        System.IO.Directory.CreateDirectory(MaterialsFolder);
        material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // Sin fricción, como en el tutorial: el jugador no se queda pegado a las paredes al saltar.
    private static PhysicsMaterial2D GetOrCreateNoFrictionMaterial()
    {
        string path = MaterialsFolder + "/m_no_friction.physicsMaterial2D";
        PhysicsMaterial2D material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (material != null)
        {
            return material;
        }

        System.IO.Directory.CreateDirectory(MaterialsFolder);
        material = new PhysicsMaterial2D("m_no_friction");
        material.friction = 0f;
        material.bounciness = 0f;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // Crea la capa en Project Settings > Tags and Layers si todavía no existe.
    private static int EnsureLayer(string layerName)
    {
        int existingLayer = LayerMask.NameToLayer(layerName);
        if (existingLayer != -1)
        {
            return existingLayer;
        }

        SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        for (int i = 6; i < layers.arraySize; i++)
        {
            SerializedProperty layer = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(layer.stringValue))
            {
                layer.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                return i;
            }
        }

        Debug.LogWarning("No quedan capas libres para " + layerName + "; se usa Default.");
        return 0;
    }

    // Busca un asset por su nombre exacto en todo el proyecto y devuelve su ruta (o null).
    private static string FindAssetPath(string assetName, string assetType)
    {
        string[] guids = AssetDatabase.FindAssets(assetName + " t:" + assetType);
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == assetName)
            {
                return path;
            }
        }

        return null;
    }

    private static void AddSceneToBuild(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool isAlreadyAdded = scenes.Exists(scene => scene.path == scenePath);
        if (!isAlreadyAdded)
        {
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }

    // t_bg_far -> BgFar (nombres de objetos en PascalCase).
    private static string ToPascalCase(string fileName)
    {
        string[] words = fileName.Split('_');
        string result = "";
        for (int i = 1; i < words.Length; i++)
        {
            result += char.ToUpper(words[i][0]) + words[i].Substring(1);
        }

        return result;
    }

    // Los campos de los componentes son privados ([SerializeField]): se rellenan como lo haría el Inspector.
    private static void SetField(Component component, string fieldName, float value)
    {
        SerializedObject serialized = new SerializedObject(component);
        serialized.FindProperty(fieldName).floatValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetField(Component component, string fieldName, Vector2 value)
    {
        SerializedObject serialized = new SerializedObject(component);
        serialized.FindProperty(fieldName).vector2Value = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetField(Component component, string fieldName, Rect value)
    {
        SerializedObject serialized = new SerializedObject(component);
        serialized.FindProperty(fieldName).rectValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetField(Component component, string fieldName, Object value)
    {
        SerializedObject serialized = new SerializedObject(component);
        serialized.FindProperty(fieldName).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetLayerMaskField(Component component, string fieldName, int mask)
    {
        SerializedObject serialized = new SerializedObject(component);
        serialized.FindProperty(fieldName).intValue = mask;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
