using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// 顶部菜单“英雄”：做出三个职业的预制体，并把场景里的双方英雄换成“谁都能当”的样子
public static class HeroSetup
{
    const string Folder = "Assets/Prefabs/Heroes/";
    static readonly string[] Names = { "Knight", "Archer", "Mage" };

    public static SkillSet[] Kinds()
    {
        return Names.Select(name => AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + ".prefab").GetComponent<SkillSet>()).ToArray();
    }

    [MenuItem("英雄/1 做骑士、弓手、法师")]
    public static void BuildAll()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Heroes")) AssetDatabase.CreateFolder("Assets/Prefabs", "Heroes");

        GameObject player = GameObject.Find("hero");
        // 骑士的模型沿用场景里的那个，剑光之类都已经调好了
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Knight.prefab") == null)
            Save(Knight(player.GetComponentInChildren<UnitAnimator>().gameObject), "Knight");
        Save(Archer(), "Archer");
        Save(Mage(), "Mage");

        MakePlayer(player);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
    }

    static void Save(SkillSet made, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(made.gameObject, Folder + name + ".prefab");
        Object.DestroyImmediate(made.gameObject);
    }

    // 场景里的主角原来“又是玩家又是骑士”，现在只留下“玩家”这一半
    static void MakePlayer(GameObject player)
    {
        SkillSet old = player.GetComponent<SkillSet>();
        if (old != null) Object.DestroyImmediate(old);
        if (player.GetComponent<HeroMovement>() != null) return;

        HeroMovement hero = player.AddComponent<HeroMovement>();
        BotHero foe = Object.FindAnyObjectByType<BotHero>();
        hero.barHeight = foe.barHeight;
        hero.barWidth = foe.barWidth;
        hero.shootHeight = foe.shootHeight;
        hero.radius = foe.radius;
        hero.expReward = foe.expReward;
        EditorUtility.SetDirty(player);
    }

    // ---------- 三个职业 ----------

    static SkillSet Knight(GameObject model)
    {
        KnightSkills s = new GameObject("Knight").AddComponent<KnightSkills>();
        GameObject body = Object.Instantiate(model, s.transform);
        body.name = "Body";
        body.transform.localPosition = Vector3.zero;

        Describe(s, "剑 · 骑士", "血厚，贴身打。新手也好上手", "HeroKnight", "WeaponSword", "FaceKnight");
        s.passive = Note("SkillPassive", "坚韧", "6 秒没挨打\n回血明显变快");
        s.q = Note("SkillQ", "决意一击", "跑得更快\n下一刀伤害更高");
        s.w = Note("SkillW", "铁壁", "3 秒内\n少受四成伤害");
        s.e = Note("SkillE", "旋风斩", "边走边转圈\n砍身边所有敌人");
        s.r = Note("SkillR", "裁决之剑", "巨剑砸向附近的敌方英雄\n对方血越少越疼");

        s.health = 620; s.attackRange = 1.5f; s.attackDamage = 38; s.attackInterval = 0.8f; s.melee = true; s.regenPerSecond = 3f;
        s.qCooldown = 7f; s.qDamage = 45; s.wCooldown = 14f; s.eCooldown = 9f;
        s.rCooldown = 45f; s.rRange = 4.5f; s.rDamage = 150; s.healthPerLevel = 55;
        return s;
    }

    static SkillSet Archer()
    {
        ArcherSkills s = new GameObject("Archer").AddComponent<ArcherSkills>();
        ArtSetup.Person("Rogue", Skin("Kay_Rogue", "rogue_texture"), "Archer", s.transform, 0.9f, "2H_Crossbow").name = "Body";

        Describe(s, "弓 · 弓手", "射得远、打得快，身子脆，要会走位", "HeroArcher", "WeaponBow", "FaceRogue");
        s.passive = Note("ArcherPassive", "三连箭", "每第三次普攻\n伤害多一半");
        s.q = Note("ArcherQ", "穿云箭", "向前射出一支重箭\n打中第一个敌人");
        s.w = Note("ArcherW", "震退", "身边炸开一圈\n敌人受伤并减速");
        s.e = Note("ArcherE", "疾步", "朝鼠标方向冲出一段\n追人、逃跑都好用");
        s.r = Note("ArcherR", "贯日巨箭", "飞得很远的巨箭\n打中第一个敌人，伤害很高");

        s.health = 470; s.attackRange = 5.5f; s.attackDamage = 32; s.attackInterval = 0.85f; s.regenPerSecond = 2.5f;
        s.qCooldown = 6f; s.qDamage = 60; s.wCooldown = 9f; s.eCooldown = 10f;
        s.rCooldown = 50f; s.rRange = 30f; s.rDamage = 200; s.healthPerLevel = 42;
        return s;
    }

    static SkillSet Mage()
    {
        MageSkills s = new GameObject("Mage").AddComponent<MageSkills>();
        WitchSetup.FloatInsteadOfRun(ArtSetup.MakeController("Caster", "Mage", "Death_A", "Spellcast_Shoot", "Spellcast_Raise"));
        WitchSetup.Build(s.transform, "Caster").transform.localScale = Vector3.one * 0.86f;
        s.barHeight = 3f;

        Describe(s, "法杖 · 法师", "技能范围大，还能减速。普攻弱，怕被近身", "HeroMage", "WeaponStaff", "FaceMage");
        s.passive = Note("MagePassive", "奥术回响", "放完技能\n下一次普攻伤害多七成");
        s.q = Note("MageQ", "火球", "命中后炸开\n旁边的敌人也受伤");
        s.w = Note("MageW", "冰环", "身边冒出一圈冰刺\n敌人受伤并减速");
        s.e = Note("MageE", "能量波", "推出一片扇形能量，减速敌人\n自己后退一小段");
        s.r = Note("MageR", "陨石", "指定一块地方\n稍后砸下陨石");

        s.rock = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/KayKit/Nature/rock_single_A.fbx");
        s.rockSkin = ArtSetup.MakeMaterial("Meteor", "");
        s.rockSkin.color = new Color(0.32f, 0.16f, 0.12f);
        s.rockSkin.SetColor("_EmissionColor", new Color(0.7f, 0.16f, 0.03f));
        EditorUtility.SetDirty(s.rockSkin);

        s.health = 440; s.attackRange = 5f; s.attackDamage = 27; s.attackInterval = 1f; s.regenPerSecond = 2.5f;
        s.qCooldown = 5f; s.qRange = 10f; s.qDamage = 65; s.wCooldown = 10f; s.wDamage = 50; s.eCooldown = 11f; s.eDistance = 3.5f; s.eSpeed = 18f;
        s.rCooldown = 50f; s.rRange = 11f; s.rDamage = 210; s.healthPerLevel = 40; s.skillDamagePerLevel = 14;
        return s;
    }

    static Material Skin(string name, string texture)
    {
        return ArtSetup.MakeMaterial(name, "Assets/KayKit/Characters/" + texture + ".png");
    }

    static void Describe(SkillSet s, string title, string words, string picture, string badge, string face)
    {
        s.title = title;
        s.words = words;
        s.picture = UISetup.Sprite(picture);
        s.badge = UISetup.Sprite(badge);
        s.face = UISetup.Sprite(face);
    }

    static SkillNote Note(string icon, string title, string words)
    {
        return new SkillNote { icon = UISetup.Sprite(icon), title = title, words = words };
    }
}
