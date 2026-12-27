using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

// 女法师的身体：骨架和动作借用 KayKit 的法师，外形全部用代码捏出来。
// 每个部件都是简单形状：旋转出来的（裙子、帽子）、椭球（头、手），或者沿着曲线的管子（头发、腿）
public static class WitchSetup
{
    const string MeshFile = "Assets/Models/Witch.asset";
    const float Turn = Mathf.PI * 2f;

    static Material skin, face, hair, dress, gold, white, dark, gem, tail;

    // ---------- 组装 ----------

    // 返回的物体上带 WitchFloat，里面的 Body 才是带骨架的模型
    public static GameObject Build(Transform parent, string controller)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Models")) AssetDatabase.CreateFolder("Assets", "Models");
        AssetDatabase.DeleteAsset(MeshFile);
        AssetDatabase.CreateAsset(new Mesh { name = "Empty" }, MeshFile);
        Paint();

        GameObject root = new GameObject("Float");
        root.transform.SetParent(parent, false);
        GameObject body = ArtSetup.Person("Mage", skin, controller, root.transform, 1f, "2H_Staff");
        body.name = "Body";
        // 只留骨架
        foreach (Renderer old in body.GetComponentsInChildren<Renderer>(true).ToArray()) Object.DestroyImmediate(old.gameObject);
        Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        foreach (Transform bone in body.GetComponentsInChildren<Transform>()) bones[bone.name] = bone;

        WitchFloat fly = root.AddComponent<WitchFloat>();
        fly.body = body.transform;
        Head(bones["head"]);
        fly.hair = LongHair(bones["head"]);
        Hat(bones["head"]);
        Bodice(bones["chest"]);
        fly.skirt = Skirt(bones["hips"]);
        foreach (float side in new[] { -1f, 1f }) Arm(bones, side);

        Transform tailRoot = Pivot("Tail", bones["hips"], new Vector3(0f, 0.56f, -0.13f));
        fly.tail = tailRoot.gameObject.AddComponent<MeshFilter>();
        tailRoot.gameObject.AddComponent<MeshRenderer>().sharedMaterial = tail;

        fly.staff = Staff(body.transform);

        // 脚下的淡光，贴着地面，不跟着上下浮
        GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(glow.GetComponent<Collider>());
        glow.name = "GroundGlow";
        glow.transform.SetParent(root.transform, false);
        glow.transform.localPosition = Vector3.up * 0.06f;
        glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        glow.transform.localScale = Vector3.one * 1.9f;
        fly.groundGlow = glow.GetComponent<Renderer>();
        fly.groundGlow.sharedMaterial = Resources.Load<Material>("GlowDot");

