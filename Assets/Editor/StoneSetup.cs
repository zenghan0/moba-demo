using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

// 浮空的石头：桥、野怪石台和石灵。形状三张地图共用，颜色跟着各自的配方
public static partial class MapSetup
{
    // 攒一堆面，最后存成一个网格
    private class Shape
    {
        public readonly List<Vector3> points = new List<Vector3>();
        public readonly List<int> corners = new List<int>();

        public void Face(params Vector3[] face) { AddFace(points, corners, Vector3.zero, Quaternion.identity, face); }

        public Mesh Save(string name) { return SaveMesh(name, points, new List<Vector2>(new Vector2[points.Count]), corners); }
    }

    // ---------- 浮空石板 ----------

    // 一块石板：上面平，边上磨掉一圈棱角，下面越来越小。outline 从上往下看按顺时针排列
    static void Slab(Shape shape, Vector2[] outline, float thick, Func<Vector2, float> top)
    {
        Vector2 middle = outline.Aggregate(Vector2.zero, (sum, p) => sum + p) / outline.Length;
        Vector3 At(int i, float size, float down)
        {
            Vector2 p = middle + (outline[i % outline.Length] - middle) * size;
            return new Vector3(p.x, top(p) - down, p.y);
        }

        int count = outline.Length;
        shape.Face(Enumerable.Range(0, count).Select(i => At(i, 0.93f, 0f)).ToArray());
        shape.Face(Enumerable.Range(0, count).Reverse().Select(i => At(i, 0.45f, thick)).ToArray());
        for (int i = 0; i < count; i++)
        {
            shape.Face(At(i + 1, 1f, 0.07f), At(i + 1, 0.93f, 0f), At(i, 0.93f, 0f), At(i, 1f, 0.07f));
            shape.Face(At(i + 1, 0.94f, thick * 0.5f), At(i + 1, 1f, 0.07f), At(i, 1f, 0.07f), At(i, 0.94f, thick * 0.5f));
            shape.Face(At(i + 1, 0.45f, thick), At(i + 1, 0.94f, thick * 0.5f), At(i, 0.94f, thick * 0.5f), At(i, 0.45f, thick));
        }
    }

    // 长方形切掉四个角，每个角切得不一样多，看起来像敲出来的
    static Vector2[] RoughBox(float left, float right, float back, float front)
    {
        float Cut() { return Random.Range(0.1f, 0.32f); }
        return new[]
        {
            new Vector2(left, back + Cut()), new Vector2(left, front - Cut()),
            new Vector2(left + Cut(), front), new Vector2(right - Cut(), front),
            new Vector2(right, front - Cut()), new Vector2(right, back + Cut()),
            new Vector2(right - Cut(), back), new Vector2(left + Cut(), back),
        };
    }

    static float GroundTop(Vector2 p)
    {
        return Ground.HeightAt(new Vector3(p.x, 0f, p.y));
    }

    // ---------- 符文 ----------

    // 一笔：细长的四边形，两面都画，从哪边看都有
    static void Stroke(Shape shape, Vector3 from, Vector3 to, Vector3 normal, float width)
    {
        Vector3 side = Vector3.Cross(normal, to - from).normalized * width / 2f;
        shape.Face(from - side, to - side, to + side, from + side);
        shape.Face(from + side, to + side, to - side, from - side);
    }

    // 自己编的符文：一根竖，加两三笔随机的斜线
    static void Rune(Shape shape, Vector3 center, Vector3 right, Vector3 up, float size)
    {
        Vector3 normal = Vector3.Cross(up, right);
        Vector3 At(float x, float y) { return center + right * x * size + up * y * size; }

        Stroke(shape, At(0f, -1f), At(0f, 1f), normal, size * 0.2f);
        int count = Random.Range(2, 4);
        for (int i = 0; i < count; i++)
        {
            float side = Random.value < 0.5f ? -1f : 1f, start = 0.9f - i * 0.75f;
            float turn = Random.value < 0.5f ? -0.45f : 0.45f;
            Stroke(shape, At(0f, start - 0.3f), At(side * 0.6f, start - 0.3f + turn), normal, size * 0.2f);
            if (Random.value < 0.4f) Stroke(shape, At(side * 0.6f, start - 0.3f + turn), At(0f, start - 0.6f), normal, size * 0.2f);
        }
    }

