using System.Linq;
using UnityEditor;
using UnityEngine;

// 霜符塔、镇守法阵和符文开关的外形。
// 霜符塔：矮矮的石台，三块立石围着一颗冰晶，上面转着一个符文环。三张地图共用
public static partial class MapSetup
{
    [MenuItem("地图/11 放霜符塔、镇守法阵和符文开关")]
    public static void FrostTowers()
    {
        foreach (AuraTower old in Object.FindObjectsByType<AuraTower>()) Object.DestroyImmediate(old.gameObject);
        foreach (RuneSeal old in Object.FindObjectsByType<RuneSeal>()) Object.DestroyImmediate(old.gameObject);
        foreach (bool enemy in new[] { false, true }) 
        {
            BuildFrost(enemy);
            BuildSeal(BuildWard(enemy));
        }
        Done();
    }

    static void BuildFrost(bool enemy)
    {
        GameObject root = new GameObject(enemy ? "红方霜符塔" : "蓝方霜符塔", typeof(CapsuleCollider), typeof(FrostTower));
        // 只写蓝方的位置，红方取反，两边永远对称
        root.transform.position = Ground.FrostPost * (enemy ? -1f : 1f);
        CapsuleCollider box = root.GetComponent<CapsuleCollider>();
        box.radius = 0.9f;
        box.height = 3.4f;
        box.center = Vector3.up * 1.7f;

        FrostTower tower = root.GetComponent<FrostTower>();
        tower.isEnemy = enemy;
        tower.range = 13.5f;
        tower.health = 900;
        tower.damage = 10;
        tower.evolvedDamage = 20;
        tower.radius = 0.8f;
        tower.barHeight = 4.2f;
        tower.barWidth = 80f;
        tower.expReward = 60;

        string side = enemy ? "Enemy" : "Ally";
        Color frost = new Color(0.4f, 0.85f, 1f), team = enemy ? new Color(1f, 0.26f, 0.14f) : new Color(0.16f, 0.62f, 1f);
        Material stone = Plain("FrostStone", new Color(0.42f, 0.52f, 0.62f));
        Material trim = Plain("TowerStone" + side, enemy ? new Color(0.25f, 0.20f, 0.23f) : new Color(0.20f, 0.25f, 0.35f));
        Material glow = RuneMaterial("FrostRune", frost), mark = RuneMaterial("TowerRune" + side, team);

        Transform Part(string name, Transform parent, Mesh mesh, Material material, Vector3 at)
        {
            Transform part = MeshObject(name, parent, mesh, material).transform;
            part.localPosition = at;
            part.localRotation = Quaternion.identity;
            part.localScale = Vector3.one;
            GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
            return part;
        }

        Shape dark = new Shape(), pale = new Shape(), runes = new Shape(), ring = new Shape();
        Prism(dark, 6, 1.25f, 0f, 1.15f, 0.25f);
        Prism(pale, 6, 0.95f, 0.25f, 0.85f, 0.42f);
        Circle(ring, Vector3.up * 0.28f, 1.05f, 0.07f);
        for (int i = 0; i < 3; i++)
        {
            // 立石往外张开一点，尖端朝上，朝外的一面刻符文
            Quaternion turn = Quaternion.Euler(0f, i * 120f, 0f);
            Vector3 At(float outwards, float up) { return turn * new Vector3(0f, up, outwards); }
            Horn(pale, turn * Vector3.right, new[] { At(0.72f, 0.3f), At(0.86f, 1.1f), At(0.9f, 1.9f), At(0.74f, 2.5f) }, new[] { 0.34f, 0.32f, 0.24f, 0.01f });
            Horn(dark, turn * Vector3.right, new[] { At(0.8f, 0.72f), At(0.83f, 0.92f) }, new[] { 0.37f, 0.36f });
            Rune(runes, At(1.2f, 1.35f), Vector3.Cross(turn * Vector3.forward, Vector3.up), Vector3.up, 0.2f);
        }
        Part("Dark", root.transform, dark.Save("FrostDark"), trim, Vector3.zero);
        Part("Pale", root.transform, pale.Save("FrostPale"), stone, Vector3.zero);
        Transform lit = Part("Runes", root.transform, runes.Save("FrostRunes"), glow, Vector3.zero);
        Part("Team", root.transform, ring.Save("FrostTeam"), mark, Vector3.zero);

        // 冰晶：上下两个尖锥，浮在三块石头中间
        Shape gem = new Shape();
        for (int i = 0; i < 6; i++)
        {
            Vector3 Foot(int k) { return Quaternion.Euler(0f, k * 60f, 0f) * Vector3.forward * 0.36f; }
            gem.Face(Foot(i + 1), Vector3.up * 0.9f, Foot(i));
            gem.Face(Foot(i), Vector3.down * 0.7f, Foot(i + 1));
        }
        Material ice = Plain("FrostGem", new Color(0.55f, 0.88f, 1f));
        ice.SetFloat("_Smoothness", 0.9f);
        ice.EnableKeyword("_EMISSION");
        ice.SetColor("_EmissionColor", new Color(0.12f, 0.5f, 0.75f));
        Transform core = Part("Gem", root.transform, gem.Save("FrostGem"), ice, Vector3.up * 1.75f);
        core.gameObject.AddComponent<Floater>().spin = 35f;

        // 顶上的石环，一圈八个符文
        Transform hoop = Part("Ring", root.transform, Hoop("FrostRing", 0.98f, 0.2f, 0.12f), stone, Vector3.up * 2.95f);
        hoop.gameObject.AddComponent<Floater>().spin = -25f;
        Shape signs = new Shape();
        for (int i = 0; i < 8; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
            Rune(signs, outward * 1.12f, Vector3.Cross(outward, Vector3.up), Vector3.up, 0.13f);
        }
        Transform letters = Part("Signs", hoop, signs.Save("FrostSigns"), glow, Vector3.zero);
        PointLight(root.transform, Vector3.up * 1.8f, frost, 6f, 2f);

        // 进化以后才出现：外面多一个大符文环，四块冰晶绕着塔，脚下多一圈光
        Transform extra = new GameObject("Evolved").transform;
        extra.SetParent(root.transform, false);
        Transform wide = Part("BigRing", extra, Hoop("FrostBigRing", 1.65f, 0.26f, 0.15f), stone, Vector3.up * 2.1f);
        wide.gameObject.AddComponent<Floater>().spin = 40f;
        Shape more = new Shape(), shards = new Shape(), foot = new Shape();
        for (int i = 0; i < 12; i++)
        {
            Vector3 outward = Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward;
            Rune(more, outward * 1.83f, Vector3.Cross(outward, Vector3.up), Vector3.up, 0.17f);
        }
        for (int i = 0; i < 4; i++)
        {
            Vector3 middle = Quaternion.Euler(0f, i * 90f + 45f, 0f) * Vector3.forward * 1.6f;
            for (int k = 0; k < 4; k++)
            {
                Vector3 Side(int n) { return middle + Quaternion.Euler(0f, n * 90f, 0f) * Vector3.forward * 0.2f; }
                shards.Face(Side(k + 1), middle + Vector3.up * 0.6f, Side(k));
                shards.Face(Side(k), middle + Vector3.down * 0.45f, Side(k + 1));
            }
        }
        Circle(foot, Vector3.up * 0.06f, 1.7f, 0.1f);
        Transform moreLit = Part("BigSigns", wide, more.Save("FrostBigSigns"), glow, Vector3.zero);
        Transform around = Part("Shards", extra, shards.Save("FrostShards"), ice, Vector3.up * 1.2f);
        around.gameObject.AddComponent<Floater>().spin = -55f;
        Transform halo = Part("Foot", extra, foot.Save("FrostFoot"), glow, Vector3.zero);
        extra.gameObject.SetActive(false);

        tower.evolvedParts = extra.gameObject;
        tower.gem = core;
        tower.lamp = root.GetComponentInChildren<Light>();
    }

