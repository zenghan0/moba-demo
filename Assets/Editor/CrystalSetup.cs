using System.Linq;
using UnityEditor;
using UnityEngine;

// Z 字地形两头的东西：基地、召唤水晶、超级兵和两种守护者
public static partial class MapSetup
{
    // 地形改成 Z 字后，把基地、英雄和镜头搬到两头
    [MenuItem("地图/7 把基地搬到左下和右上")]
    public static void MoveBases()
    {
        foreach (string side in new[] { "Ally", "Enemy" })
        {
            Vector3 center = Ground.Lane[side == "Ally" ? 0 : 3];
            GameObject.Find(side + "Nexus").transform.position = center;
        }

        GameObject.Find("AllyTower").transform.position = Ground.TowerPost;
        GameObject.Find("EnemyTower").transform.position = -Ground.TowerPost;

        CameraFollow view = Object.FindAnyObjectByType<CameraFollow>();
        foreach (Hero hero in Object.FindObjectsByType<Hero>())
        {
            Vector3 before = hero.transform.position;
            // 复活点在基地外侧的角上
            Vector3 corner = Ground.SpawnOffset * (hero.isEnemy ? 1f : -1f);
            hero.transform.position = Ground.Lane[hero.isEnemy ? 3 : 0] + corner;
            if (hero is HeroMovement) view.transform.position += hero.transform.position - before;
            EditorUtility.SetDirty(hero);
        }

        Done();
    }

    // ---------- 召唤水晶 ----------

    [MenuItem("地图/8 放召唤水晶和超级兵")]
    public static void InhibitorCrystals()
    {
        foreach (Crystal old in Object.FindObjectsByType<Crystal>()) Object.DestroyImmediate(old.gameObject);

        foreach (string side in new[] { "Ally", "Enemy" })
        {
            Crystal crystal = BuildCrystal(side == "Enemy");
            // 顺序：塔 → 水晶 → 基地，后一个都认前一个当“门卫”
            crystal.guardTower = GameObject.Find(side + "Tower").GetComponent<TowerHealth>();
            Nexus nexus = GameObject.Find(side + "Nexus").GetComponent<Nexus>();
            nexus.guardCrystal = crystal;
            EditorUtility.SetDirty(nexus);
        }

        GameManager game = Object.FindAnyObjectByType<GameManager>();
        game.allySuper = SuperMinion("Ally");
        game.enemySuper = SuperMinion("Enemy");
        EditorUtility.SetDirty(game);

        foreach (Hero hero in Object.FindObjectsByType<Hero>())
        {
            if (!hero.TryGetComponent(out HeroTravel travel)) travel = hero.gameObject.AddComponent<HeroTravel>();
            // 场景里存着旧的数值，只改脚本里的默认值不会生效，所以这里再写一次
            travel.recallTime = 3f;
            travel.teleportTime = 1.5f;
            EditorUtility.SetDirty(travel);
        }

        Done();
    }

