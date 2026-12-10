using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CreateCharacterAnimators
{
    private const string Folder = "Assets/Animations/Characters";

    [MenuItem("Tools/Create Character Animators")]
    public static void Generate()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/Animations", "Characters");

        AnimationClip playerIdle = CreateLoopClip(
            "Player_Idle",
            "Assets/Sprites/Animação_Salva/Stand/Salva_Anim_Stand_240x480.PNG",
            12f,
            true);
        AnimationClip playerWalk = CreateLoopClip(
            "Player_Walk",
            "Assets/Sprites/Animação_Salva/Walk/Salva_Anim_Walk_240x480.PNG",
            12f,
            true);
        RuntimeAnimatorController playerController =
            CreateController("Player", playerIdle, playerWalk);

        AnimationClip guardIdle = CreateFrameClip(
            "Guard_Idle",
            "Assets/Sprites/Animação_Soldado/soldado_walk.PNG",
            "soldado_walk_25",
            10f);
        AnimationClip guardWalk = CreateLoopClip(
            "Guard_Walk",
            "Assets/Sprites/Animação_Soldado/soldado_walk.PNG",
            10f,
            true);
        AnimationClip guardStop = CreateTailClip(
            "Guard_Stop",
            "Assets/Sprites/Animação_Soldado/soldado_walk.PNG",
            10f,
            4);
        RuntimeAnimatorController guardController =
            CreateController("Guard", guardIdle, guardWalk, guardStop);

        ConfigureScene("Assets/Scenes/Room1.unity", "Player", "Pivot", playerController);
        ConfigureScene("Assets/Scenes/Room2.unity", "Player", "Pivot", playerController);
        ConfigureScene("Assets/Scenes/Room1.unity", "Guard", "Square", guardController);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Created and assigned player and guard Animator animations.");
    }

    private static Sprite[] LoadSprites(string texturePath)
    {
        return AssetDatabase.LoadAllAssetsAtPath(texturePath)
            .OfType<Sprite>()
            .OrderBy(sprite =>
            {
                int separatorIndex = sprite.name.LastIndexOf('_');
                if (separatorIndex < 0)
                    return 0;
                return int.TryParse(sprite.name.Substring(separatorIndex + 1), out int index)
                    ? index
                    : 0;
            })
            .ToArray();
    }

    private static AnimationClip CreateLoopClip(
        string clipName,
        string texturePath,
        float framesPerSecond,
        bool loop)
    {
        Sprite[] sprites = LoadSprites(texturePath);
        if (sprites.Length == 0)
            throw new Exception("No sprites found for " + texturePath);

        if (!loop)
            sprites = sprites.Take(1).ToArray();

        return CreateClip(clipName, sprites, framesPerSecond, loop);
    }

    private static AnimationClip CreateTailClip(
        string clipName,
        string texturePath,
        float framesPerSecond,
        int frameCount)
    {
        Sprite[] sprites = LoadSprites(texturePath);
        if (sprites.Length < frameCount)
            throw new Exception($"Expected at least {frameCount} sprites in {texturePath}.");

        Sprite[] finalFrames = sprites.Skip(sprites.Length - frameCount).ToArray();
        return CreateClip(clipName, finalFrames, framesPerSecond, false);
    }

    private static AnimationClip CreateFrameClip(
        string clipName,
        string texturePath,
        string frameName,
        float framesPerSecond)
    {
        Sprite sprite = LoadSprites(texturePath)
            .FirstOrDefault(candidate => candidate.name == frameName);
        if (sprite == null)
            throw new Exception($"Could not find sprite '{frameName}' in {texturePath}.");

        return CreateClip(clipName, new[] { sprite }, framesPerSecond, false);
    }

    private static AnimationClip CreateClip(
        string clipName,
        Sprite[] sprites,
        float framesPerSecond,
        bool loop)
    {
        AnimationClip clip =
            AssetDatabase.LoadAssetAtPath<AnimationClip>($"{Folder}/{clipName}.anim");
        if (clip == null)
        {
            clip = new AnimationClip { name = clipName, frameRate = framesPerSecond };
            AssetDatabase.CreateAsset(clip, $"{Folder}/{clipName}.anim");
        }

        EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(
            "",
            typeof(SpriteRenderer),
            "m_Sprite");
        ObjectReferenceKeyframe[] keyframes = sprites
            .Select((sprite, index) => new ObjectReferenceKeyframe
            {
                time = index / framesPerSecond,
                value = sprite
            })
            .ToArray();
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static RuntimeAnimatorController CreateController(
        string prefix,
        AnimationClip idleClip,
        AnimationClip walkClip,
        AnimationClip stopClip = null)
    {
        string controllerPath = $"{Folder}/{prefix}.controller";
        AnimatorController controller =
            AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        if (!controller.parameters.Any(parameter => parameter.name == "IsWalking"))
            controller.AddParameter("IsWalking", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in stateMachine.states.ToArray())
            stateMachine.RemoveState(child.state);

        AnimatorState idle = stateMachine.AddState(prefix + "_Idle");
        AnimatorState walk = stateMachine.AddState(prefix + "_Walk");
        AnimatorState stop = stopClip != null
            ? stateMachine.AddState(prefix + "_Stop")
            : null;
        idle.motion = idleClip;
        walk.motion = walkClip;
        if (stop != null)
            stop.motion = stopClip;
        stateMachine.defaultState = idle;

        AnimatorStateTransition toWalk = idle.AddTransition(walk);
        toWalk.hasExitTime = false;
        toWalk.duration = 0f;
        toWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsWalking");

        AnimatorStateTransition toStop = walk.AddTransition(stop ?? idle);
        toStop.hasExitTime = false;
        toStop.duration = 0f;
        toStop.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsWalking");

        if (stop != null)
        {
            AnimatorStateTransition stopToWalk = stop.AddTransition(walk);
            stopToWalk.hasExitTime = false;
            stopToWalk.duration = 0f;
            stopToWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsWalking");
        }

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static void ConfigureScene(
        string scenePath,
        string rootName,
        string rendererObjectName,
        RuntimeAnimatorController controller)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        GameObject root = GameObject.Find(rootName);
        if (root == null)
        {
            Debug.LogError("Could not find " + rootName + " in " + scenePath);
            return;
        }

        Transform rendererTransform = root.transform
            .GetComponentsInChildren<Transform>(true)
            .FirstOrDefault(transform => transform.name == rendererObjectName);
        if (rendererTransform == null)
        {
            Debug.LogError("Could not find " + rendererObjectName + " under " + rootName);
            return;
        }

        Animator animator = rendererTransform.GetComponent<Animator>();
        if (animator == null)
            animator = rendererTransform.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;

        MonoBehaviour movement = root.GetComponent<PlayerMovement>();
        if (movement == null)
            movement = root.GetComponent<GuardMovement>();
        if (movement != null)
        {
            SerializedObject serializedMovement = new SerializedObject(movement);
            SerializedProperty animatorProperty =
                serializedMovement.FindProperty("animator");
            if (animatorProperty != null)
            {
                animatorProperty.objectReferenceValue = animator;
                serializedMovement.ApplyModifiedProperties();
            }
        }

        EditorSceneManager.MarkSceneDirty(rendererTransform.gameObject.scene);
        EditorSceneManager.SaveScene(rendererTransform.gameObject.scene);
    }
}
