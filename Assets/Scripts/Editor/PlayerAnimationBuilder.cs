using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Herramienta de editor: menú "Silk Garden > Build Player Animations".
// Trocea t_player_sheet en sprites de 32x32, crea los clips (anim_player_*) y el Animator Controller
// (ac_player_locomotion) y se los pone al jugador de la escena abierta.
public static class PlayerAnimationBuilder
{
    private const string SheetName = "t_player_sheet";
    private const string AnimationsFolder = "Assets/Art/Animations/Player";
    private const string ControllerPath = AnimationsFolder + "/ac_player_locomotion.controller";
    private const int CellSize = 32;
    private const float PixelsPerUnit = 16f;
    private const float MinSpeed = 0.1f;

    // Fila de la hoja (empezando por arriba), número de fotogramas, fotogramas por segundo y si se repite.
    private static readonly AnimationInfo[] Animations =
    {
        new AnimationInfo("idle", 0, 2, 3f, true),
        new AnimationInfo("run", 1, 5, 10f, true),
        new AnimationInfo("jump", 2, 2, 8f, false),
        new AnimationInfo("fall", 3, 2, 6f, true),
    };

    [MenuItem("Silk Garden/Build Player Animations")]
    public static void BuildFromMenu()
    {
        PlayerController player = Object.FindFirstObjectByType<PlayerController>();
        if (player == null)
        {
            EditorUtility.DisplayDialog("Silk Garden", "Abre primero la escena 01_SilkGarden (no encuentro al jugador).", "Vale");
            return;
        }

        if (ApplyTo(player.gameObject))
        {
            EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            EditorSceneManager.SaveScene(player.gameObject.scene);
            EditorUtility.DisplayDialog("Silk Garden", "Animaciones creadas y asignadas al jugador.", "¡Genial!");
        }
    }

    // También lo usa el montador de la escena. Devuelve false si no encuentra la hoja de sprites.
    public static bool ApplyTo(GameObject player)
    {
        string sheetPath = FindSheetPath();
        if (sheetPath == null)
        {
            Debug.LogWarning("No encuentro " + SheetName + ".png: el jugador se queda con la silueta.");
            return false;
        }

        SliceSheet(sheetPath);
        Dictionary<string, Sprite> sprites = LoadSprites(sheetPath);
        AnimatorController controller = CreateController(sprites);

        player.GetComponent<SpriteRenderer>().sprite = sprites["t_player_sheet_idle_0"];

        Animator animator = player.GetComponent<Animator>();
        if (animator == null)
        {
            animator = player.AddComponent<Animator>();
        }

        animator.runtimeAnimatorController = controller;

        if (player.GetComponent<PlayerAnimation>() == null)
        {
            player.AddComponent<PlayerAnimation>();
        }

        return true;
    }

    // ------------------------------------------------------------------ hoja de sprites

    private static string FindSheetPath()
    {
        foreach (string guid in AssetDatabase.FindAssets(SheetName + " t:Texture2D"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == SheetName)
            {
                return path;
            }
        }

        return null;
    }

    // Corta la hoja en celdas de 32x32 con el pivote en los pies (abajo en el centro).
    private static void SliceSheet(string sheetPath)
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(sheetPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();

        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);
        List<SpriteRect> rects = new List<SpriteRect>();
        List<SpriteNameFileIdPair> namePairs = new List<SpriteNameFileIdPair>();

        foreach (AnimationInfo info in Animations)
        {
            for (int frame = 0; frame < info.FrameCount; frame++)
            {
                // En Unity la Y del rectángulo empieza abajo; en la hoja las filas se cuentan desde arriba.
                float y = texture.height - (info.Row + 1) * CellSize;
                SpriteRect rect = new SpriteRect();
                rect.name = SheetName + "_" + info.Name + "_" + frame;
                rect.rect = new Rect(frame * CellSize, y, CellSize, CellSize);
                rect.alignment = SpriteAlignment.BottomCenter;
                rect.pivot = new Vector2(0.5f, 0f);
                rect.spriteID = GUID.Generate();
                rects.Add(rect);
                namePairs.Add(new SpriteNameFileIdPair(rect.name, rect.spriteID));
            }
        }

        SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
        factories.Init();
        ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
        dataProvider.InitSpriteEditorDataProvider();
        dataProvider.SetSpriteRects(rects.ToArray());
        dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(namePairs);
        dataProvider.Apply();
        importer.SaveAndReimport();
    }

    private static Dictionary<string, Sprite> LoadSprites(string sheetPath)
    {
        Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(sheetPath))
        {
            if (asset is Sprite sprite)
            {
                sprites[sprite.name] = sprite;
            }
        }

        return sprites;
    }

    // ------------------------------------------------------------------ clips y Animator

    private static AnimatorController CreateController(Dictionary<string, Sprite> sprites)
    {
        System.IO.Directory.CreateDirectory(AnimationsFolder);
        AssetDatabase.DeleteAsset(ControllerPath);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        Dictionary<string, AnimatorState> states = new Dictionary<string, AnimatorState>();
        foreach (AnimationInfo info in Animations)
        {
            AnimatorState state = stateMachine.AddState(ToPascalCase(info.Name));
            state.motion = CreateClip(info, sprites);
            states[info.Name] = state;
        }

        stateMachine.defaultState = states["idle"];
        AnimatorState idle = states["idle"];
        AnimatorState run = states["run"];
        AnimatorState jump = states["jump"];
        AnimatorState fall = states["fall"];

        // En el suelo: quieta <-> correr
        AddTransition(idle, run).AddCondition(AnimatorConditionMode.Greater, MinSpeed, "Speed");
        AddTransition(run, idle).AddCondition(AnimatorConditionMode.Less, MinSpeed, "Speed");

        // Del suelo al aire: subiendo = salto, bajando (al caer de un borde) = caída
        foreach (AnimatorState groundState in new[] { idle, run })
        {
            AnimatorStateTransition toJump = AddTransition(groundState, jump);
            toJump.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
            toJump.AddCondition(AnimatorConditionMode.Greater, MinSpeed, "VerticalSpeed");

            AnimatorStateTransition toFall = AddTransition(groundState, fall);
            toFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
            toFall.AddCondition(AnimatorConditionMode.Less, -MinSpeed, "VerticalSpeed");
        }

        // En el aire: al empezar a bajar pasa a caída; un rebote en una flor vuelve a salto
        AddTransition(jump, fall).AddCondition(AnimatorConditionMode.Less, 0f, "VerticalSpeed");
        AddTransition(fall, jump).AddCondition(AnimatorConditionMode.Greater, MinSpeed, "VerticalSpeed");

        // Al aterrizar
        foreach (AnimatorState airState in new[] { jump, fall })
        {
            AnimatorStateTransition toIdle = AddTransition(airState, idle);
            toIdle.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            toIdle.AddCondition(AnimatorConditionMode.Less, MinSpeed, "Speed");

            AnimatorStateTransition toRun = AddTransition(airState, run);
            toRun.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            toRun.AddCondition(AnimatorConditionMode.Greater, MinSpeed, "Speed");
        }

        AssetDatabase.SaveAssets();
        return controller;
    }

    // Transición inmediata: en pixel art no se mezclan fotogramas.
    private static AnimatorStateTransition AddTransition(AnimatorState from, AnimatorState to)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = 0f;
        return transition;
    }

    private static AnimationClip CreateClip(AnimationInfo info, Dictionary<string, Sprite> sprites)
    {
        AnimationClip clip = new AnimationClip();
        clip.frameRate = info.FramesPerSecond;

        // Un fotograma clave por sprite y uno final para que el último dure lo mismo que los demás.
        ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[info.FrameCount + 1];
        for (int frame = 0; frame <= info.FrameCount; frame++)
        {
            int spriteIndex = Mathf.Min(frame, info.FrameCount - 1);
            keyframes[frame].time = frame / info.FramesPerSecond;
            keyframes[frame].value = sprites[SheetName + "_" + info.Name + "_" + spriteIndex];
        }

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = info.IsLooping;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        string clipPath = AnimationsFolder + "/anim_player_" + info.Name + ".anim";
        AssetDatabase.DeleteAsset(clipPath);
        AssetDatabase.CreateAsset(clip, clipPath);
        return clip;
    }

    private static string ToPascalCase(string word)
    {
        return char.ToUpper(word[0]) + word.Substring(1);
    }

    private struct AnimationInfo
    {
        public readonly string Name;
        public readonly int Row;
        public readonly int FrameCount;
        public readonly float FramesPerSecond;
        public readonly bool IsLooping;

        public AnimationInfo(string name, int row, int frameCount, float framesPerSecond, bool isLooping)
        {
            Name = name;
            Row = row;
            FrameCount = frameCount;
            FramesPerSecond = framesPerSecond;
            IsLooping = isLooping;
        }
    }
}