    static Crystal BuildCrystal(bool enemy)
    {
        string side = enemy ? "Enemy" : "Ally";
        Color color = enemy ? new Color(1f, 0.22f, 0.16f) : new Color(0.16f, 0.55f, 1f);
        Material stone = Plain("CrystalBase", new Color(0.42f, 0.43f, 0.48f));
        Material glow = RuneMaterial("Crystal" + side, color);

        // 水晶本身要能看出棱面，所以受光照，只带一点自发光
        Material facet = Plain("CrystalGem" + side, Color.Lerp(color, Color.white, 0.12f));
        facet.SetFloat("_Smoothness", 0.85f);
        facet.EnableKeyword("_EMISSION");
        facet.SetColor("_EmissionColor", color * 0.28f);

        GameObject root = new GameObject(side + "Crystal", typeof(CapsuleCollider), typeof(Crystal));
        // 在小湾里面，三面是树，只有朝基地的一面能进来
        Vector3 place = Ground.CrystalPost;
        root.transform.position = enemy ? -place : place;
        CapsuleCollider body = root.GetComponent<CapsuleCollider>();
        body.radius = 1.1f;
        body.height = 4f;
        body.center = Vector3.up * 2f;

        Crystal crystal = root.GetComponent<Crystal>();
        crystal.isEnemy = enemy;
        crystal.health = 700;
        crystal.radius = 1.1f;
        crystal.barHeight = 4.4f;
        crystal.barWidth = 90f;
        crystal.expReward = 60;

        // 底座：一圈石板，围着几块碎石
        Shape slabs = new Shape(), runes = new Shape();
        Random.InitState(40);
        Slab(slabs, Enumerable.Range(0, 8).Select(i => Turned(i * 45f, 1.5f)).ToArray(), 0.4f, p => 0.3f);
        Circle(runes, Vector3.up * 0.34f, 1.15f, 0.07f);
        MeshObject("Base", root.transform, slabs.Save("CrystalBase"), stone).transform.localPosition = Vector3.zero;
        MeshObject("Runes", root.transform, runes.Save("CrystalRunes"), glow).transform.localPosition = Vector3.zero;
        for (int i = 0; i < 6; i++)
        {
            Vector2 spot = Turned(i * 60f + 15f, 1.35f);
            GameObject rock = MeshObject("Rock", root.transform, RockMesh(i % 3 + 1), stone);
            rock.transform.localPosition = new Vector3(spot.x, 0.35f, spot.y);
            rock.transform.localScale = Vector3.one * Random.Range(0.25f, 0.42f);
        }

        // 会碎的部分：一根大的，旁边三根小的，整体慢慢转
        Transform gem = new GameObject("Gem").transform;
        gem.SetParent(root.transform, false);
        gem.localPosition = Vector3.up * 0.9f;
        crystal.gem = gem;
        for (int i = 0; i < 4; i++)
        {
            Transform part = MeshObject("Part", gem, CrystalMesh(i % 3 + 1), facet).transform;
            Vector2 spot = i == 0 ? Vector2.zero : Turned(i * 120f, 0.55f);
            part.localPosition = new Vector3(spot.x, 0f, spot.y);
            part.localScale = Vector3.one * (i == 0 ? 1.5f : 0.75f);
            part.localRotation = Quaternion.Euler(spot.y * 25f, 0f, spot.x * -25f);
        }
        PointLight(gem, Vector3.up * 1.2f, color, 8f, 6f);
        gem.gameObject.AddComponent<Floater>().spin = 25f;

        Free(crystal);
        return crystal;
    }

