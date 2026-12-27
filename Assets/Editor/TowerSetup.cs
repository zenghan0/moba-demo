using System.Linq;
using UnityEditor;
using UnityEngine;

// 符文激光塔：石头底座、刻着符文的塔身、四根石爪托着一颗水晶。三张地图共用
public static partial class MapSetup
{
    [MenuItem("美术/5 换符文激光塔")]
    public static void RuneTowers()
    {
        foreach (bool enemy in new[] { false, true })
        {
            TowerHealth tower = GameObject.Find((enemy ? "Enemy" : "Ally") + "Tower").GetComponent<TowerHealth>();
            foreach (string part in new[] { "Model", "Body" })
            {
                Transform old = tower.transform.Find(part);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }

            // 伤害、射程、血量都不动，只换外形
            BuildTower(tower, enemy);
            tower.barHeight = 6.5f;
            EditorUtility.SetDirty(tower);
        }
        Done();
    }

    static void BuildTower(TowerHealth tower, bool enemy)
    {
        string side = enemy ? "Enemy" : "Ally";
        Color light = enemy ? new Color(1f, 0.26f, 0.14f) : new Color(0.16f, 0.62f, 1f);
        Material stone = Plain("TowerStone" + side, enemy ? new Color(0.25f, 0.20f, 0.23f) : new Color(0.20f, 0.25f, 0.35f));
        Material pale = Plain("TowerPale" + side, enemy ? new Color(0.44f, 0.37f, 0.37f) : new Color(0.40f, 0.46f, 0.56f));
        Material metal = Plain("TowerGold", new Color(0.86f, 0.62f, 0.26f));
        metal.SetFloat("_Metallic", 0.65f);
        metal.SetFloat("_Smoothness", 0.55f);
        Material glow = RuneMaterial("TowerRune" + side, light);
        Material gem = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/CrystalGem" + side + ".mat");

        TowerBody body = new GameObject("Body", typeof(TowerBody)).GetComponent<TowerBody>();
        body.transform.SetParent(tower.transform, false);
        Transform Part(string name, Transform parent, Mesh mesh, Material material)
        {
            Transform part = MeshObject(name, parent, mesh, material).transform;
            part.localPosition = Vector3.zero;
            part.localRotation = Quaternion.identity;
            part.localScale = Vector3.one;
            return part;
        }

        Shape dark = new Shape(), bright = new Shape(), gold = new Shape();
        // 从下到上五段符文，蓄力时依次点亮
        Shape[] runes = Enumerable.Range(0, 5).Select(i => new Shape()).ToArray();
        Random.InitState(60);

        // 底座：两层八角石台，上小下大，边上镶一圈金属
        Prism(dark, 8, 1.62f, 0f, 1.62f, 0.2f);
        Prism(dark, 8, 1.62f, 0.2f, 1.5f, 0.28f);
        Prism(bright, 8, 1.28f, 0.28f, 1.22f, 0.55f);
        Prism(gold, 8, 1.3f, 0.55f, 1.12f, 0.62f);
        Circle(runes[0], Vector3.up * 0.3f, 1.4f, 0.06f);

        // 塔身：一节比一节细，节与节之间露出一圈光
        Prism(dark, 6, 0.98f, 0.62f, 0.72f, 1.25f);
        Prism(runes[1], 6, 0.62f, 1.25f, 0.62f, 1.36f);
        Prism(bright, 6, 0.74f, 1.36f, 0.5f, 3.05f);
        Prism(gold, 6, 0.58f, 3.05f, 0.58f, 3.15f);
        Prism(runes[4], 6, 0.46f, 3.15f, 0.46f, 3.25f);
        Prism(dark, 6, 0.52f, 3.25f, 0.78f, 3.62f);
        Prism(gold, 6, 0.82f, 3.62f, 0.74f, 3.72f);

        // 塔身六个面，每面刻一个符文。面是斜的，符文也跟着往里倒
        for (int i = 0; i < 6; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, i * 60f + 30f, 0f) * Vector3.forward;
            Vector3 up = (Vector3.up * 1.69f - outward * 0.24f * Mathf.Cos(Mathf.PI / 6f)).normalized;
            Vector3 right = Vector3.Cross(outward, Vector3.up);
            Rune(runes[2], outward * 0.602f + Vector3.up * 1.85f, right, up, 0.29f);
            Rune(runes[3], outward * 0.518f + Vector3.up * 2.53f, right, up, 0.27f);
        }