    // 地上的光圈
    static void Circle(Shape shape, Vector3 center, float radius, float width)
    {
        for (int i = 0; i < 40; i++)
        {
            if (i % 10 == 0) continue; // 留几个缺口，像刻出来的
            Vector3 a = center + Quaternion.Euler(0f, i * 9f, 0f) * Vector3.forward * radius;
            Vector3 b = center + Quaternion.Euler(0f, i * 9f + 9f, 0f) * Vector3.forward * radius;
            Stroke(shape, a, b, Vector3.up, width);
        }
    }

    // 不受光照影响的材质，颜色比 1 还亮，配合画面的泛光就像在发光
    static Material RuneMaterial(string name, Color color)
    {
        Material glow = LoadOrCreate(name, "Universal Render Pipeline/Unlit");
        glow.color = color * 2.2f;
        EditorUtility.SetDirty(glow);
        return glow;
    }

    // ---------- 桥 ----------

    static void Bridge(Transform root)
    {
        Random.InitState(5);
        Shape stones = new Shape(), runes = new Shape();
        Vector2 half = Ground.BridgeHalf;
        const int rows = 7;
        float deep = half.y * 2f / rows;

        for (int row = 0; row < rows; row++)
        {
            float back = -half.y + row * deep, left = -half.x + Random.Range(-0.45f, 0.35f), end = half.x + Random.Range(-0.35f, 0.45f);
            // 每排两三块，接缝的位置随机，不会对齐
            float[] cuts = row % 2 == 0
                ? new[] { left, Random.Range(-1.4f, -0.7f), Random.Range(0.8f, 1.6f), end }
                : new[] { left, Random.Range(-0.5f, 0.6f), end };

            for (int i = 0; i + 1 < cuts.Length; i++)
            {
                float lift = Random.Range(-0.03f, 0.03f);
                Slab(stones, RoughBox(cuts[i] + 0.07f, cuts[i + 1] - 0.07f, back + 0.07f, back + deep - 0.07f),
                    Random.Range(0.42f, 0.6f), p => GroundTop(p) + lift);

                if (row == 3 || Random.value > 0.45f) continue;
                Vector2 middle = new Vector2((cuts[i] + cuts[i + 1]) / 2f, back + deep / 2f);
                Vector3 up = new Vector3(0f, GroundTop(middle + Vector2.up * 0.3f) - GroundTop(middle - Vector2.up * 0.3f), 0.6f).normalized;
                Rune(runes, new Vector3(middle.x, GroundTop(middle) + 0.05f, middle.y), Vector3.right, up, 0.32f);
            }
        }

        // 桥中央的大符文
        Vector3 heart = new Vector3(0f, Ground.BridgeRise + 0.05f, 0f);
        Circle(runes, heart, 0.95f, 0.08f);
        Rune(runes, heart, Vector3.right, Vector3.forward, 0.55f);

        Material slab = Plain(look.prefix + "Slab", look.slab), glow = RuneMaterial(look.prefix + "Rune", look.rune);
        MeshObject("Stones", root, stones.Save("BridgeStones"), slab);
        MeshObject("Runes", root, runes.Save("BridgeRunes"), glow);

        foreach (int side in new[] { -1, 1 })
            foreach (int end in new[] { -1, 1 })
                Pillar(root, new Vector3(side * 3.95f, 0.3f, end * 4.3f), slab, glow, look.rune);

        // 桥两边飘着的碎石
        Mesh[] chips = { RockMesh(1), RockMesh(2), RockMesh(3) };
        for (int i = 0; i < 26; i++)
        {
            // 离桥越远的越小，像从桥上掉下来却停在半空
            float away = Random.value;
            Vector3 place = new Vector3((i % 2 == 0 ? 1f : -1f) * (4.1f + away * 1.6f), Random.Range(0.2f, 1.3f), Random.Range(-2.6f, 2.6f));
            Float(MeshObject("Chip", root, chips[i % 3], slab), place, Mathf.Lerp(0.5f, 0.12f, away), 14f);
        }

        PointLight(root, new Vector3(0f, 0.15f, 0f), look.rune, 7f, 5f);
    }

