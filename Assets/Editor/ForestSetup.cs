using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 翠林独有的东西：符文遗迹、倒下的树干、蘑菇、蕨、树叶间的光。都放在走不到的边上
public static partial class MapSetup
{
    // 遗迹要占一小块空地，种树时绕开
    private static readonly Vector3[] ruins =
    {
        new Vector3(13.2f, 0f, -10.5f), new Vector3(-13.2f, 0f, 10.5f),
        new Vector3(-13.2f, 0f, 18.5f), new Vector3(13.2f, 0f, -18.5f), new Vector3(20f, 0f, 13.8f), new Vector3(-20f, 0f, -13.8f),
    };

    static bool NearRuin(float x, float z)
    {
        return look.mossy && ruins.Any(ruin => Ground.Distance(ruin, new Vector3(x, 0f, z)) < 2.3f);
    }

    static Material Leafy(string name, string picture, Color tint, float moss)
    {
        Material material = LoadOrCreate(name, "Lane/Leaf");
        material.shader = Shader.Find("Lane/Leaf");
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(picture);
        material.SetTexture("_Dabs", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/LeafDabs.png"));
        material.SetFloat("_Moss", moss);
        tint.a = 1f;
        material.color = tint;
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material Rocks(Material stone)
    {
        return look.mossy ? Leafy("MossRock", look.palette, new Color(0.80f, 0.82f, 0.78f), 1f) : stone;
    }

    // 近看时叠一层草叶笔触，贴图再大也撑不到这么细
    static void GroundDetail(Material ground)
    {
        const string path = "Assets/Textures/GroundDetail.png";
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture = false;
        importer.anisoLevel = 8;
        importer.SaveAndReimport();
        ground.SetTexture("_DetailAlbedoMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        ground.SetTextureScale("_DetailAlbedoMap", Vector2.one * 22f);
        ground.SetFloat("_DetailAlbedoMapScale", 0.7f);
        ground.EnableKeyword("_DETAIL_SCALED");
    }

    static void ForestExtras(Transform root)
    {
        Material stone = Leafy("RuinStone", "", new Color(0.52f, 0.54f, 0.52f), 1f);
        Material bark = Leafy("Bark", "", new Color(0.52f, 0.38f, 0.26f), 1f);
        Material glow = RuneMaterial("RuinRune", look.rune);

        for (int i = 0; i < ruins.Length; i++)
        {
            Transform ruin = new GameObject("Ruin").transform;
            ruin.SetParent(root);
            ruin.position = ruins[i] + Vector3.up * Mathf.Max(0f, Height(ruins[i].x, ruins[i].z));
            // 正面朝着路
            Vector3 inward = Mathf.Abs(ruins[i].x) > 15f ? Vector3.forward * Mathf.Sign(ruins[i].z) : Vector3.left * Mathf.Sign(ruins[i].x);
            ruin.rotation = Quaternion.LookRotation(-inward);
            Shape rock = new Shape(), rune = new Shape();
            Random.InitState(500 + i);
            if (i % 2 == 0) Arch(rock, rune); else StoneCircle(rock, rune);
            PlaceMesh("Stone", ruin, rock.Save("Ruin" + i), stone);
            PlaceMesh("Runes", ruin, rune.Save("RuinRunes" + i), glow);
            PointLight(ruin, new Vector3(0f, 1.2f, -1f), look.rune, 4f, 1.6f);
        }

        Logs(root, bark);
        Undergrowth(root);
        SunShafts(root);
        Weather(root, "Pollen", 26f, new Vector2(0.05f, 0.13f), new Vector3(0.25f, 0.12f, 0f), new Color(1f, 0.92f, 0.55f, 0.9f), true);
    }

    static void PlaceMesh(string name, Transform parent, Mesh mesh, Material material)
    {
        Transform part = MeshObject(name, parent, mesh, material).transform;
        part.localPosition = Vector3.zero;
        part.localRotation = Quaternion.identity;
    }

    // 一根歪一点的方石柱，正面刻符文。top 是断口，往一边斜
    static void Post(Shape rock, Shape rune, Vector3 foot, float tall, float wide, Quaternion turn)
    {
        Vector3 At(float x, float y, float z) { return foot + turn * new Vector3(x * wide, y, z * wide); }
        float cut = Random.Range(0.1f, 0.35f);
        Vector3[] low = { At(-0.62f, -0.3f, -0.62f), At(-0.62f, -0.3f, 0.62f), At(0.62f, -0.3f, 0.62f), At(0.62f, -0.3f, -0.62f) };
        Vector3[] high = { At(-0.5f, tall, -0.5f), At(-0.5f, tall - cut, 0.5f), At(0.5f, tall, 0.5f), At(0.5f, tall + cut, -0.5f) };
        for (int i = 0; i < 4; i++) rock.Face(low[(i + 1) % 4], high[(i + 1) % 4], high[i], low[i]);
        rock.Face(high);
        for (float y = 0.75f; y < tall - 0.35f; y += 0.8f)
            Rune(rune, At(0f, y, -0.66f + 0.1f * y / tall), turn * Vector3.right, turn * Vector3.up, wide * 0.42f);
    }

    // 断掉的石门：两根柱子，一边还搭着半截横梁，另外半截掉在地上
    static void Arch(Shape rock, Shape rune)
    {
        Post(rock, rune, new Vector3(-1.1f, 0f, 0f), 2.7f, 0.62f, Quaternion.Euler(0f, 0f, 2f));
        Post(rock, rune, new Vector3(1.1f, 0f, 0f), 1.9f, 0.62f, Quaternion.Euler(0f, 6f, -4f));
        Post(rock, rune, new Vector3(-1.6f, 2.95f, 0f), 1.7f, 0.5f, Quaternion.Euler(0f, 0f, -88f));
        Post(rock, rune, new Vector3(0.5f, 0.2f, -0.9f), 1.3f, 0.48f, Quaternion.Euler(4f, 30f, -84f));
    }

    // 一圈高矮不一的立石，有一块倒了
    static void StoneCircle(Shape rock, Shape rune)
    {
        for (int i = 0; i < 5; i++)
        {
            Vector2 spot = Turned(-80f + i * 40f, 1.5f);
            Post(rock, rune, new Vector3(spot.x, 0f, spot.y * 0.7f - 0.5f), 1.2f + 1.3f * (1f - Mathf.Abs(i - 2) / 2.4f), Random.Range(0.45f, 0.62f), Quaternion.Euler(Random.Range(-5f, 5f), 0f, Random.Range(-6f, 6f)));
        }
        Post(rock, rune, new Vector3(0.9f, 0.2f, -1.1f), 1.3f, 0.46f, Quaternion.Euler(0f, 20f, 86f));
    }

    static void Logs(Transform root, Material bark)
    {
        Material cap = Plain("MushroomCap", new Color(0.86f, 0.30f, 0.16f)), stem = Plain("MushroomStem", new Color(0.88f, 0.82f, 0.70f));
        Shape logs = new Shape(), caps = new Shape(), stems = new Shape();
        Random.InitState(610);
        for (int i = 0; i < 26; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f, x = side * Random.Range(11.6f, 12.4f), z = -32f + i * 2.55f;
            if (ToOpen(x, z) < 0.6f || NearRuin(x, z) || Mathf.Abs(z - RiverZ(x)) < 4f) continue;
            Vector3 foot = new Vector3(x, Mathf.Max(0f, Height(x, z)), z);
            if (i % 3 == 0)
            {
                // 倒下的树干：八棱柱横躺着，中间掰断一点
                Vector3 along = Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f) * Vector3.forward, right = Vector3.Cross(Vector3.up, along);
                Horn(logs, right, new[] { foot - along * 1.4f + Vector3.up * 0.25f, foot + Vector3.up * 0.32f, foot + along * 1.3f + Vector3.up * 0.28f }, new[] { 0.42f, 0.38f, 0.32f }, 8);
                Horn(logs, right, new[] { foot + Vector3.up * 0.4f, foot + right * 0.1f + along * 0.35f + Vector3.up * 0.95f }, new[] { 0.13f, 0.07f }, 6);
            }
            for (int k = 0; k < 4; k++)
            {
                Vector3 spot = foot + new Vector3(Random.Range(-0.7f, 0.7f), 0f, Random.Range(-0.7f, 0.7f));
                float size = Random.Range(0.10f, 0.22f);
                Vector3 At(int n, float wide, float y) { return spot + Quaternion.Euler(0f, n * 60f, 0f) * Vector3.forward * wide * size + Vector3.up * y * size; }
                for (int n = 0; n < 6; n++)
                {
                    stems.Face(At(n + 1, 0.35f, 0f), At(n + 1, 0.3f, 1.6f), At(n, 0.3f, 1.6f), At(n, 0.35f, 0f));
                    caps.Face(At(n + 1, 1f, 1.4f), At(n + 1, 0.6f, 2.1f), At(n, 0.6f, 2.1f), At(n, 1f, 1.4f));
                    caps.Face(At(n + 1, 0.6f, 2.1f), At(n, 0f, 2.3f), At(n, 0.6f, 2.1f));
                }
            }
        }
        MeshObject("Logs", root, logs.Save("ForestLogs"), bark);
        MeshObject("Caps", root, caps.Save("ForestCaps"), cap);
        MeshObject("Stems", root, stems.Save("ForestStems"), stem);
    }

    // 蕨：一丛七片往外弯的长叶，长在树林边缘的阴影里。和草共用着色器，会随风摆
    static void Undergrowth(Transform root)
    {
        List<Vector3> points = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<Color> colors = new List<Color>();
        List<int> corners = new List<int>();
        Random.InitState(620);
        for (int i = 0; i < 900; i++)
        {
            float x = Random.Range(-38f, 38f), z = Random.Range(-37f, 37f), away = ToOpen(x, z);
            if (Mathf.Abs(x) < 11.3f && Mathf.Abs(z) < 34.5f || away < 0.3f || away > 2.6f && Mathf.Abs(x) > 13.6f || NearRuin(x, z) && i % 3 > 0 || Mathf.Abs(z - RiverZ(x)) < 3.6f) continue;
            Vector3 foot = new Vector3(x, Mathf.Max(0f, Height(x, z)), z);
            float size = Random.Range(0.55f, 1f);
            Color green = Color.Lerp(new Color(0.05f, 0.20f, 0.08f), new Color(0.20f, 0.36f, 0.08f), Random.value);
            for (int k = 0; k < 7; k++)
            {
                Vector3 way = Quaternion.Euler(0f, k * 51.4f + Random.Range(-15f, 15f), 0f) * Vector3.forward * size, wide = Vector3.Cross(Vector3.up, way) * 0.14f;
                int start = points.Count;
                Vector3 bend = foot + way * 0.45f + Vector3.up * 0.5f * size, tip = foot + way * 0.95f + Vector3.up * 0.32f * size;
                points.AddRange(new[] { foot, bend - wide, bend + wide, tip });
                uv.AddRange(new[] { Vector2.zero, Vector2.up * 0.55f, Vector2.up * 0.55f, Vector2.up * 0.8f });
                colors.AddRange(new[] { green, green, green, green });
                corners.AddRange(new[] { start, start + 1, start + 2, start + 1, start + 3, start + 2 });
            }
        }
        MeshObject("Ferns", root, SaveMesh("Ferns", points, uv, corners, colors), ShaderMaterial("Tufts", "Lane/Grass"));
    }

    // 从树叶间斜着照下来的光。镜头角度不变，所以只要一张朝着镜头的软边长条
    static void SunShafts(Transform root)
    {
        Material material = LoadOrCreate("SunShaft", "Universal Render Pipeline/Particles/Unlit");
        material.CopyPropertiesFromMaterial(Resources.Load<Material>("GlowDot"));
        const string path = "Assets/Textures/Shaft.png";
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        material.color = new Color(1f, 0.86f, 0.55f) * 0.4f;
        EditorUtility.SetDirty(material);

        Vector3 up = -(Quaternion.Euler(44f, -40f, 0f) * Vector3.forward), view = Camera.main.transform.forward;
        List<Vector3> points = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> corners = new List<int>();
        Random.InitState(630);
        foreach (Vector3 ruin in ruins)
        for (int k = 0; k < 3; k++)
        {
            Vector3 foot = ruin * 0.94f + new Vector3(Random.Range(-1.8f, 1.8f), 0f, Random.Range(-2.5f, 2.5f)), wide = Vector3.Cross(up, view).normalized * Random.Range(1f, 1.9f), far = up * Random.Range(7f, 10f);
            int start = points.Count;
            points.AddRange(new[] { foot - wide, foot + wide, foot + far - wide * 0.7f, foot + far + wide * 0.7f });
            uv.AddRange(new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) });
            corners.AddRange(new[] { start, start + 1, start + 2, start + 1, start + 3, start + 2 });
        }
        GameObject shafts = MeshObject("SunShafts", root, SaveMesh("SunShafts", points, uv, corners), material);
        shafts.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static Texture2D LeafShade()
    {
        return AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Canopy.png");
    }
}