    private static readonly Color gold = new Color(1f, 0.74f, 0.26f);

    // 开关和法阵中心共用的图案：两层圆环，中间夹着八个符文
    private const int EmblemRunes = 8;
    static void EmblemRings(Shape shape, Vector3 center)
    {
        Circle(shape, center, 1.58f, 0.09f);
        Circle(shape, center, 0.86f, 0.06f);
    }
    static void EmblemRune(Shape shape, Vector3 center, int i)
    {
        Vector3 outward = Quaternion.Euler(0f, i * 360f / EmblemRunes, 0f) * Vector3.forward;
        Rune(shape, center + outward * 1.22f, Vector3.Cross(Vector3.up, outward), outward, 0.21f);
    }

    // 镇守法阵的外形：全部贴着地面，中心的图案和符文开关一样，边上几个很淡的符文。范围用和霜符塔一样的柔光圈标出
    static WardField BuildWard(bool enemy)
    {
        GameObject root = new GameObject(enemy ? "红方镇守法阵" : "蓝方镇守法阵", typeof(WardField));
        root.transform.position = Ground.WardPost * (enemy ? -1f : 1f);
        WardField field = root.GetComponent<WardField>();
        field.isEnemy = enemy;
        field.range = 10f;
        field.damage = 0;

        string side = enemy ? "Enemy" : "Ally";
        Color team = enemy ? new Color(1f, 0.26f, 0.14f) : new Color(0.16f, 0.62f, 1f);
        Material slate = Plain("WardStone", new Color(0.30f, 0.32f, 0.38f));
        Material line = RuneMaterial("WardLine" + side, team * 1.8f), letter = RuneMaterial("WardRune", gold);
        // 中心的符文和开关上的一样亮，光圈上的淡很多
        Material center = RuneMaterial("WardCenter", new Color(1f, 0.8f, 0.3f) * 1.54f), faint = RuneMaterial("WardFaint", gold * 0.67f);

        Transform Part(string name, Transform parent, Shape shape, Material material)
        {
            Transform part = MeshObject(name, parent, shape.Save("Ward" + name), material).transform;
            part.localPosition = Vector3.zero;
            GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
            return part;
        }
        Vector3 Spot(float angle, float far) { return Quaternion.Euler(0f, angle, 0f) * Vector3.forward * far; }
        void Letters(Shape shape, int count, float far, float size)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 outward = Spot(i * 360f / count, 1f);
                Rune(shape, outward * far, Vector3.Cross(Vector3.up, outward), outward, size);
            }
        }

        Shape slab = new Shape();
        Prism(slab, 12, 1.85f, 0f, 1.75f, 0.05f);
        Part("Slab", root.transform, slab, slate);

        // 只有两层：中心的图案，光圈上几个符文。中间空着，露出草地
        field.layers = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            Shape lines = new Shape(), runes = new Shape();
            if (i == 0)
            {
                EmblemRings(lines, Vector3.zero);
                for (int k = 0; k < EmblemRunes; k++) EmblemRune(runes, Vector3.zero, k);
            }
            else Letters(runes, 6, field.range - 0.5f, 0.34f);
            Transform layer = new GameObject("Layer" + i).transform;
            layer.SetParent(root.transform, false);
            layer.localPosition = Vector3.up * (0.075f + i * 0.004f);
            Floater turning = layer.gameObject.AddComponent<Floater>();
            turning.height = 0f;
            turning.spin = new[] { 12f, -4f }[i];
            if (i == 0) Part("Lines" + i, layer, lines, line);
            Part("Runes" + i, layer, runes, i == 0 ? center : faint);
            field.layers[i] = layer;
        }

        // 锁链：一圈首尾相接的小方环
        Shape chain = new Shape();
        for (int i = 0; i < 10; i++)
        {
            Vector3 middle = Spot(i * 36f, 0.85f), along = Spot(i * 36f + 90f, 0.24f), across = Spot(i * 36f, i % 2 == 0 ? 0.11f : 0.04f);
            Stroke(chain, middle - along - across, middle + along - across, Vector3.up, 0.05f);
            Stroke(chain, middle + along - across, middle + along + across, Vector3.up, 0.05f);
            Stroke(chain, middle + along + across, middle - along + across, Vector3.up, 0.05f);
            Stroke(chain, middle - along + across, middle - along - across, Vector3.up, 0.05f);
        }
        Transform shackle = Part("Shackle", root.transform, chain, letter);
        shackle.gameObject.AddComponent<Floater>().spin = 70f;
        shackle.GetComponent<Floater>().height = 0f;
        shackle.gameObject.SetActive(false);
        field.shackle = shackle.gameObject;

        PointLight(root.transform, Vector3.up * 1.5f, team, 8f, 2f);
        field.lamp = root.GetComponentInChildren<Light>();
        return field;
    }

    // 符文开关：贴着地的八角石板，周围八个能一个个点亮的符文，靠里的一边立着一根短柱
    static void BuildSeal(WardField field)
    {
        GameObject root = new GameObject(field.isEnemy ? "红方符文开关" : "蓝方符文开关", typeof(RuneSeal));
        root.transform.position = Ground.SealPost * (field.isEnemy ? -1f : 1f);
        Material slate = Plain("SealStone", new Color(0.24f, 0.28f, 0.36f));
        Material glow = RuneMaterial("WardRune", gold);

        Renderer Piece(string name, Shape shape, Material material)
        {
            Transform part = MeshObject(name, root.transform, shape.Save(name), material).transform;
            part.localPosition = Vector3.zero;
            GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
            return part.GetComponent<Renderer>();
        }

        Shape slab = new Shape(), frame = new Shape();
        Prism(slab, 8, 1.8f, 0f, 1.7f, 0.05f);
        // 柱子立在边上，不站在中间，免得和踩开关的英雄叠在一起
        Vector3 back = Vector3.forward * 1.75f;
        Prism(slab, 6, 0.42f, 0f, 0.36f, 0.2f, back);
        Prism(slab, 6, 0.27f, 0.2f, 0.2f, 1.35f, back);
        Piece("SealSlab", slab, slate);
        Vector3 up = Vector3.up * 0.075f;
        EmblemRings(frame, up);
        // 柱子顶上浮着一块同样会变暗的晶石
        for (int i = 0; i < 4; i++)
        {
            Vector3 Foot(int k) { return back + Vector3.up * 1.75f + Quaternion.Euler(0f, k * 90f, 0f) * Vector3.forward * 0.18f; }
            frame.Face(Foot(i + 1), back + Vector3.up * 2.1f, Foot(i));
            frame.Face(Foot(i), back + Vector3.up * 1.45f, Foot(i + 1));
        }

        RuneSeal seal = root.GetComponent<RuneSeal>();
        seal.field = field;
        seal.frame = Piece("SealFrame", frame, glow);
        seal.runes = new Renderer[EmblemRunes];
        for (int i = 0; i < EmblemRunes; i++)
        {
            Shape rune = new Shape();
            EmblemRune(rune, up, i);
            seal.runes[i] = Piece("SealRune" + i, rune, glow);
        }
    }
}