        AssetDatabase.SaveAssets();
        return root;
    }

    // 飘着走，所以“跑步”也播放站立的动作
    public static void FloatInsteadOfRun(AnimatorController controller)
    {
        ChildAnimatorState[] states = controller.layers[0].stateMachine.states;
        states.First(s => s.state.name == "Run").state.motion = states.First(s => s.state.name == "Idle").state.motion;
        EditorUtility.SetDirty(controller);
    }

    static void Paint()
    {
        skin = Flat("WitchSkin", new Color(1f, 0.886f, 0.824f), 0.38f);
        face = Textured("WitchFace", 0.42f);
        // 头发和帽子的影子不落在脸和脖子上
        foreach (Material soft in new[] { face, skin })
        {
            soft.SetFloat("_ReceiveShadows", 0f);
            soft.EnableKeyword("_RECEIVE_SHADOWS_OFF");
        }
        hair = Textured("WitchHair", 0.12f);
        tail = Textured("WitchTail", 0.1f);
        dress = Textured("WitchDress", 0.05f);
        gold = Flat("WitchGold", new Color(1f, 0.76f, 0.34f), 0.15f);
        white = Flat("WitchWhite", new Color(0.93f, 0.92f, 1f), 0.15f);
        dark = Flat("WitchDark", new Color(0.2f, 0.15f, 0.44f), 0.05f);
        gem = Flat("WitchGem", new Color(0.35f, 0.75f, 1f), 1.3f);
        foreach (Material open in new[] { dress, white, dark }) open.SetFloat("_Cull", 0f);
    }

    static Material Flat(string name, Color color, float shine)
    {
        Material made = ArtSetup.MakeMaterial(name, "");
        made.color = color;
        // 自己带一点光，阴影里也不会发黑
        made.SetColor("_EmissionColor", color * shine);
        EditorUtility.SetDirty(made);
        return made;
    }

    static Material Textured(string name, float shine)
    {
        Material made = ArtSetup.MakeMaterial(name, "Assets/Textures/" + name + ".png");
        made.SetTexture("_EmissionMap", made.mainTexture);
        made.SetColor("_EmissionColor", Color.white * shine);
        EditorUtility.SetDirty(made);
        return made;
    }

    // ---------- 头 ----------

    static readonly Vector3 HeadAt = new Vector3(0f, 1.585f, 0f);

    static void Head(Transform bone)
    {
        // 脸：椭球，两颊鼓一点，下巴短而圆。贴图从正面投影上去，眼睛就画在贴图里。
        // 明暗也压平：整张脸几乎按同一个方向受光，就不会有灰影显得凹进去
        Shape head = new Shape { flat = 0.85f };
        head.Ball(HeadAt, new Vector3(0.37f, 0.37f, 0.35f), 40, 28, p =>
        {
            float low = Mathf.Clamp01(-p.y);
            float cheek = Mathf.Sin(Mathf.Clamp01(low / 0.85f) * Mathf.PI);
            return new Vector3(p.x * (1f + 0.06f * cheek - 0.08f * low * low), p.y * (p.y < 0f ? 0.92f : 1f), p.z * (1f + 0.05f * cheek));
        }, p =>
        {
            // 后脑勺取脸边缘的颜色，那里只有皮肤
            Vector2 spot = new Vector2(p.x, p.y);
            if (p.z <= 0f) spot = spot.normalized;
            return spot * 0.49f + Vector2.one * 0.5f;
        });
        head.Put("Face", bone, face);

        // 耳朵和脖子
        Shape bits = new Shape();
        foreach (float side in new[] { -1f, 1f }) bits.Ball(HeadAt + new Vector3(side * 0.36f, -0.06f, 0.0f), new Vector3(0.04f, 0.08f, 0.05f), 10, 8);
        bits.Tube(new[] { new Vector3(0f, 1.12f, 0f), new Vector3(0f, 1.32f, 0f) }, t => 0.07f, 12);
        bits.Put("Skin", bone, skin);

        // 头发顶：比头大一圈的壳，前面留出脸
        Shape cap = new Shape();
        const int around = 48, down = 16;
        cap.Grid(around, down, (i, k) =>
        {
            float angle = i / (float)around * Turn, front = Mathf.Cos(angle);
            float lowest = Mathf.Lerp(150f, 62f, Mathf.SmoothStep(0f, 1f, (front + 0.25f) / 0.9f));
            float fall = k / (float)down * lowest * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Sin(angle) * Mathf.Sin(fall), Mathf.Cos(fall), front * Mathf.Sin(fall));
            return HeadAt + Vector3.Scale(p, new Vector3(0.42f, 0.42f, 0.41f)) + Vector3.up * 0.01f;
        }, (i, k) => new Vector2(0.5f, 1f - k / (float)down * 0.35f));

        // 刘海：一片片从头顶弯下来，中间短，两边长
        float[] spots = { -58f, -40f, -23f, -7f, 9f, 25f, 42f, 60f };
        for (int i = 0; i < spots.Length; i++)
        {
            float a = spots[i] * Mathf.Deg2Rad, reach = Mathf.Abs(spots[i]) / 60f;
            Vector3 out_ = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            float end = Mathf.Lerp(0.06f, -0.12f, reach * reach) + (i % 2) * 0.035f;
            cap.Lock(HeadAt, new[]
            {
                out_ * 0.16f + Vector3.up * 0.40f, out_ * 0.35f + Vector3.up * 0.28f,
                out_ * 0.425f + Vector3.up * 0.14f, out_ * 0.415f + new Vector3((i % 2 - 0.5f) * 0.05f, end, 0f)
            }, 0.105f, 0.035f, 0.75f);
        }

        // 脸两边垂到胸前的长发
        foreach (float side in new[] { -1f, 1f })
        {
            cap.Lock(HeadAt, new[]
            {
                new Vector3(side * 0.30f, 0.26f, 0.20f), new Vector3(side * 0.41f, 0.02f, 0.17f), new Vector3(side * 0.40f, -0.28f, 0.17f),
                new Vector3(side * 0.33f, -0.52f, 0.20f), new Vector3(side * 0.37f, -0.78f, 0.17f)
            }, 0.085f, 0.05f, 0.1f);
        }
        cap.Put("Hair", bone, hair);
    }

    // 背后的长发单独一块，可以绕着后脑勺摆
    static Transform LongHair(Transform bone)
    {
        Transform pivot = Pivot("LongHair", bone, HeadAt + new Vector3(0f, 0.1f, -0.2f));
        Shape locks = new Shape();
        for (int layer = 0; layer < 2; layer++)
        {
            int count = layer == 0 ? 9 : 6;
            for (int i = 0; i < count; i++)
            {
                float x = (i / (count - 1f) * 2f - 1f) * (layer == 0 ? 1f : 0.7f), curl = (i % 2 == 0 ? 1f : -1f) * 0.05f;
                float back = -Mathf.Sqrt(1f - x * x * 0.75f), end = -1.12f + Mathf.Abs(x) * 0.26f + layer * 0.12f, deep = layer * 0.07f;
                locks.Lock(HeadAt, new[]
                {
                    new Vector3(x * 0.30f, 0.16f, back * 0.32f), new Vector3(x * 0.41f, -0.16f, back * 0.40f - deep),
                    new Vector3(x * 0.42f + curl, -0.46f, back * 0.36f - deep), new Vector3(x * 0.47f - curl, -0.78f, back * 0.40f - deep),
                    new Vector3(x * 0.56f + curl, end, back * 0.50f - deep)
                }, 0.125f, 0.06f, 0f);
            }
        }
        locks.Put("Locks", pivot, hair);
        return pivot;
    }

    // 歪戴的小魔女帽，尖顶弯向一边。做得小，从上面看也能看到头发
    static void Hat(Transform bone)
    {
        Transform pivot = Pivot("Hat", bone, HeadAt + new Vector3(0.10f, 0.355f, -0.06f));
        pivot.rotation = Quaternion.Euler(-10f, 0f, -14f);

        Shape brim = new Shape();
        brim.Lathe(new[] { V(0.02f, 0.18f), V(0f, 0.30f), V(0.03f, 0.40f), V(0.045f, 0.41f), V(0.03f, 0.30f), V(0.045f, 0.18f) }, 36, 1f, (a, t) => 1f + 0.03f * Mathf.Sin(a * 3f));
        Vector3[] spine = { Vector3.zero, new Vector3(0f, 0.16f, 0f), new Vector3(0.02f, 0.32f, -0.02f), new Vector3(0.10f, 0.45f, -0.06f), new Vector3(0.22f, 0.50f, -0.10f) };
        brim.Tube(spine, t => Mathf.Lerp(0.215f, 0.012f, Mathf.Pow(t, 0.8f)), 24);
        brim.Local("Felt", pivot, dark);

        Shape trim = new Shape();
        trim.Lathe(new[] { V(0.04f, 0.222f), V(0.10f, 0.205f) }, 30, 1f);
        trim.Ring(Vector3.up * 0.038f, 0.408f, 0.012f);
        trim.Star(new Vector3(0f, 0.09f, 0.225f), 0.075f, 0.03f);
        trim.Ball(new Vector3(0.235f, 0.50f, -0.105f), Vector3.one * 0.035f, 10, 8);
        trim.Local("Gold", pivot, gold);
    }

    // ---------- 身体 ----------

    static void Bodice(Transform bone)
    {
        Shape top = new Shape();
        top.Lathe(new[] { V(0.60f, 0.125f), V(0.70f, 0.125f), V(0.84f, 0.165f), V(0.95f, 0.185f), V(1.06f, 0.17f), V(1.14f, 0.11f), V(1.17f, 0.07f) }, 24, 0.82f, null, 0.5f);
        top.Put("Top", bone, dress);

        // 小披肩
        Shape cape = new Shape();
        cape.Lathe(new[] { V(0.90f, 0.335f), V(0.98f, 0.30f), V(1.09f, 0.215f), V(1.17f, 0.10f), V(1.19f, 0.075f) }, 36, 0.85f, (a, t) => 1f + 0.05f * (1f - t) * Mathf.Sin(a * 9f));
        cape.Put("Cape", bone, white);

        Shape trim = new Shape();
        trim.Ring(new Vector3(0f, 1.18f, 0f), 0.085f, 0.018f);
        trim.Ring(new Vector3(0f, 0.63f, 0f), 0.13f, 0.024f, 0.85f);
        trim.Star(new Vector3(0f, 1.05f, 0.235f), 0.075f, 0.04f);
        trim.Put("Gold", bone, gold);
        Shape stone = new Shape();
        stone.Ball(new Vector3(0f, 1.05f, 0.255f), Vector3.one * 0.03f, 10, 8);
        stone.Put("Gem", bone, gem);

        // 背后的大蝴蝶结
        Shape bow = new Shape();
        foreach (float side in new[] { -1f, 1f })
        {
            bow.Lock(Vector3.zero, new[] { new Vector3(0f, 0.65f, -0.13f), new Vector3(side * 0.16f, 0.76f, -0.19f), new Vector3(side * 0.30f, 0.68f, -0.20f), new Vector3(side * 0.16f, 0.60f, -0.20f), new Vector3(0f, 0.65f, -0.14f) }, 0.055f, 0.03f, 1f);
            bow.Lock(Vector3.zero, new[] { new Vector3(0f, 0.64f, -0.14f), new Vector3(side * 0.10f, 0.48f, -0.27f), new Vector3(side * 0.18f, 0.24f, -0.42f) }, 0.05f, 0.015f, 1f);
        }
        bow.Put("Bow", bone, white);
    }

    static Transform Skirt(Transform bone)
    {
        Transform pivot = Pivot("Skirt", bone, new Vector3(0f, 0.62f, 0f));
        Shape over = new Shape();
        // 前短后长，边上有大波浪
        Func<float, float, float> folds = (a, t) => 1f + 0.10f * (1f - t) * Mathf.Sin(a * 8f);
        over.Lathe(new[] { V(0.14f, 0.50f), V(0.20f, 0.45f), V(0.32f, 0.345f), V(0.45f, 0.24f), V(0.56f, 0.155f), V(0.635f, 0.122f) }, 64, 0.92f, folds, 0f, (a, t) => (Mathf.Cos(a) * 0.13f) * (1f - t) * (1f - t));
        over.Put("Dress", pivot, dress);

        Shape under = new Shape();
        under.Lathe(new[] { V(0.04f, 0.45f), V(0.16f, 0.40f), V(0.34f, 0.28f), V(0.52f, 0.15f) }, 64, 0.92f, (a, t) => 1f + 0.09f * (1f - t) * Mathf.Sin(a * 11f + 1f), 0f, (a, t) => (Mathf.Cos(a) * 0.12f) * (1f - t) * (1f - t));
        under.Put("Petticoat", pivot, white);

        // 腿并拢、脚尖朝下，一条腿稍微弯一点
        Shape legs = new Shape(), shoes = new Shape();
        foreach (float side in new[] { -1f, 1f })
        {
            float bend = side > 0f ? 0.10f : 0f;
            Vector3 knee = new Vector3(side * 0.07f, 0.20f, 0.03f + bend * 0.6f), ankle = new Vector3(side * 0.05f, -0.10f + bend * 0.8f, -0.04f - bend);
            legs.Tube(new[] { new Vector3(side * 0.08f, 0.50f, 0f), knee, ankle }, t => Mathf.Lerp(0.075f, 0.036f, t), 12);
            shoes.Tube(new[] { ankle + new Vector3(0f, 0.05f, 0.005f), ankle + new Vector3(0f, -0.05f, 0.02f), ankle + new Vector3(0f, -0.15f, 0.07f) }, t => Mathf.Lerp(0.05f, 0.02f, t), 12);
        }
        legs.Put("Legs", pivot, white);
        shoes.Put("Shoes", pivot, dark);
        return pivot;
    }

    static void Arm(Dictionary<string, Transform> bones, float side)
    {
        string end = side < 0f ? ".l" : ".r";
        Vector3 At(float x, float y = 1.11f) => new Vector3(side * x, y, 0f);

        Shape puff = new Shape();
        puff.Ball(At(0.25f), new Vector3(0.10f, 0.095f, 0.095f), 16, 12);
        puff.Put("Puff", bones["upperarm" + end], white);
        Shape upper = new Shape();
        upper.Tube(new[] { At(0.24f), At(0.46f) }, t => 0.048f, 12);
        upper.Put("Upper", bones["upperarm" + end], skin);

        // 喇叭袖
        Shape sleeve = new Shape();
        sleeve.Tube(new[] { At(0.42f), At(0.55f), At(0.72f) }, t => Mathf.Lerp(0.055f, 0.13f, t * t), 18, false);
        sleeve.Put("Sleeve", bones["lowerarm" + end], dark);
        Shape cuff = new Shape();
        cuff.Tube(new[] { At(0.705f), At(0.73f) }, t => 0.133f, 18, false);
        cuff.Put("Cuff", bones["lowerarm" + end], gold);
        Shape fore = new Shape();
        fore.Tube(new[] { At(0.50f), At(0.76f) }, t => 0.042f, 12);
        fore.Put("Forearm", bones["lowerarm" + end], skin);
        Shape hand = new Shape();
        hand.Ball(At(0.80f), new Vector3(0.065f, 0.05f, 0.055f), 12, 10);
        hand.Put("Hand", bones["hand" + end], skin);
    }

    // 浮在右手边的法杖：细杆、月牙、中间一颗发光的宝石
    static Transform Staff(Transform body)
    {
        Transform pivot = Pivot("Staff", body, new Vector3(0.62f, 0.78f, 0.12f));
        Shape pole = new Shape();
        pole.Tube(new[] { Vector3.down * 0.78f, Vector3.up * 0.62f }, t => 0.022f, 10);
        pole.Local("Pole", pivot, dark);

        Shape metal = new Shape();
        List<Vector3> moon = new List<Vector3>();
        for (int i = 0; i <= 20; i++)
        {
            float a = Mathf.Lerp(-62f, 242f, i / 20f) * Mathf.Deg2Rad;
            moon.Add(new Vector3(-Mathf.Cos(a) * 0.19f, 0.83f - Mathf.Sin(a) * 0.19f, 0f));
        }
        metal.Tube(moon.ToArray(), t => 0.006f + 0.034f * Mathf.Sin(t * Mathf.PI), 10);
        metal.Ball(Vector3.up * 0.60f, new Vector3(0.045f, 0.035f, 0.045f), 12, 8);
        metal.Ball(Vector3.down * 0.80f, new Vector3(0.03f, 0.06f, 0.03f), 10, 8);
        metal.Local("Moon", pivot, gold);

        Shape stone = new Shape();
        stone.Lathe(new[] { V(0.70f, 0.001f), V(0.84f, 0.085f), V(1.02f, 0.001f) }, 6, 1f);
        stone.Local("Gem", pivot, gem);
        return pivot;
    }

    // ---------- 捏形状的工具 ----------

    static Vector2 V(float height, float radius) { return new Vector2(radius, height); }

    static Transform Pivot(string name, Transform parent, Vector3 at)
    {
        Transform made = new GameObject(name).transform;
        made.position = at;
        made.SetParent(parent, true);
        return made;
    }

    // 一个部件的点、贴图坐标和三角形，可以连着加好几块
    class Shape
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<int> corners = new List<int>();
        // 0 按真实形状受光，1 整块都当成朝着正前方偏上
        public float flat;

        // 所有形状都是一张“卷起来的格子”：across 列、down 行，每个格子两个三角形
        public void Grid(int across, int down, Func<int, int, Vector3> place, Func<int, int, Vector2> paint)
        {
            int first = points.Count;
            for (int k = 0; k <= down; k++)
                for (int i = 0; i <= across; i++)
                {
                    points.Add(place(i, k));
                    uv.Add(paint(i, k));
                    if (i == across || k == down) continue;
                    int a = first + k * (across + 1) + i, b = a + across + 1;
                    corners.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
        }

        public void Ball(Vector3 center, Vector3 size, int across, int down, Func<Vector3, Vector3> bend = null, Func<Vector3, Vector2> paint = null)
        {
            Vector3 On(int i, int k)
            {
                float a = i / (float)across * Turn, f = k / (float)down * Mathf.PI;
                return new Vector3(Mathf.Sin(a) * Mathf.Sin(f), Mathf.Cos(f), Mathf.Cos(a) * Mathf.Sin(f));
            }
            Grid(across, down, (i, k) => center + Vector3.Scale(bend != null ? bend(On(i, k)) : On(i, k), size), (i, k) => paint != null ? paint(On(i, k)) : new Vector2(0.5f, 1f - k / (float)down));
        }

        // 把一条轮廓线绕着竖轴转一圈。profile 从下往上：x 是半径，y 是高度
        public void Lathe(Vector2[] profile, int across, float deep, Func<float, float, float> folds = null, float lowV = 0f, Func<float, float, float> raise = null)
        {
            int down = profile.Length - 1;
            Grid(across, down, (i, k) =>
            {
                Vector2 p = profile[down - k];
                float a = i / (float)across * Turn, t = 1f - k / (float)down, r = p.x * (folds != null ? folds(a, t) : 1f);
                return new Vector3(Mathf.Sin(a) * r, p.y + (raise != null ? raise(a, t) : 0f), Mathf.Cos(a) * r * deep);
            }, (i, k) => new Vector2(i / (float)across * 2f, Mathf.Lerp(lowV, 1f, 1f - k / (float)down)));
        }

        // 沿着一串点的圆管
        public void Tube(Vector3[] path, Func<float, float> radius, int across, bool closed = true)
        {
            int down = (path.Length - 1) * 5;
            Grid(across, down + (closed ? 2 : 0), (i, k) =>
            {
                int n = closed ? Mathf.Clamp(k - 1, 0, down) : k;
                float t = n / (float)down, a = i / (float)across * Turn;
                bool pinch = closed && (k == 0 || k == down + 2);
                Quaternion turn = Along(path, t);
                return Curve(path, t) + turn * new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (pinch ? 0f : radius(t));
            }, (i, k) => new Vector2(0.5f, 1f - k / (float)(down + 2)));
        }

        // 一缕头发：扁的管子，中间宽，末端收成尖。宽的一面朝着远离 center 的方向
        public void Lock(Vector3 center, Vector3[] path, float width, float thick, float lowV)
        {
            const int across = 10;
            int down = (path.Length - 1) * 6;
            Grid(across, down, (i, k) =>
            {
                float t = k / (float)down, a = i / (float)across * Turn;
                Vector3 at = Curve(path, t), along = Curve(path, Mathf.Min(1f, t + 0.02f)) - Curve(path, Mathf.Max(0f, t - 0.02f));
                Vector3 outward = new Vector3(at.x, 0f, at.z);
                if (outward.sqrMagnitude < 0.0001f) outward = Vector3.back;
                Vector3 across_ = Vector3.Cross(along, outward).normalized, up = Vector3.Cross(across_, along).normalized;
                float full = Mathf.Min(1f, 0.35f + t * 3f) * Mathf.Pow(1f - Mathf.Pow(t, 2.4f), 0.8f) + 0.004f;
                return center + at + (across_ * (Mathf.Cos(a) * width) - up * (Mathf.Sin(a) * thick)) * full;
            }, (i, k) => new Vector2(0.5f, Mathf.Lerp(1f, lowV, k / (float)down)));
        }

        public void Ring(Vector3 center, float radius, float thick, float deep = 0.82f)
        {
            const int across = 10, down = 36;
            Grid(across, down, (i, k) =>
            {
                float a = i / (float)across * Turn, b = -k / (float)down * Turn;
                float r = radius + Mathf.Cos(a) * thick;
                return center + new Vector3(Mathf.Sin(b) * r, Mathf.Sin(a) * thick, Mathf.Cos(b) * r * deep);
            }, (i, k) => new Vector2(0.5f, 0.5f));
        }

        // 五角星，正面朝前
        public void Star(Vector3 center, float size, float thick)
        {
            Grid(10, 2, (i, k) =>
            {
                if (k != 1) return center + Vector3.forward * (k == 0 ? thick : -thick) / 2f;
                float a = i / 10f * Turn, r = size * (i % 2 == 0 ? 1f : 0.45f);
                return center + new Vector3(Mathf.Sin(a) * r, Mathf.Cos(a) * r, 0f);
            }, (i, k) => new Vector2(0.5f, 0.5f));
        }

        // 平滑地穿过每一个点（Catmull-Rom 曲线）
        static Vector3 Curve(Vector3[] p, float t)
        {
            if (p.Length == 2) return Vector3.Lerp(p[0], p[1], t);
            float f = t * (p.Length - 1);
            int i = Mathf.Min((int)f, p.Length - 2);
            f -= i;
            Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)];
            return 0.5f * (2f * b + (c - a) * f + (2f * a - 5f * b + 4f * c - d) * f * f + (3f * b - a - 3f * c + d) * f * f * f);
        }

        static Quaternion Along(Vector3[] path, float t)
        {
            Vector3 along = Curve(path, Mathf.Min(1f, t + 0.02f)) - Curve(path, Mathf.Max(0f, t - 0.02f));
            return Quaternion.FromToRotation(Vector3.forward, along.normalized);
        }

        // 按“人站在原点”的坐标捏好，再挂到骨头上，骨头动它就跟着动
        public void Put(string name, Transform bone, Material material)
        {
            GameObject part = Make(name, material);
            part.transform.SetParent(bone, true);
        }

        // 按父物体自己的坐标捏的
        public void Local(string name, Transform parent, Material material)
        {
            GameObject part = Make(name, material);
            part.transform.SetParent(parent, false);
        }

        GameObject Make(string name, Material material)
        {
            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(corners, 0);
            Smooth(mesh);
            if (flat > 0f) mesh.normals = mesh.normals.Select(n => Vector3.Lerp(n, new Vector3(0f, 0.45f, 0.9f), flat).normalized).ToArray();
            mesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(mesh, MeshFile);
            GameObject part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        // 卷起来的接缝处有两排重合的点，把它们的法线加在一起，就看不出缝
        static void Smooth(Mesh mesh)
        {
            mesh.RecalculateNormals();
            Vector3[] points = mesh.vertices, normals = mesh.normals;
            Dictionary<Vector3Int, Vector3> sums = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 5000f);
            for (int i = 0; i < points.Length; i++)
            {
                sums.TryGetValue(Key(points[i]), out Vector3 sum);
                sums[Key(points[i])] = sum + normals[i];
            }
            for (int i = 0; i < points.Length; i++)
                if (sums[Key(points[i])].sqrMagnitude > 0.01f) normals[i] = sums[Key(points[i])].normalized;
            mesh.normals = normals;
        }
    }
}
