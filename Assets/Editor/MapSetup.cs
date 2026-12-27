using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 菜单“地图”：搭三张地图的外观。形状和摆放的代码共用，颜色和装饰从 MapLooks 里的配方来
public static partial class MapSetup
{
    private const string Kit = "Assets/KayKit/";
    private const string Meshes = "Assets/Map/";

    // 正在搭的是哪张地图，以及它的父物体
    private static Look look;
    private static Transform map;

    // ---------- 地形和河道 ----------

    static void Terrain()
    {
        string picture = "Assets/Textures/" + look.ground + ".png";
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(picture);
        importer.maxTextureSize = look.mossy ? 4096 : 2048;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.anisoLevel = 8;
        importer.SaveAndReimport();

        // 地面：很多点连成的网，高度由 Height 算出来
        // 能走到的地方每半米一个点，更远的地方只是背景，点放得稀一些
        float[] xs = Steps(52f), zs = Steps(50f);
        int across = xs.Length - 1, along = zs.Length - 1;
        List<Vector3> points = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> corners = new List<int>();
        for (int j = 0; j <= along; j++)
        for (int i = 0; i <= across; i++)
        {
            float x = xs[i], z = zs[j];
            points.Add(new Vector3(x, Height(x, z), z));
            // 贴图铺满中间 88×88，再往外就延续边缘的颜色
            uv.Add(new Vector2(x / 88f + 0.5f, z / 88f + 0.5f));
            if (i == across || j == along) continue;

            int a = j * (across + 1) + i, b = a + across + 1;
            corners.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
        }

        Transform old = map.Find("Plane");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        GameObject plane = new GameObject("Plane", typeof(MeshFilter), typeof(MeshRenderer));
        plane.transform.SetParent(map);
        // 三张地图的地形一样，共用一个网格
        plane.GetComponent<MeshFilter>().sharedMesh = SaveMesh("Ground", points, uv, corners);
        Material material = MakeMaterial(look.ground, picture, Color.white);
        material.SetFloat("_Smoothness", 0f);
        if (look.mossy) GroundDetail(material);
        plane.GetComponent<Renderer>().sharedMaterial = material;

        Transform river = Root("River");
        Water(river);
        Bridge(river);
        Camps(river);
        if (look.riverPlants) RiverPlants(river);
    }

    // 从 -84 到 84 的一串坐标：中间每 0.5 一个，超过 near 以后每 4 一个
    static float[] Steps(float near)
    {
        List<float> steps = new List<float>();
        for (float at = -84f; at < -near; at += 4f) steps.Add(at);
        for (float at = -near; at <= near; at += 0.5f) steps.Add(at);
        for (float at = 84f; at > near; at -= 4f) steps.Add(at);
        steps.Sort();
        return steps.ToArray();
    }

    static float RiverZ(float x)
    {
        return Ground.RiverZ(x);
    }

    // 离中路以外能走的地方（野怪空地、水路、两块横空地）还有多远，负数就是在里面
    static float ToOpen(float x, float z) { return Ground.ToSides(new Vector3(x, 0f, z)); }

    // 某点的地面高度：能走的地方是平的，河道下凹，树林里慢慢隆起
    static float Height(float x, float z)
    {
        float river = Mathf.Abs(z - RiverZ(x)) / 2.6f;
        float hill = Mathf.Max(Mathf.SmoothStep(0f, 1f, (Mathf.Abs(x) - 13.5f) / 7f),
            Mathf.SmoothStep(0f, 1f, (Mathf.Abs(z) - 36.5f) / 6f));
        float bump = 1f + 2.2f * Mathf.PerlinNoise(x * 0.13f + 50f, z * 0.13f + 50f);
        float bed = -0.5f * Mathf.SmoothStep(0f, 1f, 1.1f - river);
        // 野怪空地也要平
        hill *= Mathf.SmoothStep(0f, 1f, (ToOpen(x, z) - 0.3f) / 4f);
        return hill * bump * Mathf.SmoothStep(0f, 1f, river - 1.1f) + bed;
    }