        // 四根石爪，从塔顶张开再往里收，托住水晶
        for (int i = 0; i < 4; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 90f + 45f, 0f);
            Vector3 At(float outwards, float up) { return turn * new Vector3(0f, up, outwards); }
            Horn(dark, turn * Vector3.right, new[] { At(0.55f, 3.6f), At(1f, 3.95f), At(1.18f, 4.5f), At(1.05f, 5.1f), At(0.72f, 5.6f) }, new[] { 0.26f, 0.23f, 0.18f, 0.12f, 0.01f });
            Horn(gold, turn * Vector3.right, new[] { At(0.92f, 3.84f), At(1.09f, 4.08f) }, new[] { 0.27f, 0.25f });
            // 底座四角的小石桩
            Horn(bright, turn * Vector3.right, new[] { At(1.36f, 0.26f), At(1.36f, 0.85f), At(1.36f, 1.15f) }, new[] { 0.17f, 0.12f, 0.01f });
        }

        Part("Stone", body.transform, dark.Save("TowerStone"), stone);
        Part("Pale", body.transform, bright.Save("TowerPale"), pale);
        Part("Gold", body.transform, gold.Save("TowerGold"), metal);
        body.runes = runes.Select((shape, i) => Part("Runes", body.transform, shape.Save("TowerRunes" + i), glow).GetComponent<Renderer>()).ToArray();

        // 水晶：上下两个六棱锥
        Shape jewel = new Shape();
        for (int i = 0; i < 6; i++)
        {
            Vector3 Foot(int k) { return Quaternion.Euler(0f, k * 60f, 0f) * Vector3.forward * 0.42f; }
            jewel.Face(Foot(i + 1), Vector3.up * 0.95f, Foot(i));
            jewel.Face(Foot(i), Vector3.down * 0.7f, Foot(i + 1));
        }
        body.crystal = Part("Crystal", body.transform, jewel.Save("TowerGem"), gem);
        body.crystal.localPosition = Vector3.up * 4.62f;
        tower.muzzle = body.crystal;

        // 两个环套在水晶外面
        Transform hoop = new GameObject("Rings").transform;
        hoop.SetParent(body.transform, false);
        hoop.localPosition = Vector3.up * 4.62f;
        body.outerRing = Part("Outer", hoop, Hoop("TowerRingOuter", 0.86f, 0.13f, 0.05f), metal);
        Shape marks = new Shape();
        for (int i = 0; i < 8; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
            Rune(marks, outward * 0.93f, Vector3.Cross(outward, Vector3.up), Vector3.up, 0.09f);
        }
        Part("Marks", body.outerRing, marks.Save("TowerRingMarks"), glow);
        body.innerRing = Part("Inner", hoop, Hoop("TowerRingInner", 0.64f, 0.05f, 0.04f), glow);

        // 塔身旁边浮着三块刻符文的石板，慢慢绕着走
        body.plates = new GameObject("Plates").transform;
        body.plates.SetParent(body.transform, false);
        Shape slab = new Shape(), sign = new Shape();
        Vector2[] outline = { new Vector2(-0.24f, -0.35f), new Vector2(-0.3f, 0.3f), new Vector2(0f, 0.55f), new Vector2(0.3f, 0.3f), new Vector2(0.24f, -0.35f), new Vector2(0f, -0.6f) };
        Slab(slab, outline, 0.16f, p => 0f);
        Rune(sign, Vector3.up * 0.015f, Vector3.right, Vector3.forward, 0.27f);
        Mesh slabMesh = slab.Save("TowerPlate"), signMesh = sign.Save("TowerPlateRune");
        for (int i = 0; i < 3; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, i * 120f, 0f);
            Transform plate = Part("Plate", body.plates, slabMesh, pale);
            plate.localPosition = turn * new Vector3(0f, 1.95f, 1.12f);
            // 让石板立起来，刻字的一面朝外
            plate.localRotation = turn * Quaternion.LookRotation(Vector3.up, Vector3.forward);
            Part("Rune", plate, signMesh, glow);
        }

        PointLight(body.transform, Vector3.up * 4.6f, light, 7f, 2.2f);
        PointLight(body.transform, new Vector3(0f, 1.3f, -1.5f), light, 5f, 1.4f);
        Free(body);
    }

    // 一节棱柱，侧面和顶面。上下可以不一样粗
    static void Prism(Shape shape, int sides, float low, float from, float high, float to, Vector3 center = default)
    {
        Vector3 At(int i, float size, float y) { return Quaternion.Euler(0f, i * 360f / sides, 0f) * Vector3.forward * size + Vector3.up * y + center; }
        for (int i = 0; i < sides; i++)
            shape.Face(At(i + 1, low, from), At(i + 1, high, to), At(i, high, to), At(i, low, from));
        shape.Face(Enumerable.Range(0, sides).Select(i => At(i, high, to)).ToArray());
    }

    // 沿着几个点弯过去的尖角，每个点上粗细不同
    static void Horn(Shape shape, Vector3 right, Vector3[] path, float[] thick, int sides = 4)
    {
        Vector3[][] rings = new Vector3[path.Length][];
        for (int i = 0; i < path.Length; i++)
        {
            Vector3 along = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            Vector3 front = Vector3.Cross(right, along).normalized;
            // 从尖端往回看按顺时针排，面才朝外
            rings[i] = Enumerable.Range(0, sides).Select(k => k * 2f * Mathf.PI / sides)
                .Select(angle => path[i] + (right * Mathf.Cos(angle) + front * Mathf.Sin(angle)) * thick[i]).ToArray();
        }
        for (int i = 0; i + 1 < path.Length; i++)
            for (int k = 0; k < sides; k++)
                shape.Face(rings[i][k], rings[i][(k + 1) % sides], rings[i + 1][(k + 1) % sides], rings[i + 1][k]);
        shape.Face(rings[path.Length - 1]);
    }

    // 扁扁的环：内外两面加上下两边
    static Mesh Hoop(string name, float radius, float tall, float thick)
    {
        Shape shape = new Shape();
        const int count = 32;
        Vector3 At(int i, float size, float y) { return Quaternion.Euler(0f, i * 360f / count, 0f) * Vector3.forward * size + Vector3.up * y; }
        float far = radius + thick, half = tall / 2f;
        for (int i = 0; i < count; i++)
        {
            shape.Face(At(i + 1, far, -half), At(i + 1, far, half), At(i, far, half), At(i, far, -half));
            shape.Face(At(i, radius, -half), At(i, radius, half), At(i + 1, radius, half), At(i + 1, radius, -half));
            shape.Face(At(i, far, half), At(i + 1, far, half), At(i + 1, radius, half), At(i, radius, half));
            shape.Face(At(i, radius, -half), At(i + 1, radius, -half), At(i + 1, far, -half), At(i, far, -half));
        }
        return shape.Save(name);
    }
}
