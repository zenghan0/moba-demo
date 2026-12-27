using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

// 每张地图的“配方”：用什么颜色、什么灯光、多放哪些装饰
public static partial class MapSetup
{
    private const string Atlas = Kit + "Buildings/hexagons_medieval.png";

    private class Look
    {
        public string id, title, description, prefix, ground, palette;
        public Color stone = Color.white, slab, rune;
        public Color bushDark, bushLight, tuftDark, tuftLight, flowerA, flowerB;
        public Color[] trees;
        public bool riverPlants;
        // 翠林专用：青苔、遗迹、更细的地面
        public bool mossy;
        public int tufts = 1500;
        public Action<Material> water;
        public Action<Transform> extras;
        public Action<MapTheme> light;
    }

    // ---------- 菜单 ----------

    // 翠林已经在场景里了，只归个类，不重新搭，这样手动拖过的东西不会变
    [MenuItem("地图/1 把现有地图归成翠林")]
    public static void AdoptForest()
    {
        Begin(Forest());
        foreach (string part in new[] { "Plane", "River", "Bushes", "Scenery" })
        {
            GameObject found = GameObject.Find(part);
            if (found != null) found.transform.SetParent(map);
        }

        // 旧草丛误用了同名的 Grass 材质，换成会随风摆的那个
        foreach (Bush bush in map.GetComponentsInChildren<Bush>())
        {
            bush.GetComponent<MeshFilter>().sharedMesh = GrassMesh(bush.halfSize);
            bush.GetComponent<Renderer>().sharedMaterial = ShaderMaterial("BushGrass", "Lane/Grass");
        }
        Finish();
    }

    [MenuItem("地图/2 搭冰川")]
    public static void BuildGlacier() { Build(Glacier()); }

    [MenuItem("地图/3 搭幽影岛")]
    public static void BuildShadow() { Build(Shadow()); }

    [MenuItem("地图/5 重搭翠林（草丛会回到原位）")]
    public static void RebuildForest() { Build(Forest()); }

    static void Build(Look recipe)
    {
        Begin(recipe);
        Terrain();
        Bushes();
        Scenery();
        Finish();
    }

    static void Begin(Look recipe)
    {
        look = recipe;
        GameObject maps = GameObject.Find("Maps");
        if (maps == null) maps = new GameObject("Maps");

        map = maps.transform.Find(look.id);
        if (map == null)
        {
            map = new GameObject(look.id, typeof(MapTheme)).transform;
            map.SetParent(maps.transform);
        }

        // 编辑器里一次只看一张
        foreach (Transform other in maps.transform) other.gameObject.SetActive(other == map);
    }

    static void Finish()
    {
        MapTheme theme = map.GetComponent<MapTheme>();
        theme.title = look.title;
        theme.description = look.description;
        look.light(theme);
        theme.Show();
        EditorUtility.SetDirty(theme);
        Done();
    }

    // 只把配方里的名字和介绍抄进场景，不重搭地图
    public static void RefreshTitles()
    {
        foreach (Look recipe in new[] { Forest(), Glacier(), Shadow() })
        {
            Transform found = GameObject.Find("Maps").transform.Find(recipe.id);
            if (found == null) continue;
            MapTheme theme = found.GetComponent<MapTheme>();
            theme.title = recipe.title;
            theme.description = recipe.description;
            EditorUtility.SetDirty(theme);
        }
    }