    static void Water(Transform root)
    {
        List<Vector3> points = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> corners = new List<int>();
        for (int i = 0; i <= 336; i++)
        {
            float x = i * 0.5f - 84f;
            for (int side = 0; side < 2; side++)
            {
                points.Add(new Vector3(x, -0.05f, RiverZ(x) + (side - 0.5f) * 5.4f));
                uv.Add(new Vector2(x, side));
            }
            if (i < 336) corners.AddRange(new[] { i * 2, i * 2 + 1, i * 2 + 2, i * 2 + 2, i * 2 + 1, i * 2 + 3 });
        }

        GameObject water = new GameObject("Water", typeof(MeshFilter), typeof(MeshRenderer));
        water.transform.SetParent(root);
        water.GetComponent<MeshFilter>().sharedMesh = SaveMesh("Water", points, uv, corners);
        MeshRenderer renderer = water.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = WaterMaterial();
        renderer.shadowCastingMode = ShadowCastingMode.Off;
    }

    static void RiverPlants(Transform root)
    {
        Random.InitState(11);
        for (int i = 0; i < 34; i++)
        {
            float x = Random.Range(4.6f, 20f) * (i % 2 == 0 ? 1f : -1f);
            if (Mathf.Abs(x) > Ground.Camps[1].x - Ground.CampRadius) continue;
            bool lily = i % 3 == 0;
            float shift = lily ? Random.Range(-1.3f, 1.3f) : (Random.value < 0.5f ? -1f : 1f) * Random.Range(2f, 2.4f);
            string name = lily ? Pick("waterlily_A", "waterlily_B") : Pick("waterplant_A", "waterplant_B", "waterplant_C");
            Place("Props/" + name, x, RiverZ(x) + shift, Random.Range(1.6f, 2.4f), root, Greens()[0], Random.Range(0, 360), lily ? -0.04f : -0.15f);
        }
    }

    // ---------- 草丛 ----------

