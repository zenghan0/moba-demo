using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// 顶部菜单“美术”：一步一步把 LaneDemo 里的方块换成模型。每一步都可以重复执行
public static class ArtSetup
{
    const string Kit = "Assets/KayKit/";

    // ---------- 1 地图 ----------

    [MenuItem("美术/1 铺地图")]
    public static void Map()
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Textures/Ground.png");
        importer.maxTextureSize = 2048;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.anisoLevel = 8;
        importer.SaveAndReimport();

        GameObject plane = GameObject.Find("Plane");
        plane.transform.position = Vector3.zero;
        plane.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        plane.transform.localScale = new Vector3(4.4f, 1f, 8.8f);
        plane.GetComponent<Renderer>().sharedMaterial = MakeMaterial("Ground", "Assets/Textures/Ground.png");

        foreach (string old in new[] { "Lane", "AllyBasePad", "EnemyBasePad", "Scenery" })
            Object.DestroyImmediate(GameObject.Find(old));

        Object.FindAnyObjectByType<GameManager>().mapHalfSize = new Vector2(11f, 34f);
        PlaceScenery();

        Light sun = GameObject.Find("Directional Light").GetComponent<Light>();
        sun.color = new Color(1f, 0.95f, 0.84f);
        sun.intensity = 1.6f;
        sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
        Done();
    }

    // 在能走的范围外面种树
    static void PlaceScenery()
    {
        Material material = MakeMaterial("KayBuildings", Kit + "Buildings/hexagons_medieval.png");
        Transform root = new GameObject("Scenery").transform;
        Random.InitState(3);

        foreach (int side in new[] { -1, 1 })
        {
            for (float z = -42f; z <= 42f; z += 2.1f)
            {
                string tree = Pick("tree_single_A", "tree_single_B", "trees_A_medium", "trees_B_medium");
                Place(tree, new Vector3(side * Random.Range(12.6f, 14f), 0f, z + Random.Range(-0.6f, 0.6f)), Random.Range(1.6f, 2.2f), root, material);
                Place(Pick("trees_A_large", "trees_B_large", "trees_A_medium"), new Vector3(side * Random.Range(16f, 17.5f), 0f, z), Random.Range(2.2f, 2.8f), root, material);
            }

            for (float z = -40f; z <= 40f; z += 4f)
                Place(Pick("trees_A_large", "trees_B_large"), new Vector3(side * 21f, 0f, z), Random.Range(3.4f, 4.2f), root, material);

            for (float x = -13f; x <= 13f; x += 2.6f)
                Place(Pick("trees_A_large", "trees_B_large", "trees_B_medium"), new Vector3(x, 0f, side * 39f), 2.5f, root, material);
        }

        // 草地上零散的小石头，只是装饰，不挡路
        for (int i = 0; i < 26; i++)
        {
            float x = Random.Range(4.5f, 11f) * (Random.value < 0.5f ? -1f : 1f);
            Place(Pick("rock_single_A", "rock_single_B", "rock_single_D"), new Vector3(x, 0f, Random.Range(-20f, 20f)), Random.Range(1.2f, 2.2f), root, material);
        }
    }

    static string Pick(params string[] names)
    {
        return names[Random.Range(0, names.Length)];
    }

    static void Place(string name, Vector3 position, float size, Transform root, Material material)
    {
        GameObject model = AddModel(Kit + "Nature/" + name + ".fbx", root, material);
        model.transform.position = position;
        model.transform.rotation = Quaternion.Euler(0f, Random.Range(0, 360), 0f);
        model.transform.localScale = Vector3.one * size;
        GameObjectUtility.SetStaticEditorFlags(model, StaticEditorFlags.BatchingStatic);
    }

    // ---------- 2 防御塔和基地 ----------

    [MenuItem("美术/2 换防御塔和基地")]
    public static void Buildings()
    {
        Material material = MakeMaterial("KayBuildings", Kit + "Buildings/hexagons_medieval.png");

        foreach (string side in new[] { "Ally", "Enemy" })
        {
            string color = side == "Ally" ? "blue" : "red";
            float turn = side == "Ally" ? 0f : 180f;

            TowerHealth tower = GameObject.Find(side + "Tower").GetComponent<TowerHealth>();
            Transform ring = tower.rangeRing.transform;
            ring.SetParent(null, true);
            Vector3 place = tower.transform.position;
            tower.transform.position = new Vector3(place.x, 0f, place.z);
            tower.transform.localScale = Vector3.one;
            Dress(tower, Kit + "Buildings/building_tower_B_" + color + ".fbx", 2.1f, turn, material, 1.1f, 5.2f);
            ring.SetParent(tower.transform, true);
            tower.radius = 1.1f;
            tower.barHeight = 5.7f;
            tower.shootHeight = 4.3f;

            Nexus nexus = GameObject.Find(side + "Nexus").GetComponent<Nexus>();
            place = nexus.transform.position;
            nexus.transform.position = new Vector3(place.x, 0f, place.z);
            nexus.transform.rotation = Quaternion.identity;
            nexus.transform.localScale = Vector3.one;
            Dress(nexus, Kit + "Buildings/building_castle_" + color + ".fbx", 1.9f, turn, material, 2f, 6f);
            nexus.barHeight = 7.6f;

            EditorUtility.SetDirty(tower);
            EditorUtility.SetDirty(nexus);
        }

        Done();
    }

    // ---------- 3 小兵 ----------

    [MenuItem("美术/3 换小兵")]
    public static void Minions()
    {
        AnimatorController people = MakeController("People", "Knight", "Death_A", "1H_Melee_Attack_Slice_Diagonal", "Spellcast_Shoot");
        AnimatorController bones = MakeController("Skeletons", "Skeleton_Warrior", "Death_C_Skeletons", "1H_Melee_Attack_Slice_Diagonal", "Spellcast_Shoot");

        Minion("AllyMelee", "Knight", "knight_texture", people, 0.62f, new[] { "1H_Sword", "Round_Shield" });
        Minion("AllyCaster", "Mage", "mage_texture", people, 0.56f, new[] { "2H_Staff" });
        Minion("EnemyMelee", "Skeleton_Warrior", "skeleton_texture", bones, 0.62f, null, "Skeleton_Blade", "Skeleton_Shield_Small_A");
        Minion("EnemyCaster", "Skeleton_Mage", "skeleton_texture", bones, 0.56f, null, "Skeleton_Staff");
        AssetDatabase.SaveAssets();
    }

    static void Minion(string prefab, string model, string texture, RuntimeAnimatorController controller, float size, string[] keep, string right = null, string left = null)
    {
        string path = "Assets/Prefabs/" + prefab + ".prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);

        root.transform.position = Vector3.zero;
        root.transform.localScale = Vector3.one;
        MinionAI minion = root.GetComponent<MinionAI>();
        GameObject body = Dress(minion, Kit + "Characters/" + model + ".fbx", size, 0f, MakeMaterial("Kay_" + model, Kit + "Characters/" + texture + ".png"), 0.45f, 1.5f);
        Animate(body, controller, keep);
        Hold(body, "handslot.r", right, texture);
        Hold(body, "handslot.l", left, texture);
        minion.barHeight = 1.95f;
        minion.shootHeight = 0.9f;

        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
    }

    // ---------- 4 敌方英雄 ----------

    [MenuItem("美术/4 换敌方英雄")]
    public static void EnemyHero()
    {
        AnimatorController archer = MakeController("Archer", "Rogue", "Death_A", "2H_Ranged_Shoot", "2H_Ranged_Shoot");
        BotHero hero = Object.FindAnyObjectByType<BotHero>();
        HeroBody(hero, "Rogue", "rogue_texture", archer, new[] { "2H_Crossbow" });
        Done();
    }

    static void HeroBody(Hero hero, string model, string texture, RuntimeAnimatorController controller, string[] keep)
    {
        Vector3 place = hero.transform.position;
        hero.transform.position = new Vector3(place.x, 0f, place.z);
        GameObject body = Dress(hero, Kit + "Characters/" + model + ".fbx", 0.9f, 0f, MakeMaterial("Kay_" + model, Kit + "Characters/" + texture + ".png"), 0.5f, 2.1f);
        Animate(body, controller, keep);
        hero.barHeight = 2.7f;
        hero.shootHeight = 1.1f;
        EditorUtility.SetDirty(hero);
    }

    // 不走“美术”菜单的人：商人和佣兵
    public static GameObject Person(string model, Material material, string controller, Transform parent, float size, params string[] keep)
    {
        GameObject body = AddModel(Kit + "Characters/" + model + ".fbx", parent, material);
        body.transform.localScale = Vector3.one * size;
        Animate(body, AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animations/" + controller + ".controller"), keep);
        return body;
    }

    // ---------- 共用的小工具 ----------

    // 去掉单位身上的方块外形，换成模型和合适的碰撞体
    static GameObject Dress(Unit unit, string modelPath, float size, float turn, Material material, float colliderRadius, float colliderHeight)
    {
        GameObject root = unit.gameObject;
        foreach (Collider collider in root.GetComponents<Collider>()) Object.DestroyImmediate(collider);
        Object.DestroyImmediate(root.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(root.GetComponent<MeshFilter>());
        for (int i = root.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

        CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
        capsule.radius = colliderRadius;
        capsule.height = colliderHeight;
        capsule.center = Vector3.up * colliderHeight / 2f;

        GameObject model = AddModel(modelPath, root.transform, material);
        model.name = "Model";
        model.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
        model.transform.localScale = Vector3.one * size;
        return model;
    }

    public static GameObject AddModel(string path, Transform parent, Material material)
    {
        GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
        model.name = System.IO.Path.GetFileNameWithoutExtension(path);

        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
            renderer.sharedMaterials = renderer.sharedMaterials
                .Select(old => old != null && old.name == "Glow" ? MakeEyes() : material).ToArray();
        return model;
    }

    // 角色模型自带好几把武器，只留下需要的
    static void Animate(GameObject body, RuntimeAnimatorController controller, string[] keep)
    {
        string[] gear = { "Sword", "Shield", "Staff", "Wand", "Spellbook", "Crossbow", "Knife", "Throwable", "Axe", "Mug" };
        if (keep != null)
            foreach (Renderer renderer in body.GetComponentsInChildren<Renderer>(true).ToArray())
                if (gear.Any(renderer.name.Contains) && !keep.Contains(renderer.name))
                    Object.DestroyImmediate(renderer.gameObject);

        Animator animator = body.GetComponent<Animator>();
        if (animator == null) animator = body.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        body.AddComponent<UnitAnimator>();
    }

    static void Hold(GameObject body, string slot, string weapon, string texture)
    {
        if (weapon == null) return;
        Transform hand = body.GetComponentsInChildren<Transform>().First(t => t.name == slot);
        AddModel(Kit + "Weapons/" + weapon + ".fbx", hand, MakeMaterial("Kay_Weapons", Kit + "Characters/" + texture + ".png"));
    }

    public static Material MakeMaterial(string name, string texturePath)
    {
        string path = "Assets/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;

        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        material.SetFloat("_Smoothness", 0.1f);
        // 受击闪白靠“自发光”，这里先打开，颜色为黑表示不发光
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", Color.black);
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static Material MakeEyes()
    {
        Material eyes = MakeMaterial("Kay_Eyes", "");
        eyes.color = new Color(1f, 0.35f, 0.1f);
        eyes.SetColor("_EmissionColor", new Color(3f, 0.8f, 0.2f));
        return eyes;
    }

    // 从模型文件里挑出需要的动作，做成 Animator 控制器
    public static AnimatorController MakeController(string name, string model, string die, string attack, string shoot)
    {
        string path = "Assets/Animations/" + name + ".controller";
        AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (existing != null) return existing;
        if (!AssetDatabase.IsValidFolder("Assets/Animations")) AssetDatabase.CreateFolder("Assets", "Animations");

        string file = Kit + "Characters/" + model + ".fbx";
        string[] wanted = new[] { "Idle", "Running_A", attack, shoot, "2H_Melee_Attack_Spinning", die }.Distinct().ToArray();
        ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(file);
        List<ModelImporterClipAnimation> picked = importer.defaultClipAnimations.Where(c => wanted.Contains(c.name)).ToList();
        foreach (ModelImporterClipAnimation clip in picked)
            clip.loopTime = clip.name == "Idle" || clip.name == "Running_A";
        importer.clipAnimations = picked.ToArray();
        importer.SaveAndReimport();

        Dictionary<string, AnimationClip> clips = AssetDatabase.LoadAllAssetsAtPath(file).OfType<AnimationClip>()
            .Where(c => wanted.Contains(c.name)).ToDictionary(c => c.name);

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Moving", AnimatorControllerParameterType.Bool);
        AnimatorStateMachine states = controller.layers[0].stateMachine;

        AnimatorState idle = AddState(states, "Idle", clips["Idle"], 1f);
        AnimatorState run = AddState(states, "Run", clips["Running_A"], 1f);
        Link(idle, run, true);
        Link(run, idle, false);

        foreach (AnimatorState action in new[]
        {
            AddState(states, "Attack", clips[attack], 1.6f),
            AddState(states, "Shoot", clips[shoot], 1.6f),
            AddState(states, "Spin", clips["2H_Melee_Attack_Spinning"], 1.4f)
        })
        {
            Link(action, run, true);
            AnimatorStateTransition back = action.AddTransition(idle);
            back.hasExitTime = true;
            back.exitTime = 0.85f;
            back.duration = 0.1f;
        }

        AddState(states, "Die", clips[die], 1.3f);
        states.defaultState = idle;
        return controller;
    }

    static AnimatorState AddState(AnimatorStateMachine states, string name, AnimationClip clip, float speed)
    {
        AnimatorState state = states.AddState(name);
        state.motion = clip;
        state.speed = speed;
        return state;
    }

    static void Link(AnimatorState from, AnimatorState to, bool moving)
    {
        AnimatorStateTransition link = from.AddTransition(to);
        link.hasExitTime = false;
        link.duration = 0.1f;
        link.AddCondition(moving ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, "Moving");
    }

    static void Done()
    {
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
    }
}
