using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class WinterExpeditionSetup
{
    const string Generated = "Assets/ExpeditionSetup";
    const string ScenePath = "Assets/Scenes/WinterExpedition.unity";
    const string Nature = "Assets/Cenji_LowPoly_Winter_Nature_Pack_FREE/FBX/";
    const string Forge = "Assets/UpDraft Art/Stylzied Artisan Forge Sampler/Prefabs/";
    const string Wolf = "Assets/Hatogame_new/BossMonsterPack1/Wolfboss/";
    const string Smith = "Assets/Blacksmith/Blacksmith/";
    const string Gate = "Assets/asset/ExpeditionPortal/";
    const string Village = "Assets/RPGPP_LT/Prefabs/";

    [MenuItem("Tools/Expeditions/Build Frostpine Pass")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!AssetDatabase.IsValidFolder(Generated)) AssetDatabase.CreateFolder("Assets", "ExpeditionSetup");
        if (!AssetDatabase.IsValidFolder(Generated + "/Resources")) AssetDatabase.CreateFolder(Generated, "Resources");
        string catalogPath = Generated + "/Resources/ExpeditionAssets.asset";
        ExpeditionAssets assets = AssetDatabase.LoadAssetAtPath<ExpeditionAssets>(catalogPath);
        if (assets == null)
        {
            assets = ScriptableObject.CreateInstance<ExpeditionAssets>();
            AssetDatabase.CreateAsset(assets, catalogPath);
        }

        assets.portal = Model(Gate + "Portal_01.fbx");
        assets.portalMaterial = Material("Portal", Color.white, Gate + "Fantasy Portal 3D LowPoly Model_Textures_01.png");
        assets.portalMaterial.SetTexture("_EmissionMap", Require<Texture2D>(Gate + "Fantasy Portal 3D LowPoly Model_Textures_Emissive.png"));
        assets.portalMaterial.SetColor("_EmissionColor", Color.white * 1.5f);
        assets.portalMaterial.EnableKeyword("_EMISSION");
        assets.portalMaterial.SetFloat("_Cull", 0f);
        assets.blacksmith = Model(Smith + "Blacksmith_animation.fbx");
        assets.blacksmithMaterial = Material("Blacksmith", Color.white, Smith + "Blacksmith_animation_texture.png");
        assets.blacksmithAnimator = Controller("Blacksmith", new[] { "Idle", "Greet" },
            new[] { Smith + "Blacksmith_animation.fbx", Smith + "Blacksmith_animation.fbx" });
        assets.wolf = Model(Wolf + "Perfabs/Wolfboss_A.prefab");
        string wolfAttack = Wolf + "Animation/Wolfboss@attack3.FBX";
        assets.wolfAnimator = Controller("Frost Wolf", new[] { "Run", "Attack", "Death", "BattleIdle" },
            new[] { Wolf + "Animation/Wolfboss@run.FBX", wolfAttack, Wolf + "Animation/Wolfboss@die.FBX",
                Wolf + "Animation/Wolfboss@battleidle.FBX" });
        assets.wolfAttackClip = AssetDatabase.LoadAllAssetsAtPath(wolfAttack).OfType<AnimationClip>()
            .Single(clip => clip.name.Equals("attack3", StringComparison.OrdinalIgnoreCase));
        assets.golem = Model("Assets/asset/Golem2.fbx");
        assets.golemAnimator = Controller("Frostbound Guardian", new[] { "Idle", "Walk", "Earthquake", "RockDrops", "Death" },
            Enumerable.Repeat("Assets/asset/Golem2.fbx", 5).ToArray());
        assets.anvil = Model(Forge + "Anvil.prefab");
        assets.hammer = Model(Forge + "Small_Hammer.prefab");
        assets.tongs = Model(Forge + "Flat_Tongs.prefab");
        assets.coal = Model(Forge + "Coal_Pile.prefab");
        assets.shelter = WinterModel("PROP_12_WoodShelterSnowy");
        assets.bench = Model("Assets/RPGPP_LT/Prefabs/Props/Benches/rpgpp_lt_bench_wood_01.prefab");
        assets.firewood = WinterModel("PROP_11_FirewoodStackSnowy");
        assets.workshopRoof = Model("Assets/RPGPP_LT/Prefabs/Exterior/Wood_path/rpgpp_lt_shed_wood_01.prefab");
        assets.workshopLogs = Model("Assets/RPGPP_LT/Prefabs/Props/Wood/rpgpp_lt_log_wood_02a.prefab");
        assets.workshopBarrel = Model("Assets/RPGPP_LT/Prefabs/Props/Containers/rpgpp_lt_barrel_01.prefab");
        assets.pines = Models("TREE_01_PineLargeSnowy", "TREE_02_PineMediumSnowy", "TREE_04_PineTallThin",
            "TREE_09_FirLargeSnowy", "TREE_12_EvergreenWindblown", "TREE_16_TwistedWinter");
        assets.rocks = Models("ROCK_06_FrostedBoulder", "ROCK_02_MediumSnowy", "ROCK_07_ClusterSmall", "SNOW_13_SnowDrift");
        assets.undergrowth = Models("PLANT_04_FernFrosted", "PLANT_08_FrostedShrub", "LOG_02_FallenLogSnowy",
            "PLANT_03_GrassDry", "FROST_03_ClusterLarge");
        assets.ancientPine = WinterModel("HERO_01_AncientSnowyPine");
        assets.iceArch = WinterModel("HERO_04_LargeIceArch");
        assets.waterfall = WinterModel("HERO_02_FrozenWaterfall");
        assets.pond = WinterModel("ICE_02_PondMedium");
        assets.lantern = WinterModel("PROP_10_LanternPost");
        assets.campfire = WinterModel("PROP_09_CampfireRingSnowy");
        assets.campfireFx = Model("Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Fire/CFXR Fire.prefab");
        assets.footbridge = WinterModel("PROP_06_WoodFootbridgeSnowy");
        assets.lowFence = WinterModel("PROP_03_FenceBrokenSnowy");
        assets.signpost = WinterModel("PROP_05_DirectionSignSnowy");
        assets.winterBench = WinterModel("PROP_08_WinterBench");
        assets.icyCliff = WinterModel("ROCK_15_IcyCliffFormation");
        assets.snowbank = WinterModel("SNOW_11_SnowbankMedium");
        assets.supplyCrate = Model(Village + "Props/Containers/rpgpp_lt_crate_01.prefab");
        assets.wagon = Model(Village + "Props/Misc/rpgpp_lt_wagon_01.prefab");
        assets.worktable = Model(Village + "Props/Tables/rpgpp_lt_table_01.prefab");
        assets.woodenFence = Model(Village + "Exterior/Wood_path/rpgpp_lt_fence_wood_01a.prefab");
        assets.pineTree = Model(Village + "Nature/Vegetation/Trees/rpgpp_lt_tree_pine_01.prefab");
        assets.tinyStones = Model(Village + "Nature/Rocks/rpgpp_lt_rocks_tiny_01.prefab");
        assets.flowers = Model(Village + "Nature/Vegetation/Flowers/rpgpp_lt_flower_03.prefab");
        assets.grass = Model(Village + "Nature/Vegetation/Grass/rpgpp_lt_grass_small_01a.prefab");
        assets.routeRock = Model(Village + "Nature/Rocks/rpgpp_lt_rock_small_02.prefab");
        assets.snowyHill = WinterModel("SNOW_16_HillMedium");
        assets.brokenIce = WinterModel("ICE_12_BrokenIceCluster");
        assets.winterReeds = WinterModel("PLANT_09_WinterReeds");
        assets.mountain = Model(Village + "Nature/Terrain/rpgpp_lt_mountain_01.prefab");
        assets.broadleaf = Model(Village + "Nature/Vegetation/Trees/rpgpp_lt_tree_02.prefab");
        assets.cabin = Model(Village + "Buildings/Bld_closed/rpgpp_lt_building_03.prefab");
        assets.well = Model(Village + "Props/Misc/rpgpp_lt_well_01.prefab");
        EditorUtility.SetDirty(assets);
        AssetDatabase.SaveAssets();
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            CreateScene();
        RegisterScene();
        AssetDatabase.SaveAssets();
        Debug.Log("Frostpine Pass scene and asset catalog are ready.");
    }

    static void CreateScene()
    {
        if (!AssetDatabase.CopyAsset("Assets/Scenes/HubScene.unity", ScenePath))
            throw new InvalidOperationException("Could not create Frostpine Pass scene.");
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        string[] remove = { "Boss", "spawner", "Arena", "Cube", "Enviroment", "Global Volume" };
        foreach (GameObject root in scene.GetRootGameObjects())
            if (remove.Contains(root.name)) UnityEngine.Object.DestroyImmediate(root);

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        player.transform.SetPositionAndRotation(new Vector3(0f, 1f, -44f), Quaternion.identity);
        GameObject ground = GameObject.Find("ground");
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(14f, 1f, 14f);
        ground.GetComponent<Renderer>().sharedMaterial = Material("Frostpine Snow", new Color(0.82f, 0.9f, 0.98f));
        Light sun = GameObject.Find("Directional Light").GetComponent<Light>();
        sun.color = new Color(0.86f, 0.91f, 1f);
        sun.intensity = 1.2f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.57f, 0.66f, 0.79f);
        new GameObject("Frostpine Pass").AddComponent<WinterExpedition>();
        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    static void RegisterScene()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        int index = scenes.FindIndex(scene => scene.path == ScenePath);
        if (index < 0) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        else scenes[index] = new EditorBuildSettingsScene(ScenePath, true);
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    static RuntimeAnimatorController Controller(string controllerName, string[] states, string[] modelPaths)
    {
        string file = Generated + "/" + controllerName + ".controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(file);
        var clips = new AnimationClip[states.Length];
        for (int i = 0; i < states.Length; i++)
        {
            AnimationClip[] candidates = AssetDatabase.LoadAllAssetsAtPath(modelPaths[i]).OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__", StringComparison.Ordinal)).ToArray();
            clips[i] = candidates.FirstOrDefault(clip =>
                clip.name.EndsWith(states[i], StringComparison.OrdinalIgnoreCase));
            if (controllerName == "Blacksmith")
            {
                string keyword = states[i] == "Idle" ? "Alert" : "Agree";
                clips[i] = candidates.FirstOrDefault(clip =>
                    clip.name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0);
                Debug.Log("Blacksmith clips: " + string.Join(", ", candidates.Select(clip => clip.name)));
            }
            if (clips[i] == null && candidates.Length == 1) clips[i] = candidates[0];
            if (clips[i] == null)
                throw new InvalidOperationException("Missing " + states[i] + " in " + modelPaths[i] +
                    ". Found: " + string.Join(", ", candidates.Select(clip => clip.name)));
        }
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(file);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        for (int i = 0; i < states.Length; i++)
        {
            AnimationClip motion = clips[i];
            if (states[i] == "Idle" || states[i] == "Walk" || states[i] == "Run" || states[i] == "BattleIdle")
            {
                string clipPath = Generated + "/" + controllerName + " " + states[i] + ".anim";
                AnimationClip loop = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                AnimationClip copy = UnityEngine.Object.Instantiate(motion);
                var settings = AnimationUtility.GetAnimationClipSettings(copy);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(copy, settings);
                copy.name = controllerName + " " + states[i];
                if (loop == null)
                {
                    loop = copy;
                    AssetDatabase.CreateAsset(loop, clipPath);
                }
                else
                {
                    EditorUtility.CopySerialized(copy, loop);
                    UnityEngine.Object.DestroyImmediate(copy);
                    EditorUtility.SetDirty(loop);
                }
                motion = loop;
            }
            AnimatorState state = machine.states.Select(child => child.state).FirstOrDefault(s => s.name == states[i]);
            if (state == null) state = machine.AddState(states[i]);
            state.motion = motion;
            if (controllerName == "Frost Wolf" && states[i] == "Attack")
                state.speed = ExpeditionAssets.WolfAttackPlaybackSpeed;
            if (controllerName == "Frost Wolf" && states[i] == "Death")
                state.speed = ExpeditionAssets.WolfDeathPlaybackSpeed;
            if (i == 0) machine.defaultState = state;
            EditorUtility.SetDirty(state);
            Debug.Log(controllerName + " " + states[i] + " uses " + clips[i].name + " (" + clips[i].length + "s)");
        }
        if (controllerName == "Blacksmith")
        {
            AnimatorState greet = machine.states.Select(child => child.state).First(state => state.name == "Greet");
            greet.speed = 1.45f;
            if (greet.transitions.Length == 0)
            {
                AnimatorStateTransition finish = greet.AddTransition(machine.defaultState);
                finish.hasExitTime = true;
                finish.exitTime = 0.82f;
                finish.duration = 0.15f;
            }
        }
        EditorUtility.SetDirty(controller);
        return controller;
    }

    static Material Material(string materialName, Color color, string texture = null)
    {
        string file = Generated + "/" + materialName + ".mat";
        Material result = AssetDatabase.LoadAssetAtPath<Material>(file);
        if (result == null)
        {
            result = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(result, file);
        }
        result.color = color;
        result.SetFloat("_Smoothness", 0.18f);
        if (texture != null) result.SetTexture("_BaseMap", Require<Texture2D>(texture));
        EditorUtility.SetDirty(result);
        return result;
    }

    static GameObject[] Models(params string[] names) => names.Select(WinterModel).ToArray();
    static GameObject WinterModel(string name) => Model(Nature + name + ".fbx");
    static GameObject Model(string path) => Require<GameObject>(path);
    static T Require<T>(string path) where T : UnityEngine.Object
    {
        T value = AssetDatabase.LoadAssetAtPath<T>(path);
        if (value == null) throw new FileNotFoundException("Missing expedition asset", path);
        return value;
    }
}