    // 超级兵：拿近战小兵改大改强，存成新的预制体，以后可以在 Inspector 里单独调
    static MinionAI SuperMinion(string side)
    {
        GameObject made = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + side + "Melee.prefab"));
        made.transform.localScale = Vector3.one * 1.5f;
        MinionAI minion = made.GetComponent<MinionAI>();
        minion.health *= 4;
        minion.attackDamage *= 2;
        minion.radius *= 1.5f;
        minion.barHeight *= 1.5f;
        minion.barWidth *= 1.4f;
        minion.expReward *= 2;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(made, "Assets/Prefabs/" + side + "Super.prefab");
        Object.DestroyImmediate(made);
        return prefab.GetComponent<MinionAI>();
    }

    // ---------- 守护灵和守护龙 ----------

    [MenuItem("地图/9 放水晶守护灵和基地守护龙")]
    public static void Guardians()
    {
        foreach (Guardian guardian in Object.FindObjectsByType<Guardian>()) Object.DestroyImmediate(guardian.gameObject);
        foreach (bool enemy in new[] { false, true })
        {
            RockBeast beast = BuildBeast(enemy);
            Guardian dragon = BuildDragon(enemy);
            GameObject crystal = GameObject.Find((enemy ? "Enemy" : "Ally") + "Crystal");
            // 队长也重新挂一次，数值才会用代码里最新的
            if (crystal.TryGetComponent(out GuardTeam old)) Object.DestroyImmediate(old);
            GuardTeam team = crystal.AddComponent<GuardTeam>();
            team.beast = beast;
            team.dragon = dragon;
            EditorUtility.SetDirty(team);
        }
        Done();
    }

    // 两种守护者相同的部分：碰撞体、阵营、守哪颗水晶。place 按蓝方写，红方转半圈就是对称的位置
    static T NewGuardian<T>(string name, bool enemy, Vector3 place, float size) where T : Guardian
    {
        GameObject root = new GameObject((enemy ? "红方" : "蓝方") + name, typeof(SphereCollider), typeof(T));
        root.transform.position = enemy ? -place : place;
        root.transform.rotation = Quaternion.Euler(0f, enemy ? 270f : 90f, 0f);
        SphereCollider body = root.GetComponent<SphereCollider>();
        body.center = Vector3.up * 1.8f;
        body.radius = size * 1.4f;

        T guardian = root.GetComponent<T>();
        guardian.isEnemy = enemy;
        guardian.radius = size;
        guardian.sleepPost = root.transform.position;
        return guardian;
    }

    // 守水晶、休息、守基地时各站在哪里，也按蓝方写
    static void Posts(Guardian guardian, Vector3 crystal, Vector3 rest, Vector3 home)
    {
        float turn = guardian.isEnemy ? -1f : 1f;
        guardian.crystalPost = crystal * turn;
        guardian.restPost = rest * turn;
        guardian.basePost = home * turn;
    }

    // 水晶守护灵：血和伤害约占总数的四成，守护龙占六成，加起来和原来那一只飞龙差不多
    static RockBeast BuildBeast(bool enemy)
    {
        string side = enemy ? "Enemy" : "Ally";
        Color light = enemy ? new Color(1f, 0.35f, 0.12f) : new Color(0.2f, 0.65f, 1f);
        Material armor = Plain("BeastArmor" + side, enemy ? new Color(0.34f, 0.23f, 0.19f) : new Color(0.27f, 0.31f, 0.36f));
        Material hide = Plain("BeastHide" + side, enemy ? new Color(0.56f, 0.42f, 0.31f) : new Color(0.50f, 0.47f, 0.42f));
        Material claw = Plain("DragonHorn", new Color(0.78f, 0.72f, 0.6f));
        Material glow = RuneMaterial("DragonGlow" + side, light);
        // 背上的晶簇和它守的水晶同色，一看就知道是一伙的
        Material gem = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CrystalGem" + side + ".mat");

        // 趴在小湾的口上，挡在水晶前面
        Vector3 lair = Ground.CrystalPost + new Vector3(0.8f, 0f, -4.6f);
        RockBeast beast = NewGuardian<RockBeast>("水晶守护灵", enemy, lair, 1f);
        Vector3 post = new Vector3(-19f, 0f, -30.5f);
        Posts(beast, lair, post, post);
        beast.health = 450;
        beast.attackDamage = 14;
        beast.attackInterval = 1.6f;
        beast.hitDelay = 0.6f;
        beast.attackRange = 3.2f;
        beast.fireRadius = 1.4f;
        beast.speed = 3.6f;
        beast.sight = 9f;
        beast.barHeight = 3f;
        beast.barWidth = 85f;
        beast.expReward = 40;
        SphereCollider ball = beast.GetComponent<SphereCollider>();
        ball.center = Vector3.up * 0.9f;

        BeastBody body = new GameObject("Body", typeof(BeastBody)).GetComponent<BeastBody>();
        body.transform.SetParent(beast.transform, false);

        Transform Joint(string name, Transform parent, Vector3 at)
        {
            Transform joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = at;
            return joint;
        }
        Transform Part(string name, Transform parent, Mesh mesh, Vector3 at, Vector3 size, Quaternion turn, Material material)
        {
            Transform part = MeshObject(name, parent, mesh, material).transform;
            part.localPosition = at;
            part.localScale = size;
            part.localRotation = turn;
            return part;
        }
        Quaternion none = Quaternion.identity;

        // 身体七节：前四节是背，后三节是尾巴，一节比一节小，甲片像瓦一样前压后
        float[] wide = { 0.78f, 0.95f, 0.98f, 0.82f, 0.52f, 0.36f, 0.22f };
        body.spine = new Transform[wide.Length];
        Transform parent = Joint("Middle", body.transform, new Vector3(0f, 0.78f, 0.95f));
        for (int i = 0; i < wide.Length; i++)
        {
            float size = wide[i];
            parent = body.spine[i] = Joint("Spine" + i, parent, i == 0 ? Vector3.zero : new Vector3(0f, i < 4 ? 0f : -0.1f, i < 4 ? -0.6f : -0.5f));
            Part("Hide", parent, RockMesh(i % 3 + 1), Vector3.zero, new Vector3(size * 0.78f, size * 0.62f, 0.5f), none, hide);
            Part("Armor", parent, ArmorMesh(), Vector3.up * -0.05f, new Vector3(size, size * 0.92f, 0.95f), Quaternion.Euler(9f, 0f, 0f), armor);
            // 甲片的缝里透出光
            if (i < 5) Part("Seam", parent, RockMesh(2), new Vector3(0f, 0.02f, -0.36f), new Vector3(size * 0.86f, size * 0.78f, 0.1f), none, glow);
            // 背上两排往后倒的晶簇
            if (i > 3) continue;
            foreach (int right in new[] { -1, 1 })
                Part("Crystal", parent, SpikeMesh(), new Vector3(right * size * 0.36f, size * 0.72f, -0.05f), new Vector3(0.14f, i == 1 || i == 2 ? 0.72f : 0.48f, 0.14f), Quaternion.Euler(-32f, 0f, right * -20f), gem);
        }

        // 又低又尖的头，像一把铲子
        body.head = Joint("Head", body.transform, new Vector3(0f, 0.72f, 1.35f));
        Part("Skull", body.head, RockMesh(3), new Vector3(0f, 0f, 0.15f), new Vector3(0.42f, 0.34f, 0.5f), none, hide);
        Part("Snout", body.head, SpikeMesh(), new Vector3(0f, -0.06f, 0.35f), new Vector3(0.3f, 0.75f, 0.2f), Quaternion.Euler(98f, 0f, 0f), hide);
        Part("Brow", body.head, ArmorMesh(), new Vector3(0f, 0.02f, 0.12f), new Vector3(0.45f, 0.42f, 0.7f), Quaternion.Euler(10f, 0f, 0f), armor);
        foreach (int right in new[] { -1, 1 })
        {
            Part("Eye", body.head, RockMesh(2), new Vector3(right * 0.3f, 0.06f, 0.5f), new Vector3(0.08f, 0.07f, 0.11f), none, glow);
            Part("Tusk", body.head, SpikeMesh(), new Vector3(right * 0.26f, -0.12f, 0.45f), new Vector3(0.08f, 0.5f, 0.08f), Quaternion.Euler(62f, right * -18f, 0f), claw);
        }
        body.mouth = Joint("Mouth", body.head, Vector3.forward);

        body.legs = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            int right = i % 2 == 0 ? -1 : 1;
            bool front = i < 2;
            float big = front ? 1f : 0.78f;
            Transform leg = body.legs[i] = Joint("Leg" + i, body.transform, new Vector3(right * 0.78f, 0.72f, front ? 0.72f : -0.95f));
            Part("Thigh", leg, RockMesh(1), new Vector3(right * 0.08f, -0.1f, 0f), new Vector3(0.32f, 0.42f, 0.38f) * big, none, armor);
            Part("Foot", leg, RockMesh(3), new Vector3(right * 0.14f, -0.5f, 0.12f), new Vector3(0.28f, 0.22f, 0.36f) * big, none, hide);
            for (int k = -1; k <= 1; k++)
                Part("Claw", leg, SpikeMesh(), new Vector3(right * 0.14f + k * 0.16f * big, -0.55f, 0.35f * big), new Vector3(0.07f, front ? 0.52f : 0.26f, 0.09f), Quaternion.Euler(100f, k * 14f, 0f), claw);
        }

        // 藏在地下时，地面上的裂缝
        Shape split = new Shape();
        Cracks(split, 1.7f, 7, 71);
        body.crack = Part("Crack", beast.transform, split.Save("BeastCrack"), Vector3.up * 0.05f, Vector3.one, none, glow);

        // 攻击用的岩刺，平时缩着看不见
        Shape small = new Shape();
        Cracks(small, beast.fireRadius, 6, 72);
        RockSpikes spikes = new GameObject("Spikes" + side, typeof(RockSpikes)).GetComponent<RockSpikes>();
        spikes.transform.SetParent(beast.transform, false);
        beast.spikes = spikes;
        spikes.crack = Part("Crack", spikes.transform, small.Save("SpikeCrack"), Vector3.up * 0.06f, Vector3.zero, none, glow);
        spikes.spikes = new Transform[8];
        Random.InitState(73);
        for (int i = 0; i < 8; i++)
        {
            Vector2 spot = i == 0 ? Vector2.zero : Turned(i * 360f / 7f, 1.05f);
            Transform one = spikes.spikes[i] = Joint("Spike" + i, spikes.transform, new Vector3(spot.x, 0f, spot.y));
            Part("Rock", one, SpikeMesh(), Vector3.down * 0.1f, new Vector3(0.36f, i == 0 ? 2.1f : Random.Range(1.5f, 2.2f), 0.36f), Quaternion.Euler(spot.y * 22f, 0f, spot.x * -22f), armor);
            Part("Tip", one, SpikeMesh(), Vector3.down * 0.1f, new Vector3(0.17f, 2.4f, 0.17f), Quaternion.Euler(spot.y * 22f, 0f, spot.x * -22f), gem);
            one.gameObject.SetActive(false);
        }
        Free(beast);
        // 编辑器里也先藏在地下
        body.transform.localPosition = Vector3.down * 2.6f;
        return beast;
    }

    // 从中间往外裂的几道折线
    static void Cracks(Shape shape, float radius, int count, int seed)
    {
        Random.InitState(seed);
        for (int i = 0; i < count; i++)
        {
            float angle = i * 360f / count + Random.Range(-14f, 14f);
            Vector2 from = Vector2.zero;
            for (int k = 1; k <= 4; k++)
            {
                Vector2 to = Turned(angle + Random.Range(-16f, 16f), radius * k / 4f);
                Stroke(shape, new Vector3(from.x, 0f, from.y), new Vector3(to.x, 0f, to.y), Vector3.up, 0.13f * (1.15f - k * 0.25f));
                from = to;
            }
        }
    }

    // 一片拱形的岩甲：前窄后宽，后边一圈是锯齿
    static Mesh ArmorMesh()
    {
        Shape shape = new Shape();
        const int count = 8;
        Vector3 At(int i, float size, float z)
        {
            float angle = Mathf.Lerp(-108f, 108f, i / (float)count);
            Vector2 p = Turned(angle, size);
            return new Vector3(p.x, p.y, z);
        }
        for (int i = 0; i < count; i++)
        {
            Vector3 a = At(i, 0.80f, 0.42f), b = At(i + 1, 0.80f, 0.42f);
            Vector3 c = At(i + 1, 1.02f, i % 2 == 0 ? -0.52f : -0.36f), d = At(i, 1.02f, i % 2 == 0 ? -0.36f : -0.52f);
            shape.Face(a, b, c, d);
            shape.Face(d, c, b, a);
        }
        return shape.Save("BeastPlate");
    }

    // 会动的东西不能标成静态
    static void Free(Component root)
    {
        foreach (Transform part in root.GetComponentsInChildren<Transform>())
            GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
    }

    static Guardian BuildDragon(bool enemy)
    {
        string side = enemy ? "Enemy" : "Ally";
        Color light = enemy ? new Color(1f, 0.35f, 0.12f) : new Color(0.2f, 0.65f, 1f);
        Material scale = Plain("Dragon" + side, enemy ? new Color(0.36f, 0.13f, 0.12f) : new Color(0.15f, 0.22f, 0.38f));
        Material skin = Plain("DragonWing" + side, enemy ? new Color(0.62f, 0.24f, 0.14f) : new Color(0.24f, 0.44f, 0.66f));
        Material horn = Plain("DragonHorn", new Color(0.78f, 0.72f, 0.6f));
        Material glow = RuneMaterial("DragonGlow" + side, light);

        // 守在基地前面靠边的地方，不挡小兵的路
        Guardian guardian = NewGuardian<Guardian>("基地守护龙", enemy, new Vector3(-19f, 0f, -19f), 1.1f);
        // 守水晶时落在小湾外面，撤下来以后趴在霜符塔旁边
        Posts(guardian, new Vector3(-10.5f, 0f, -18.5f), new Vector3(-10f, 0f, -31.5f), new Vector3(-19f, 0f, -19f));
        guardian.health = 650;
        guardian.attackDamage = 24;
        guardian.barHeight = 4f;
        guardian.barWidth = 100f;
        guardian.expReward = 50;

        DragonBody dragon = new GameObject("Body", typeof(DragonBody)).GetComponent<DragonBody>();
        dragon.transform.SetParent(guardian.transform, false);

        // 关节是空物体，负责转；石块一样的形状挂在关节下面，负责好看
        Transform Joint(string name, Transform parent, Vector3 at)
        {
            Transform joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = at;
            return joint;
        }
        Transform Part(string name, Transform parent, Mesh mesh, Vector3 at, Vector3 size, Material material)
        {
            Transform part = MeshObject(name, parent, mesh, material).transform;
            part.localPosition = at;
            part.localRotation = Quaternion.identity;
            part.localScale = size;
            return part;
        }

        Part("Chest", dragon.transform, RockMesh(1), new Vector3(0f, 0f, 0.35f), new Vector3(0.62f, 0.56f, 0.8f), scale);
        Part("Hip", dragon.transform, RockMesh(2), new Vector3(0f, -0.05f, -0.55f), new Vector3(0.5f, 0.46f, 0.75f), scale);
        Part("Heart", dragon.transform, RockMesh(3), new Vector3(0f, -0.2f, 0.75f), new Vector3(0.3f, 0.3f, 0.4f), glow);
        foreach (int leg in new[] { -1, 1 })
        {
            Part("FrontLeg", dragon.transform, RockMesh(2), new Vector3(leg * 0.42f, -0.35f, 0.55f), new Vector3(0.16f, 0.34f, 0.2f), scale);
            Part("BackLeg", dragon.transform, RockMesh(3), new Vector3(leg * 0.4f, -0.35f, -0.7f), new Vector3(0.2f, 0.38f, 0.28f), scale);
        }
        // 背上一排刺
        for (int i = 0; i < 4; i++)
            Part("Spike", dragon.transform, SpikeMesh(), new Vector3(0f, 0.42f - i * 0.03f, 0.7f - i * 0.45f), new Vector3(0.12f, 0.4f, 0.18f), horn);

        dragon.neck = new Transform[4];
        Transform parent = dragon.transform;
        for (int i = 0; i < 4; i++)
        {
            parent = dragon.neck[i] = Joint("Neck" + i, parent, i == 0 ? new Vector3(0f, 0.12f, 0.95f) : Vector3.forward * 0.42f);
            Part("Scale", parent, RockMesh(i % 3 + 1), Vector3.forward * 0.2f, new Vector3(0.3f, 0.3f, 0.36f) * (1f - i * 0.1f), scale);
        }
        Transform head = Joint("Head", parent, Vector3.forward * 0.5f);
        Part("Skull", head, RockMesh(3), new Vector3(0f, 0.04f, 0.1f), new Vector3(0.34f, 0.27f, 0.4f), scale);
        Part("Snout", head, RockMesh(1), new Vector3(0f, -0.02f, 0.5f), new Vector3(0.2f, 0.15f, 0.36f), scale);
        foreach (int eye in new[] { -1, 1 })
        {
            Part("Eye", head, RockMesh(2), new Vector3(eye * 0.25f, 0.12f, 0.28f), new Vector3(0.08f, 0.06f, 0.1f), glow);
            Part("Horn", head, SpikeMesh(), new Vector3(eye * 0.18f, 0.2f, -0.12f), new Vector3(0.1f, 0.62f, 0.1f), horn).localRotation = Quaternion.Euler(-55f, eye * 14f, 0f);
        }
        dragon.mouth = Joint("Mouth", head, Vector3.forward * 0.85f);

        dragon.tail = new Transform[6];
        parent = dragon.transform;
        for (int i = 0; i < 6; i++)
        {
            float thin = 1f - i * 0.14f;
            parent = dragon.tail[i] = Joint("Tail" + i, parent, i == 0 ? new Vector3(0f, 0f, -1.1f) : Vector3.back * 0.46f);
            Part("Scale", parent, RockMesh(i % 3 + 1), Vector3.back * 0.22f, new Vector3(0.28f * thin, 0.26f * thin, 0.34f), scale);
        }
        Part("TailTip", parent, SpikeMesh(), Vector3.back * 0.5f, new Vector3(0.22f, 0.6f, 0.08f), glow).localRotation = Quaternion.Euler(-90f, 0f, 0f);

        dragon.rightWing = Wing(1f, out dragon.rightTip);
        dragon.leftWing = Wing(-1f, out dragon.leftTip);
        Transform Wing(float right, out Transform tip)
        {
            string name = right > 0f ? "Right" : "Left";
            Transform wing = Joint(name + "Wing", dragon.transform, new Vector3(right * 0.4f, 0.3f, 0.45f));
            Part("Skin", wing, WingMesh(name + "In", right, new Vector2(0f, 0.15f), new Vector2(1.5f, 0.45f), new Vector2(1.5f, -1.1f), new Vector2(0.8f, -0.85f), new Vector2(0f, -1.1f)), Vector3.zero, Vector3.one, skin);
            Part("Bone", wing, RockMesh(1), new Vector3(right * 0.75f, 0.02f, 0.3f), new Vector3(0.82f, 0.09f, 0.1f), scale).localRotation = Quaternion.Euler(0f, right * -11f, 0f);
            tip = Joint(name + "Tip", wing, new Vector3(right * 1.5f, 0f, 0f));
            Part("Skin", tip, WingMesh(name + "Out", right, new Vector2(0f, 0.45f), new Vector2(1.9f, -0.35f), new Vector2(1.15f, -0.6f), new Vector2(0.95f, -1.25f), new Vector2(0.45f, -0.9f), new Vector2(0f, -1.1f)), Vector3.zero, Vector3.one, skin);
            Part("Bone", tip, RockMesh(2), new Vector3(right * 0.9f, 0.02f, 0.08f), new Vector3(1.02f, 0.07f, 0.08f), scale).localRotation = Quaternion.Euler(0f, right * 23f, 0f);
            Part("Claw", tip, SpikeMesh(), new Vector3(0f, 0f, 0.45f), new Vector3(0.09f, 0.3f, 0.09f), horn).localRotation = Quaternion.Euler(70f, 0f, 0f);
            return wing;
        }

        Free(guardian);
        dragon.transform.localPosition = Vector3.up * 0.45f;
        dragon.transform.localScale = Vector3.one;
        return guardian;
    }

    // 一根四棱锥，角、爪子和背刺都用它
    static Mesh SpikeMesh()
    {
        Shape shape = new Shape();
        Vector3 Foot(int i) { return Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward; }
        for (int i = 0; i < 4; i++) shape.Face(Foot(i + 1), Vector3.up, Foot(i));
        return shape.Save("Spike");
    }

    // 翅膀的一片膜。outline 是从上往下看的轮廓，正反两面都要画
    static Mesh WingMesh(string name, float right, params Vector2[] outline)
    {
        Shape shape = new Shape();
        Vector3[] points = outline.Select(p => new Vector3(p.x * right, 0f, p.y)).ToArray();
        for (int i = 1; i + 1 < points.Length; i++)
        {
            shape.Face(points[0], points[i], points[i + 1]);
            shape.Face(points[0], points[i + 1], points[i]);
        }
        return shape.Save("Wing" + name);
    }
}