    // 浮空石碑：上细下粗，正反两面刻着符文
    static void Pillar(Transform root, Vector3 place, Material slab, Material glow, Color color)
    {
        Shape stone = new Shape(), rune = new Shape();
        Vector3 Ring(int i, float size, float y) { return Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * size + Vector3.up * y; }
        for (int i = 0; i < 4; i++)
        {
            stone.Face(Vector3.zero, Ring(i + 1, 0.42f, 0.35f), Ring(i, 0.42f, 0.35f));
            stone.Face(Ring(i + 1, 0.42f, 0.35f), Ring(i + 1, 0.3f, 1.7f), Ring(i, 0.3f, 1.7f), Ring(i, 0.42f, 0.35f));
            stone.Face(Ring(i + 1, 0.3f, 1.7f), Vector3.up * 2f, Ring(i, 0.3f, 1.7f));
        }
        Random.InitState(8);
        Rune(rune, new Vector3(0f, 1.05f, -0.285f), Vector3.right, new Vector3(0f, 1f, 0.06f).normalized, 0.42f);
        Rune(rune, new Vector3(0f, 1.05f, 0.285f), Vector3.left, new Vector3(0f, 1f, -0.06f).normalized, 0.42f);

        GameObject pillar = MeshObject("Pillar", root, stone.Save("Pillar"), slab);
        MeshObject("Rune", pillar.transform, rune.Save("PillarRune"), glow);
        PointLight(pillar.transform, Vector3.up * 1.1f, color, 5f, 3f);
        Float(pillar, place, 1f, 0f);
    }

    // ---------- 野怪空地 ----------

    static void Camps(Transform root)
    {
        Material slab = Plain(look.prefix + "Slab", look.slab);
        Material rock = MakeMaterial(look.prefix + "KayBuildings", look.palette, look.stone);

        for (int side = 0; side < 2; side++)
        {
            // 左边紫焰，右边黄岩，石台的光和石灵同色
            BuffKind kind = (BuffKind)side;
            Vector3 center = Ground.Camps[side];
            Random.InitState(20 + side);
            Shape stones = new Shape(), runes = new Shape();
            float Top(Vector2 p) { return Ground.StoneRise; }

            // 中间一块圆的，外面一圈扇形的
            Slab(stones, Enumerable.Range(0, 10).Select(i => Turned(i * 36f, 1.2f)).ToArray(), 0.42f, Top);
            for (int i = 0; i < 7; i++)
            {
                float from = i * 360f / 7f + 2.5f, to = (i + 1) * 360f / 7f - 2.5f, far = Ground.StoneRadius + Random.Range(-0.2f, 0.15f);
                Slab(stones, new[] { Turned(from + 3f, 1.34f), Turned(from, far), Turned((from + to) / 2f, far + 0.08f), Turned(to, far), Turned(to - 3f, 1.34f) }, 0.42f, Top);

                Vector2 spot = Turned((from + to) / 2f, 2.25f);
                Vector3 outward = new Vector3(spot.x, 0f, spot.y).normalized;
                Rune(runes, new Vector3(spot.x, Ground.StoneRise + 0.04f, spot.y), Vector3.Cross(Vector3.up, outward), outward, 0.34f);
            }
            Circle(runes, Vector3.up * (Ground.StoneRise + 0.04f), 1.02f, 0.07f);

            GameObject platform = MeshObject("Platform", root, stones.Save("Platform" + side), slab);
            platform.transform.position = center;
            MeshObject("Runes", platform.transform, runes.Save("PlatformRunes" + side), RuneMaterial("Rune" + kind, Hero.BuffColor(kind))).transform.localPosition = Vector3.zero;
            PointLight(platform.transform, Vector3.up * 0.25f, Hero.BuffColor(kind), 7f, 5f);

            // 用石头围住：走不过去的地方，看起来也要走不过去
            void Wall(float x, float z)
            {
                Place(Pick("Nature/rock_single_A", "Nature/rock_single_B", "Props/rock_single_C", "Nature/rock_single_D", "Props/rock_single_E"),
                    x, z, Random.Range(4.2f, 6.2f), root, rock, Random.Range(0, 360));
            }

            // 空地外圈，对着水路的一边留口子
            for (float angle = 0f; angle < 360f; angle += 17f)
            {
                Vector2 spot = Turned(angle, Ground.CampRadius + 0.75f);
                float x = center.x + spot.x, z = center.z + spot.y;
                bool open = Mathf.Abs(x) < Mathf.Abs(center.x) && Mathf.Abs(z - RiverZ(x)) < Ground.PathHalf + 0.7f
                    || Ground.ToTrail(new Vector3(x, 0f, z)) < 0.5f;
                if (!open) Wall(x, z);
            }

            // 水路两岸
            foreach (int bank in new[] { -1, 1 })
                for (float x = 11.9f; x < Mathf.Abs(center.x) - Ground.CampRadius; x += 1.3f)
                    Wall(x * Mathf.Sign(center.x), RiverZ(x * Mathf.Sign(center.x)) + bank * (Ground.PathHalf + 0.8f));
        }
    }