    static void Bushes()
    {
        Transform root = Root("Bushes");

        // 以河为中心对称摆放，双方公平
        foreach (Vector2 place in new[] { new Vector2(6.6f, 7f), new Vector2(-6.6f, -7f), new Vector2(-6.6f, 7f), new Vector2(6.6f, -7f) })
        {
            GameObject holder = new GameObject("Bush", typeof(MeshFilter), typeof(MeshRenderer), typeof(Bush));
            holder.transform.SetParent(root);
            holder.transform.position = new Vector3(place.x, 0f, place.y);
            holder.GetComponent<MeshFilter>().sharedMesh = GrassMesh(holder.GetComponent<Bush>().halfSize);
            MeshRenderer renderer = holder.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = ShaderMaterial("BushGrass", "Lane/Grass");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    // 一片草：几百根三角形草叶拼成一个网格
    static Mesh GrassMesh(Vector2 half)
    {
        Random.InitState(9);
        List<Vector3> points = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<Color> colors = new List<Color>();
        List<int> corners = new List<int>();

        for (int i = 0; i < 1500; i++)
        {
            Vector2 spot = Random.insideUnitCircle;
            // 圆形的随机点拉向方形，边缘还留一点不整齐
            spot = new Vector2(spot.x * half.x, spot.y * half.y) * 1.08f;
            Vector3 foot = new Vector3(spot.x, 0f, spot.y);
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 wide = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Random.Range(0.06f, 0.11f);
            Vector3 lean = new Vector3(Random.Range(-0.35f, 0.35f), 0f, Random.Range(-0.35f, 0.35f));
            float tall = Random.Range(0.8f, 1.35f);
            Color color = Color.Lerp(look.bushDark, look.bushLight, Random.value);

            int start = points.Count;
            points.AddRange(new[] { foot - wide, foot + wide, foot + lean * 0.4f + wide * 0.7f + Vector3.up * tall * 0.55f,
                foot + lean * 0.4f - wide * 0.7f + Vector3.up * tall * 0.55f, foot + lean + Vector3.up * tall });
            uv.AddRange(new[] { Vector2.zero, Vector2.zero, Vector2.up * 0.55f, Vector2.up * 0.55f, Vector2.up });
            for (int k = 0; k < 5; k++) colors.Add(color);
            foreach (int k in new[] { 0, 3, 1, 1, 3, 2, 3, 4, 2 }) corners.Add(start + k);
        }

        return SaveMesh(look.prefix + "Grass", points, uv, corners, colors);
    }

    // ---------- 树林和装饰 ----------

    static void Scenery()
    {
        Transform root = Root("Scenery");
        Material stone = MakeMaterial(look.prefix + "KayBuildings", look.palette, look.stone);
        Material[] greens = Greens();
        Random.InitState(3);

        foreach (int side in new[] { -1, 1 })
        {
            // 三排树，越往外越高；河口留空
            for (float z = -42f; z <= 42f; z += 2.3f)
            {
                Tree(side * Random.Range(13.4f, 14.6f), z, Random.Range(1.5f, 2.3f), root, greens, "tree_single_A", "tree_single_B", "trees_A_medium", "trees_B_medium");
                Tree(side * Random.Range(16.8f, 18.2f), z, Random.Range(2.1f, 2.8f), root, greens, "trees_A_large", "trees_B_large", "trees_A_medium");
                Tree(side * Random.Range(20.5f, 21.5f), z, Random.Range(3f, 4f), root, greens, "trees_A_large", "trees_B_large");
            }
            for (float z = -44f; z <= 44f; z += 4f)
            {
                Tree(side * Random.Range(25f, 26.5f), z, Random.Range(3.4f, 4.4f), root, greens, "trees_A_large", "trees_B_large");
                Tree(side * Random.Range(30f, 32f), z, Random.Range(3.4f, 4.4f), root, greens, "trees_A_large", "trees_B_large");
            }
            // 野怪空地在很外面，那附近的树林要再往外铺
            for (float x = 36f; x <= 48f; x += 6f)
            for (float z = -26f; z <= 26f; z += 4f)
                Tree(side * (x + Random.Range(0f, 2f)), z, Random.Range(3.4f, 4.4f), root, greens, "trees_A_large", "trees_B_large");
            for (float x = -14f; x <= 14f; x += 2.8f)
                Tree(x, side * 40.5f, Random.Range(2.2f, 2.8f), root, greens, "trees_A_large", "trees_B_large", "trees_B_medium");
            for (float x = -20f; x <= 20f; x += 4f)
                Tree(x, side * 46f, Random.Range(3.4f, 4.2f), root, greens, "trees_A_large", "trees_B_large");

            // 树林边上的矮树、石头和栅栏，都在能走的范围外面
            for (float z = -33f; z <= 33f; z += 1.9f)
            {
                if (Mathf.Abs(z - RiverZ(side * 12f)) < 3.6f || ToOpen(side * 12f, z) < 0.9f) continue;
                float x = side * Random.Range(11.7f, 12.6f);
                if (Random.value < 0.45f) Tree(x, z, Random.Range(1.3f, 1.8f), root, greens, "Props/trees_A_small", "Props/trees_B_small");
                else Place(Pick("Nature/rock_single_A", "Nature/rock_single_B", "Props/rock_single_C", "Nature/rock_single_D", "Props/rock_single_E"), x, z, Random.Range(2.4f, 4.2f), root, Rocks(stone), Random.Range(0, 360));
            }

            Base(side, root, stone);
            TrailEdge(Ground.Trails[side < 0 ? 0 : 1], Ground.Shops[side < 0 ? 0 : 1], root, stone);
            for (int i = side < 0 ? 0 : 1; i < Ground.Bends.Length; i += 2) BendEdge(Ground.Bends[i], root, stone);
            // 小湾外面先是一圈石头和矮树，再围一圈高树，把塔半抱在里面
            Vector3 bay = Ground.Bays[side < 0 ? 0 : 1];
            RoundEdge(bay, Ground.BayRadius, 11f, root, stone);
            for (float angle = 0f; angle < 360f; angle += 15f)
            {
                Vector2 spot = Turned(angle, Ground.BayRadius + 2.5f);
                if (ToOpen(bay.x + spot.x, bay.z + spot.y) > 1.6f && Mathf.Abs(bay.x + spot.x) > 12.6f)
                    Tree(bay.x + spot.x, bay.z + spot.y, Random.Range(1.9f, 2.4f), root, greens, "trees_A_medium", "trees_B_medium");
            }
        }

        // 站在基地里往外看，会露出很远的地方，用大树铺满
        for (float x = -72f; x <= 72f; x += 5.5f)
        for (float z = -50f; z <= 66f; z += 5.5f)
        {
            bool planted = Mathf.Abs(z) < 47f && Mathf.Abs(x) < 34f
                || Mathf.Abs(z) < 28f && Mathf.Abs(x) < 51f || Mathf.Abs(z) < 49f && Mathf.Abs(x) < 23f;
            if (planted) continue;
            Tree(x + Random.Range(-1f, 1f), z + Random.Range(-1f, 1f), Random.Range(3.8f, 5f), root, greens, "trees_A_large", "trees_B_large");
        }

        // 草地上矮矮的小草，不挡路
        GrassTufts(root);
        look.extras?.Invoke(root);
    }

    // 横空地的边和基地外面的小营地。蓝方在左下，红方在右上，正好转半圈
    static void Base(int side, Transform root, Material stone)
    {
        string color = side < 0 ? "blue" : "red";
        float turn = side < 0 ? 0f : 180f;

        // 都按蓝方的位置写，红方把坐标取反
        void Put(string name, float x, float z, float size, float angle)
        {
            // 侧路从这里穿过去，不能挡路
            Vector3 spot = new Vector3(x * -side, 0f, z * -side);
            if (Ground.ToTrail(spot) > 0.2f && Ground.ToBends(spot) > 0.4f)
                Place("Props/" + name, x * -side, z * -side, size, root, stone, angle + turn);
        }

        float top = -Ground.Lane[3].z + Ground.WingHalf, bottom = -Ground.Lane[3].z - Ground.WingHalf, end = -Ground.WingEnd;
        for (float x = end; x < -12f; x += 1.7f) Edge(x * -side, (top + 1f) * -side, root, stone);
        for (float x = end; x < 12f; x += 1.7f) Edge(x * -side, (bottom - 1f) * -side, root, stone);
        for (float z = bottom; z <= top; z += 1.7f) Edge((end - 1f) * -side, z * -side, root, stone);

        Put("building_barracks_" + color, -35.5f, top + 3.8f, 3f, 180f);
        // 真正能买东西的铁匠铺在复活点旁边，这里只放民房
        Put("building_home_A_" + color, -22.5f, top + 3.8f, 2.8f, 180f);
        Put("building_home_A_" + color, end - 3.8f, -21f, 2.8f, 90f);
        Put("building_well_" + color, end - 3.4f, -29f, 2.4f, 90f);
        Put("weaponrack", -27f, top + 0.6f, 3f, 180f);
        Put("target", -19.5f, top + 0.4f, 3f, 180f);
        Put("bucket_arrows", -21f, top + 0.2f, 3f, 0f);
        Put("barrel", end + 0.4f, -17.4f, 3f, 0f);
        Put("barrel", end + 1.2f, -16.8f, 3f, 40f);
        Put("crate_A_big", end + 0.5f, bottom + 0.8f, 3f, 15f);
        Put("crate_B_small", end + 1.8f, bottom + 0.4f, 3f, 50f);
        Put("sack", -33f, top + 0.3f, 3f, 20f);
        Put("wheelbarrow", -24.5f, bottom - 0.2f, 3f, -60f);
        Put("resource_lumber", -29.5f, bottom - 0.4f, 3f, 80f);
        foreach (float x in new[] { -33f, -27f, -21f, 8f }) Put("flag_" + color, x, bottom + 0.2f, 3.6f, 90f);
    }

    // 沿着圆弧里侧排一圈石头和矮树
    static void BendEdge(Ground.Bend bend, Transform root, Material stone)
    {
        int count = Mathf.CeilToInt(bend.radius * Mathf.PI / 2f / 1.3f);
        for (int i = 0; i <= count; i++)
        {
            float angle = Mathf.PI / 2f * i / count;
            Vector3 outward = new Vector3(-bend.into.x * Mathf.Cos(angle), 0f, -bend.into.z * Mathf.Sin(angle));
            Vector3 spot = bend.Center + outward * (bend.radius - 1f);
            Edge(spot.x, spot.z, root, stone);
        }
    }

    // 侧路两边和商店空地外圈
    static void TrailEdge(Vector3[] trail, Vector3 shop, Transform root, Material stone)
    {
        for (int i = 0; i + 1 < trail.Length; i++)
        {
            Vector3 along = trail[i + 1] - trail[i], right = Vector3.Cross(Vector3.up, along).normalized;
            int count = Mathf.CeilToInt(along.magnitude / 1.8f);
            for (int k = 0; k < count; k++)
                foreach (float bank in new[] { -1f, 1f })
                {
                    Vector3 spot = trail[i] + along * k / count + right * bank * (Ground.TrailHalf + 1f);
                    Edge(spot.x, spot.z, root, stone);
                }
        }
        RoundEdge(shop, Ground.ShopRadius, 17f, root, stone);
    }

    // 圆形空地外面围一圈，每隔 step 度放一个
    static void RoundEdge(Vector3 center, float radius, float step, Transform root, Material stone)
    {
        for (float angle = 0f; angle < 360f; angle += step)
        {
            Vector2 spot = Turned(angle, radius + 1f);
            Edge(center.x + spot.x, center.z + spot.y, root, stone);
        }
    }

    // 帐篷和铁匠铺占的地方不能长树
    static bool UnderTent(float x, float z)
    {
        foreach (Vector3 shop in Ground.Shops)
        {
            Vector3 corner = new Vector3(Mathf.Sign(shop.x), 0f, Mathf.Sign(shop.z)).normalized;
            if (Ground.Distance(shop + corner * 5.6f, new Vector3(x, 0f, z)) < 3.4f) return true;
        }
        foreach (bool enemy in new[] { false, true })
        {
            Vector3 smith = Ground.Lane[enemy ? 3 : 0] + Ground.SpawnOffset * (enemy ? 1f : -1f) + Ground.BaseCorner(enemy) * 5.6f;
            if (Ground.Distance(smith, new Vector3(x, 0f, z)) < 3.4f) return true;
        }
        return false;
    }

    // 空地边缘的矮树或石头：走不过去的地方，看起来也要走不过去
    static void Edge(float x, float z, Transform root, Material stone)
    {
        if (UnderTent(x, z)) return;
        x += Random.Range(-0.4f, 0.4f);
        z += Random.Range(-0.3f, 0.3f);
        if (ToOpen(x, z) < 0.5f || Mathf.Abs(x) < 11.6f && Mathf.Abs(z) < 34.6f) return;
        if (Random.value < 0.45f)
            Place(Pick("Props/trees_A_small", "Props/trees_B_small"), x, z, Random.Range(1.3f, 1.8f), root, Greens()[Random.Range(0, 3)], Random.Range(0, 360));
        else
            Place(Pick("Nature/rock_single_A", "Nature/rock_single_B", "Props/rock_single_C", "Nature/rock_single_D", "Props/rock_single_E"), x, z, Random.Range(2.4f, 4.2f), root, Rocks(stone), Random.Range(0, 360));
    }

    static void GrassTufts(Transform root)
    {
        List<Vector3> points = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<Color> colors = new List<Color>();
        List<int> corners = new List<int>();

        for (int i = 0; i < look.tufts; i++)
        {
            float x = Random.Range(3.9f, 13f) * (Random.value < 0.5f ? -1f : 1f), z = Random.Range(-35f, 35f);
            // 一部分撒到两头的横空地里
            if (i % 3 == 0)
            {
                x = Random.Range(3f, Ground.WingEnd - 1f) * (x < 0f ? -1f : 1f);
                z = Ground.Lane[3].z * Mathf.Sign(x) + Random.Range(-1f, 1f) * (Ground.WingHalf - 0.5f);
            }
            // 侧路上也撒一些
            if (i % 5 == 1)
            {
                Vector3[] trail = Ground.Trails[i / 5 % 2];
                Vector3 spot = Vector3.Lerp(trail[i / 10 % 10], trail[i / 10 % 10 + 1], Random.value);
                x = spot.x + Random.Range(-2.6f, 2.6f);
                z = spot.z + Random.Range(-2.6f, 2.6f);
            }
            bool wild = Mathf.Abs(x) > 13f && ToOpen(x, z) > 0f;
            bool camp = Mathf.Abs(z) < 8f && ToOpen(x, z) < -0.8f;
            Vector3 place = new Vector3(x, 0f, z);
            bool onRoad = Ground.Distance(place, Ground.LanePoint(Ground.LaneProgress(place))) < 2.6f;
            bool plaza = Mathf.Min(Ground.Distance(place, Ground.Lane[0]), Ground.Distance(place, Ground.Lane[3])) < 7.8f;
            // 符文开关上不长草
            bool seal = Mathf.Min(Ground.Distance(place, Ground.SealPost), Ground.Distance(place, -Ground.SealPost)) < 2.4f;
            if (wild || camp || onRoad || plaza || seal || Mathf.Abs(z - RiverZ(x)) < 3.4f) continue;

            // 每丛 5 根草；十分之一开花
            bool flower = i % 10 == 0;
            Color petal = i % 20 == 0 ? look.flowerA : look.flowerB;
            for (int k = 0; k < 5; k++)
            {
                Vector3 foot = new Vector3(x + Random.Range(-0.14f, 0.14f), 0f, z + Random.Range(-0.14f, 0.14f));
                float angle = Random.Range(0f, Mathf.PI * 2f);
                Vector3 wide = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.05f;
                Vector3 tip = foot + new Vector3(Random.Range(-0.15f, 0.15f), Random.Range(0.25f, 0.42f), Random.Range(-0.15f, 0.15f));
                Color green = Color.Lerp(look.tuftDark, look.tuftLight, Random.value);
                int start = points.Count;
                points.AddRange(new[] { foot - wide, foot + wide, tip });
                uv.AddRange(new[] { Vector2.zero, Vector2.zero, Vector2.up });
                colors.AddRange(new[] { green, green, green });
                corners.AddRange(new[] { start, start + 2, start + 1 });

                if (!flower || k > 2) continue;
                start = points.Count;
                foreach (Vector3 corner in new[] { new Vector3(-1f, 0f, 0f), new Vector3(0f, 0f, 1f), new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, -1f) })
                {
                    points.Add(tip + corner * 0.09f);
                    uv.Add(Vector2.up);
                    colors.Add(petal);
                }
                corners.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
        }

        GameObject tufts = new GameObject("Tufts", typeof(MeshFilter), typeof(MeshRenderer));
        tufts.transform.SetParent(root);
        tufts.GetComponent<MeshFilter>().sharedMesh = SaveMesh(look.prefix + "Tufts", points, uv, corners, colors);
        tufts.GetComponent<MeshRenderer>().sharedMaterial = ShaderMaterial("Tufts", "Lane/Grass");
        tufts.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    // ---------- 小工具 ----------

    // 在当前地图下面，把同名的旧物体换成一个新的空物体
    static Transform Root(string name)
    {
        Transform old = map.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Transform made = new GameObject(name).transform;
        made.SetParent(map);
        return made;
    }

    static string Pick(params string[] names)
    {
        return names[Random.Range(0, names.Length)];
    }

    static void Tree(float x, float z, float size, Transform root, Material[] greens, params string[] names)
    {
        if (UnderTent(x, z)) return;
        if (Mathf.Abs(z - RiverZ(x)) < 3.2f || ToOpen(x, z) < 0.4f + size * 0.45f || NearRuin(x, z)) return;
        // 基地上方和外侧留给营地的房子
        float toBase = Mathf.Abs(x) - 16f, off = z * Mathf.Sign(x);
        if (toBase > 0f && toBase < 26f && off > 11.4f && off < 34f && ToOpen(x, z) < 5.5f) return;
        string name = Pick(names);
        Place(name.Contains("/") ? name : "Nature/" + name, x, z, size, root, greens[Random.Range(0, greens.Length)], Random.Range(0, 360));
    }

    static void Place(string name, float x, float z, float size, Transform root, Material material, float angle, float lift = 0f)
    {
        GameObject model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Kit + name + ".fbx"), root);
        model.name = Path.GetFileName(name);
        model.transform.position = new Vector3(x, Mathf.Max(0f, Height(x, z)) + lift, z);
        model.transform.rotation = Quaternion.Euler(0f, angle, 0f);
        model.transform.localScale = Vector3.one * size;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            renderer.sharedMaterials = renderer.sharedMaterials.Select(old => material).ToArray();
        GameObjectUtility.SetStaticEditorFlags(model, StaticEditorFlags.BatchingStatic);
    }

    // 同一张贴图乘上不同颜色，树就不会全是一种绿
    static Material[] Greens()
    {
        if (look.mossy) return look.trees.Select((tint, i) => Leafy("Leaf" + (i + 1), look.palette, tint, 0f)).ToArray();
        return look.trees.Select((tint, i) => MakeMaterial(look.prefix + "Tree" + (i + 1), look.palette, tint)).ToArray();
    }

    static GameObject Block(Transform root, Vector3 position, Vector3 size, Material material, float angle)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(block.GetComponent<Collider>());
        block.transform.SetParent(root);
        block.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, angle, 0f));
        block.transform.localScale = size;
        block.GetComponent<Renderer>().sharedMaterial = material;
        return block;
    }

    static Material MakeMaterial(string name, string picture, Color color)
    {
        Material material = LoadOrCreate(name, "Universal Render Pipeline/Lit");
        material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(picture);
        color.a = 1f;
        material.color = color;
        material.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material WaterMaterial()
    {
        Material water = ShaderMaterial(look.prefix + "Water", "Lane/Water");
        look.water?.Invoke(water);
        return water;
    }

    static Material Plain(string name, Color color)
    {
        Material material = LoadOrCreate(name, "Universal Render Pipeline/Lit");
        color.a = 1f;
        material.color = color;
        material.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material ShaderMaterial(string name, string shader)
    {
        return LoadOrCreate(name, shader);
    }

    static Material LoadOrCreate(string name, string shader)
    {
        string path = "Assets/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }

    static Mesh SaveMesh(string name, List<Vector3> points, List<Vector2> uv, List<int> corners, List<Color> colors = null)
    {
        Directory.CreateDirectory(Meshes);
        string path = Meshes + name + ".asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = mesh == null;
        if (isNew) mesh = new Mesh();

        mesh.Clear();
        mesh.SetVertices(points);
        mesh.SetUVs(0, uv);
        if (colors != null) mesh.SetColors(colors);
        mesh.SetTriangles(corners, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();

        if (isNew) AssetDatabase.CreateAsset(mesh, path);
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static void Done()
    {
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
    }
}