    // 每张地图拍两张照片：正上方的给小地图，游戏视角的给选地图界面
    [MenuItem("地图/4 拍小地图和预览图")]
    public static void Photos()
    {
        IEnumerator steps = TakePhotos();
        if (Application.isBatchMode)
        {
            while (steps.MoveNext()) { }
            return;
        }

        // 编辑器每刷新一次，往下走一步
        void Next()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (!steps.MoveNext()) EditorApplication.update -= Next;
        }
        EditorApplication.update += Next;
    }

    static IEnumerator TakePhotos()
    {
        MapTheme[] themes = GameObject.Find("Maps").GetComponentsInChildren<MapTheme>(true);
        foreach (MapTheme theme in themes)
        {
            foreach (MapTheme other in themes) other.gameObject.SetActive(other == theme);
            theme.Show();
            // 刚切换就拍，会把上一张地图的树也拍进来，先等画面刷新一会儿
            for (int i = 0; i < 40; i++) yield return null;
            theme.preview = Preview("Preview" + theme.name);

            // 小地图上不要塔、英雄和石灵。藏起来以后也要等画面刷新
            Renderer[] units = Object.FindObjectsByType<Unit>()
                .SelectMany(unit => unit.GetComponentsInChildren<Renderer>())
                .Where(renderer => renderer.enabled).ToArray();
            foreach (Renderer renderer in units) renderer.enabled = false;
            for (int i = 0; i < 40; i++) yield return null;
            theme.minimap = UISetup.MinimapPicture("Minimap" + theme.name);
            foreach (Renderer renderer in units) renderer.enabled = true;

            EditorUtility.SetDirty(theme);
        }

        foreach (MapTheme other in themes) other.gameObject.SetActive(other == themes[0]);
        themes[0].Show();
        Done();
        Debug.Log("照片拍好了");
    }

    static Sprite Preview(string name)
    {
        Camera main = GameObject.Find("Main Camera").GetComponent<Camera>();
        GameObject holder = Object.Instantiate(main.gameObject);
        Object.DestroyImmediate(holder.GetComponent<CameraFollow>());
        holder.transform.SetPositionAndRotation(new Vector3(-9f, 9f, -17f), Quaternion.Euler(32f, 28f, 0f));

        foreach (ParticleSystem particles in GameObject.Find("Maps").GetComponentsInChildren<ParticleSystem>())
            particles.Simulate(8f);

        RenderTexture target = new RenderTexture(848, 660, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        Camera camera = holder.GetComponent<Camera>();
        camera.targetTexture = target;
        for (int i = 0; i < 3; i++) camera.Render();

        RenderTexture.active = target;
        Texture2D picture = new Texture2D(848, 660, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0f, 0f, 848f, 660f), 0, 0);
        File.WriteAllBytes("Assets/UI/" + name + ".png", picture.EncodeToPNG());
        RenderTexture.active = null;
        Object.DestroyImmediate(holder);
        AssetDatabase.Refresh();
        return UISetup.Sprite(name);
    }

    // ---------- 配方 ----------

    static Look Forest()
    {
        return new Look
        {
            id = "Forest", title = "苍翠森林", description = "阳光、小河和浮空石桥\n一切开始的地方", prefix = "", ground = "Ground2", palette = Atlas,
            slab = new Color(0.52f, 0.52f, 0.50f), rune = new Color(0.20f, 0.72f, 1f), riverPlants = true, mossy = true, tufts = 3200, extras = ForestExtras,
            trees = new[] { new Color(0.95f, 0.95f, 0.85f), new Color(1f, 0.80f, 0.55f), new Color(0.70f, 0.82f, 0.85f) },
            bushDark = new Color(0.03f, 0.13f, 0.02f), bushLight = new Color(0.07f, 0.16f, 0.03f),
            tuftDark = new Color(0.16f, 0.32f, 0.08f), tuftLight = new Color(0.30f, 0.44f, 0.12f),
            flowerA = new Color(1f, 0.86f, 0.35f), flowerB = new Color(0.95f, 0.95f, 1f),
            light = theme =>
            {
                theme.sunColor = new Color(1f, 0.92f, 0.78f);
                theme.sunIntensity = 2.7f;
                theme.leafShade = LeafShade();
                theme.sunAngle = new Vector3(44f, -40f, 0f);
                theme.skyColor = new Color(0.40f, 0.52f, 0.70f);
                theme.sideColor = new Color(0.32f, 0.39f, 0.42f);
                theme.groundColor = new Color(0.22f, 0.25f, 0.20f);
                theme.fogColor = new Color(0.17f, 0.30f, 0.28f);
                theme.fogStart = 26f;
                theme.fogEnd = 62f;
            },
        };
    }

    static Look Glacier()
    {
        return new Look
        {
            id = "Glacier", title = "霜痕冰川", description = "河面冻住了，雪还在下\n小心，草丛也结了霜", prefix = "Ice_", ground = "GroundIce",
            // 绿色换成雪白，树就变成雪松
            palette = Recolor("PaletteIce", (h, s, v) => Color.HSVToRGB(0.57f, 0.20f - 0.14f * v, Mathf.Clamp01(0.62f + v * 0.42f))),
            stone = new Color(0.90f, 0.95f, 1f), slab = new Color(0.52f, 0.62f, 0.74f), rune = new Color(0.45f, 0.85f, 1f),
            trees = new[] { new Color(0.96f, 0.98f, 1f), new Color(0.80f, 0.88f, 0.98f), new Color(0.68f, 0.80f, 0.94f) },
            bushDark = new Color(0.07f, 0.20f, 0.32f), bushLight = new Color(0.30f, 0.54f, 0.68f),
            tuftDark = new Color(0.42f, 0.56f, 0.66f), tuftLight = new Color(0.62f, 0.74f, 0.82f),
            flowerA = new Color(0.55f, 0.80f, 1f), flowerB = Color.white,
            water = ice =>
            {
                ice.SetColor("_Deep", new Color(0.36f, 0.62f, 0.82f, 0.95f));
                ice.SetColor("_Shallow", new Color(0.66f, 0.84f, 0.94f, 0.95f));
                ice.SetColor("_Ripple", new Color(0.26f, 0.22f, 0.18f));
                ice.SetColor("_Foam", new Color(0.94f, 0.97f, 1f, 0.9f));
                // 不流动、不晃动，同一个水面就成了冰
                ice.SetFloat("_Speed", 0f);
                ice.SetFloat("_Wave", 0f);
            },
            extras = root =>
            {
                Mountains(root);
                Crystals(root);
                Weather(root, "Snow", 1500f, new Vector2(0.10f, 0.24f), new Vector3(0.6f, -2.4f, 0f), new Color(1f, 1f, 1f, 0.9f), false);
            },
            light = theme =>
            {
                theme.sunColor = new Color(1f, 0.94f, 0.86f);
                theme.sunIntensity = 1.35f;
                theme.sunAngle = new Vector3(38f, -40f, 0f);
                theme.skyColor = new Color(0.44f, 0.54f, 0.72f);
                theme.sideColor = new Color(0.40f, 0.47f, 0.58f);
                theme.groundColor = new Color(0.28f, 0.33f, 0.42f);
                theme.fogColor = new Color(0.60f, 0.72f, 0.84f);
                theme.fogStart = 27f;
                theme.fogEnd = 75f;
            },
        };
    }

    static Look Shadow()
    {
        return new Look
        {
            id = "Shadow", title = "暗影孤岛", description = "枯树、墓碑和发光的河\n雾里好像有东西在动", prefix = "Shadow_", ground = "GroundShadow",
            palette = Recolor("PaletteShadow", (h, s, v) => Color.HSVToRGB(0.48f, 0.38f, v * 0.50f)),
            stone = new Color(0.66f, 0.72f, 0.80f), slab = new Color(0.27f, 0.28f, 0.34f), rune = new Color(0.25f, 1f, 0.65f),
            trees = new[] { new Color(0.85f, 0.95f, 0.95f), new Color(0.90f, 0.75f, 1f), new Color(0.62f, 0.72f, 0.80f) },
            bushDark = new Color(0.01f, 0.07f, 0.06f), bushLight = new Color(0.05f, 0.30f, 0.20f),
            tuftDark = new Color(0.14f, 0.24f, 0.26f), tuftLight = new Color(0.26f, 0.42f, 0.40f),
            flowerA = new Color(0.45f, 1.4f, 1f), flowerB = new Color(0.9f, 0.6f, 1.5f),
            water = spirit =>
            {
                spirit.SetColor("_Deep", new Color(0.02f, 0.17f, 0.17f, 0.95f));
                spirit.SetColor("_Shallow", new Color(0.06f, 0.48f, 0.38f, 0.85f));
                spirit.SetColor("_Ripple", new Color(0.10f, 0.75f, 0.50f));
                spirit.SetColor("_Foam", new Color(0.45f, 1f, 0.75f, 0.8f));
                spirit.SetFloat("_Speed", 0.3f);
            },
            extras = root =>
            {
                DeadTrees(root);
                Graves(root);
                Weather(root, "Wisps", 14f, new Vector2(0.25f, 0.55f), new Vector3(0.15f, 0.55f, 0f), new Color(0.3f, 1f, 0.7f, 0.9f), true);
                Weather(root, "Mist", 5f, new Vector2(8f, 14f), new Vector3(0.5f, 0.05f, 0f), new Color(0.42f, 0.62f, 0.64f, 0.10f), false);
            },
            light = theme =>
            {
                theme.sunColor = new Color(0.66f, 0.88f, 0.96f);
                theme.sunIntensity = 1.5f;
                theme.sunAngle = new Vector3(50f, -32f, 0f);
                theme.skyColor = new Color(0.34f, 0.44f, 0.54f);
                theme.sideColor = new Color(0.30f, 0.34f, 0.44f);
                theme.groundColor = new Color(0.12f, 0.18f, 0.18f);
                theme.fogColor = new Color(0.08f, 0.17f, 0.18f);
                theme.fogStart = 24f;
                theme.fogEnd = 56f;
            },
        };
    }

    // 素材包的模型都从一张小图上取颜色。把图里的绿色换掉，树叶和草就跟着变，红蓝屋顶不受影响
    static string Recolor(string name, Func<float, float, float, Color> change)
    {
        string path = "Assets/Textures/" + name + ".png";
        Texture2D picture = new Texture2D(2, 2);
        picture.LoadImage(File.ReadAllBytes(Atlas));

        Color[] pixels = picture.GetPixels();
        for (int i = 0; i < pixels.Length; i++)
        {
            Color.RGBToHSV(pixels[i], out float hue, out float saturation, out float value);
            if (hue > 0.17f && hue < 0.48f && saturation > 0.2f)
                pixels[i] = change(hue, saturation, value);
        }

        picture.SetPixels(pixels);
        File.WriteAllBytes(path, picture.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        return path;
    }

    // ---------- 冰川的装饰 ----------

    static void Mountains(Transform root)
    {
        // 山不用素材包的灰色，整座刷成雪
        Material rock = Plain("Ice_Mountain", new Color(0.80f, 0.88f, 0.97f));
        foreach (int side in new[] { -1, 1 })
            for (float z = -36f; z <= 36f; z += 9f)
                if (Mathf.Abs(z) > 5f && ToOpen(side * 22f, z) > 5f)
                    Place("Props/" + Pick("mountain_A", "mountain_B", "mountain_C"), side * Random.Range(21f, 24f), z, Random.Range(3f, 4.2f), root, rock, Random.Range(0, 6) * 60f);
    }

    static void Crystals(Transform root)
    {
        Material ice = Plain("Ice_Crystal", new Color(0.55f, 0.82f, 0.98f));
        ice.SetFloat("_Smoothness", 0.92f);
        ice.EnableKeyword("_EMISSION");
        ice.SetColor("_EmissionColor", new Color(0.06f, 0.22f, 0.34f));
        Mesh[] shapes = { CrystalMesh(1), CrystalMesh(2), CrystalMesh(3) };

        for (int i = 0; i < 26; i++)
        {
            float x = (i % 2 == 0 ? 1f : -1f) * Random.Range(11.9f, 13.2f), z = Random.Range(-22f, 22f);
            if (Mathf.Abs(z - RiverZ(x)) < 2.4f || ToOpen(x, z) < 1f) continue;
            GameObject crystal = MeshObject("Crystal", root, shapes[i % 3], ice);
            crystal.transform.position = new Vector3(x, 0f, z);
            crystal.transform.localScale = Vector3.one * Random.Range(0.7f, 1.5f);
            crystal.transform.rotation = Quaternion.Euler(0f, Random.Range(0, 360), 0f);
        }
    }

    // 一簇冰晶：几根六棱柱，顶上收成尖，向四周歪一点
    static Mesh CrystalMesh(int seed)
    {
        Random.InitState(seed);
        List<Vector3> points = new List<Vector3>();
        List<int> corners = new List<int>();

        for (int k = 0; k < 6; k++)
        {
            float height = k == 0 ? 2.4f : Random.Range(0.7f, 1.7f), wide = height * 0.15f + 0.05f;
            Quaternion lean = k == 0 ? Quaternion.identity : Quaternion.Euler(Random.Range(14f, 32f), k * 72f, 0f);
            Vector3 foot = k == 0 ? Vector3.zero : Quaternion.Euler(0f, k * 72f, 0f) * Vector3.forward * 0.28f;

            for (int side = 0; side < 6; side++)
            {
                Vector3 a = Quaternion.Euler(0f, side * 60f, 0f) * Vector3.forward * wide;
                Vector3 b = Quaternion.Euler(0f, side * 60f + 60f, 0f) * Vector3.forward * wide;
                Vector3 up = Vector3.up * height * 0.72f, tip = Vector3.up * height;
                // 每个面用自己的点，棱角才分明
                AddFace(points, corners, foot, lean, a, a + up, b + up, b);
                AddFace(points, corners, foot, lean, a + up, tip, b + up);
            }
        }

        return SaveMesh("Crystal" + seed, points, new List<Vector2>(new Vector2[points.Count]), corners);
    }

    static void AddFace(List<Vector3> points, List<int> corners, Vector3 foot, Quaternion turn, params Vector3[] face)
    {
        int start = points.Count;
        foreach (Vector3 point in face) points.Add(foot + turn * point);
        for (int i = 2; i < face.Length; i++) corners.AddRange(new[] { start, start + i - 1, start + i });
    }

    // ---------- 幽影岛的装饰 ----------

    static void DeadTrees(Transform root)
    {
        Material bark = Plain("Shadow_Bark", new Color(0.20f, 0.18f, 0.22f));
        Mesh[] shapes = { DeadTreeMesh(1), DeadTreeMesh(2), DeadTreeMesh(3) };

        for (int i = 0; i < 34; i++)
        {
            float x = (i % 2 == 0 ? 1f : -1f) * Random.Range(11.9f, 15f), z = Random.Range(-23f, 23f);
            if (Mathf.Abs(z - RiverZ(x)) < 3.2f || ToOpen(x, z) < 1f) continue;
            GameObject tree = MeshObject("DeadTree", root, shapes[i % 3], bark);
            tree.transform.position = new Vector3(x, Mathf.Max(0f, Height(x, z)), z);
            tree.transform.localScale = Vector3.one * Random.Range(0.9f, 1.4f);
            tree.transform.rotation = Quaternion.Euler(0f, Random.Range(0, 360), 0f);
        }
    }

    static Mesh DeadTreeMesh(int seed)
    {
        Random.InitState(seed * 17);
        List<Vector3> points = new List<Vector3>();
        List<int> corners = new List<int>();
        Branch(points, corners, Vector3.zero, Quaternion.Euler(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f)), 1.5f, 0.2f, 4);
        return SaveMesh("DeadTree" + seed, points, new List<Vector2>(new Vector2[points.Count]), corners);
    }

    // 递归：一根树枝的末端再长出两三根更短更细的树枝，直到 depth 用完
    static void Branch(List<Vector3> points, List<int> corners, Vector3 foot, Quaternion turn, float length, float thick, int depth)
    {
        for (int side = 0; side < 5; side++)
        {
            Vector3 a = Quaternion.Euler(0f, side * 72f, 0f) * Vector3.forward, b = Quaternion.Euler(0f, side * 72f + 72f, 0f) * Vector3.forward;
            Vector3 up = Vector3.up * length;
            float thin = depth == 1 ? 0.01f : thick * 0.65f;
            AddFace(points, corners, foot, turn, a * thick, a * thin + up, b * thin + up, b * thick);
        }
        if (depth == 1) return;

        Vector3 end = foot + turn * Vector3.up * length * 0.97f;
        int count = Random.Range(2, 4);
        float start = Random.Range(0f, 360f);
        for (int i = 0; i < count; i++)
        {
            Quaternion bend = Quaternion.Euler(0f, start + i * 360f / count, 0f) * Quaternion.Euler(Random.Range(24f, 52f), 0f, 0f);
            Branch(points, corners, end, turn * bend, length * Random.Range(0.6f, 0.8f), thick * 0.62f, depth - 1);
        }
    }

    static void Graves(Transform root)
    {
        Material stone = Plain("Shadow_Grave", new Color(0.40f, 0.44f, 0.50f));
        for (int i = 0; i < 44; i++)
        {
            float x = (i % 2 == 0 ? 1f : -1f) * Random.Range(11.5f, 13.4f), z = Random.Range(-22f, 22f);
            if (Mathf.Abs(z - RiverZ(x)) < 3f || ToOpen(x, z) < 0.6f) continue;

            Transform grave = new GameObject("Grave").transform;
            grave.SetParent(root);
            float tall = Random.Range(0.7f, 1.1f);
            Block(grave, new Vector3(0f, tall / 2f, 0f), new Vector3(0.7f, tall, 0.18f), stone, 0f);
            GameObject top = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(top.GetComponent<Collider>());
            top.transform.SetParent(grave);
            top.transform.localPosition = new Vector3(0f, tall, 0f);
            top.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            top.transform.localScale = new Vector3(0.7f, 0.09f, 0.7f);
            top.GetComponent<Renderer>().sharedMaterial = stone;
            Block(grave, new Vector3(0f, 0.05f, 0f), new Vector3(0.95f, 0.14f, 0.4f), stone, 0f);

            // 歪一点才像荒废很久的
            grave.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(Random.Range(-9f, 9f), Random.Range(-35f, 35f), Random.Range(-10f, 10f)));
        }

        Material ruin = MakeMaterial(look.prefix + "KayBuildings", look.palette, look.stone);
        foreach (int side in new[] { -1, 1 })
            foreach (float z in new[] { -17f, 17f })
                if (ToOpen(side * 14.6f, z) > 2f) Place("Props/building_destroyed", side * 14.6f, z, 3f, root, ruin, side * -90f);
    }

    // ---------- 雪、魂火和雾 ----------

    static void Weather(Transform root, string name, float perSecond, Vector2 size, Vector3 speed, Color color, bool glow)
    {
        ParticleSystem particles = new GameObject(name, typeof(ParticleSystem)).GetComponent<ParticleSystem>();
        particles.transform.SetParent(root);
        // 往下飘的从高处生成，其他的从地面附近生成
        particles.transform.position = Vector3.up * (speed.y < 0f ? 13f : 0.8f);

        ParticleSystem.MainModule main = particles.main;
        main.startLifetime = 6.5f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startColor = color;
        main.maxParticles = 5700;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = perSecond * 1.9f;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(84f, 1f, 84f);

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = speed.x;
        velocity.y = speed.y;
        velocity.z = speed.z;

        ParticleSystem.NoiseModule noise = particles.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 0.4f;

        // 慢慢出现，慢慢消失
        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;

        ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = glow ? Resources.Load<Material>("GlowDot") : SoftDot();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.maxParticleSize = 2f;
    }

    // 普通的半透明圆点。GlowDot 是叠加发光的，在雪地上看不出来
    static Material SoftDot()
    {
        Material dot = LoadOrCreate("SoftDot", "Universal Render Pipeline/Particles/Unlit");
        dot.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/GlowDot.png");
        dot.SetFloat("_Surface", 1f);
        dot.SetFloat("_Blend", 0f);
        dot.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        dot.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        dot.SetFloat("_ZWrite", 0f);
        dot.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        dot.SetOverrideTag("RenderType", "Transparent");
        dot.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(dot);
        return dot;
    }

    static GameObject MeshObject(string name, Transform root, Mesh mesh, Material material)
    {
        GameObject made = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        made.transform.SetParent(root);
        made.GetComponent<MeshFilter>().sharedMesh = mesh;
        made.GetComponent<MeshRenderer>().sharedMaterial = material;
        GameObjectUtility.SetStaticEditorFlags(made, StaticEditorFlags.BatchingStatic);
        return made;
    }
}