    static Vector2 Turned(float angle, float radius)
    {
        return new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad)) * radius;
    }

    // ---------- 石灵 ----------

    [MenuItem("地图/6 放两只石灵")]
    public static void Monsters()
    {
        GameObject old = GameObject.Find("Monsters");
        if (old != null) Object.DestroyImmediate(old);
        Transform root = new GameObject("Monsters").transform;

        for (int side = 0; side < 2; side++)
        {
            Vector3 place = Ground.Camps[side];
            GameObject golem = Golem((BuffKind)side, root);
            golem.transform.position = place + Vector3.up * Ground.HeightAt(place);
            golem.transform.rotation = Quaternion.Euler(0f, 180f + (side == 0 ? -35f : 35f), 0f);
        }

        Done();
    }

    static GameObject Golem(BuffKind kind, Transform root)
    {
        bool amber = kind == BuffKind.Amber;
        Material stone = Plain("Golem" + kind, amber ? new Color(0.46f, 0.36f, 0.22f) : new Color(0.33f, 0.29f, 0.42f));
        Material glow = RuneMaterial("GolemGlow" + kind, Hero.BuffColor(kind));

        GameObject golem = new GameObject(amber ? "黄岩石灵" : "紫焰石灵", typeof(SphereCollider), typeof(Monster));
        golem.transform.SetParent(root);
        SphereCollider body = golem.GetComponent<SphereCollider>();
        body.center = Vector3.up * 1.2f;
        body.radius = 1.2f;

        // 紫焰打人疼，黄岩更扛打
        Monster monster = golem.GetComponent<Monster>();
        monster.gift = kind;
        monster.health = amber ? 640 : 520;
        monster.attackDamage = amber ? 22 : 28;
        monster.radius = 0.9f;
        monster.barHeight = 3.4f;
        monster.barWidth = 100f;
        monster.expReward = 60;
        monster.face = UISetup.Sprite("Golem" + kind);

        GolemBody parts = new GameObject("Body", typeof(GolemBody)).GetComponent<GolemBody>();
        parts.transform.SetParent(golem.transform, false);

        Transform Add(string name, Mesh mesh, Vector3 place, Vector3 size, Material material)
        {
            GameObject part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parts.transform, false);
            part.transform.localPosition = place;
            part.transform.localScale = size;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }
        Transform Part(string name, int shape, Vector3 place, Vector3 size, Material material) { return Add(name, RockMesh(shape), place, size, material); }

        // 黄岩又宽又矮、拳头大；紫焰瘦一些
        float wide = amber ? 1.18f : 0.92f;
        Vector3 fist = new Vector3(0.44f, 0.5f, 0.46f) * (amber ? 1.35f : 0.95f);
        Part("Hip", 2, new Vector3(0f, 0.55f, 0f), new Vector3(0.55f * wide, 0.42f, 0.48f), stone);
        Transform chest = Part("Chest", 1, new Vector3(0f, 1.4f, 0f), new Vector3(0.95f * wide, 0.72f, 0.72f), stone);
        Transform head = Part("Head", 3, new Vector3(0f, amber ? 2.15f : 2.35f, 0.22f), new Vector3(0.44f, 0.38f, 0.42f), stone);
        Part("LeftShoulder", 2, new Vector3(-1.05f * wide, 1.85f, 0f), Vector3.one * 0.44f * wide, stone);
        Part("RightShoulder", 3, new Vector3(1.05f * wide, 1.85f, 0f), Vector3.one * 0.44f * wide, stone);
        parts.leftFist = Part("LeftFist", 1, new Vector3(-1.25f * wide, 0.85f, 0.3f), fist, stone);
        parts.rightFist = Part("RightFist", 2, new Vector3(1.25f * wide, 0.85f, 0.3f), fist, stone);

        if (amber)
        {
            // 背上三块盾一样的石板
            for (int i = -1; i <= 1; i++)
                Part("Plate", 2, new Vector3(i * 0.62f, 1.95f - Mathf.Abs(i) * 0.2f, -0.62f), new Vector3(0.36f, 0.6f, 0.14f), stone)
                    .localRotation = Quaternion.Euler(-18f, i * -24f, i * -16f);
        }
        else
        {
            // 背上和肩上长着发光的紫晶
            Vector3[] spots = { new Vector3(0f, 1.8f, -0.45f), new Vector3(-0.5f, 1.75f, -0.35f), new Vector3(0.5f, 1.75f, -0.35f), new Vector3(-1f, 2.05f, 0f), new Vector3(1f, 2.05f, 0f) };
            for (int i = 0; i < spots.Length; i++)
                Add("Crystal", CrystalMesh(i % 3 + 1), spots[i], Vector3.one * (i == 0 ? 0.5f : 0.32f), glow)
                    .localRotation = Quaternion.Euler(-25f, 0f, spots[i].x * -30f);
        }

        // 眼睛和胸口的核心贴在石头上，跟着它一起动
        void Glow(string name, Transform on, Vector3 offset, Vector3 size)
        {
            Transform made = Part(name, 3, on.localPosition + offset, size, glow);
            made.SetParent(on, true);
        }
        Glow("LeftEye", head, new Vector3(-0.17f, 0.03f, 0.36f), new Vector3(0.09f, 0.05f, 0.07f));
        Glow("RightEye", head, new Vector3(0.17f, 0.03f, 0.36f), new Vector3(0.09f, 0.05f, 0.07f));
        Glow("Core", chest, new Vector3(0f, 0.02f, 0.66f), new Vector3(0.24f, 0.3f, 0.14f));
        PointLight(chest, new Vector3(0f, 0f, 1.6f), Hero.BuffColor(kind), 4f, 3f);
        return golem;
    }

    // ---------- 小工具 ----------

    // 不规则的小石块：把球分成几圈几瓣，每个点随机推近推远一点
    static Mesh RockMesh(int seed)
    {
        Random.State before = Random.state;
        Random.InitState(seed * 31);
        const int around = 7, rings = 4;
        Vector3[,] grid = new Vector3[rings + 1, around];
        for (int r = 0; r <= rings; r++)
        {
            float tilt = Mathf.PI * r / rings, push = Random.Range(0.85f, 1.05f);
            for (int i = 0; i < around; i++)
            {
                float turn = (i + (r % 2) * 0.5f) * 2f * Mathf.PI / around;
                if (r > 0 && r < rings) push = Random.Range(0.82f, 1.12f);
                grid[r, i] = new Vector3(Mathf.Sin(tilt) * Mathf.Sin(turn), Mathf.Cos(tilt), Mathf.Sin(tilt) * Mathf.Cos(turn)) * push;
            }
        }

        Shape shape = new Shape();
        for (int r = 0; r < rings; r++)
        for (int i = 0; i < around; i++)
        {
            Vector3 a = grid[r, i], b = grid[r, (i + 1) % around], c = grid[r + 1, i], d = grid[r + 1, (i + 1) % around];
            if (r % 2 == 0)
            {
                shape.Face(c, b, a);
                shape.Face(d, b, c);
            }
            else
            {
                shape.Face(d, b, a);
                shape.Face(c, d, a);
            }
        }
        Random.state = before;
        return shape.Save("Rock" + seed);
    }

    static void PointLight(Transform parent, Vector3 place, Color color, float range, float strength)
    {
        Light light = new GameObject("Light", typeof(Light)).GetComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = place;
        light.color = color;
        light.range = range;
        light.intensity = strength;
    }

    static void Float(GameObject thing, Vector3 place, float size, float spin)
    {
        // 会动的东西不能标成静态
        foreach (Transform part in thing.GetComponentsInChildren<Transform>())
            GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
        thing.transform.position = place;
        thing.transform.localScale = Vector3.one * size;
        thing.AddComponent<Floater>().spin = spin;
    }
}
