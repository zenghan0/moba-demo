using UnityEngine;

// 地面的规则：哪里能走、哪里高。游戏和搭地图的代码都来这里查，保证看到的和走到的一样
public static class Ground
{
    // 桥：一半的宽和长，中间拱起多高
    public static readonly Vector2 BridgeHalf = new Vector2(3.4f, 4.2f);
    public const float BridgeRise = 1f;

    // 从主路通向野怪的水路：沿着河，一半的宽
    public const float PathHalf = 2.6f;

    // 地图最左和最右的野怪空地：以石台为中心的一个圆
    public const float CampRadius = 4.4f;
    public const float StoneRadius = 3.1f;
    public const float StoneRise = 0.5f;

    public static readonly Vector3[] Camps =
    {
        new Vector3(-28f, 0f, RiverZ(-28f)),
        new Vector3(28f, 0f, RiverZ(28f)),
    };

    // 小地图是正方形，这是它一半的边长
    public const float MinimapHalf = 38f;

    // ---------- 兵线 ----------

    // 从蓝方基地到红方基地，中间拐两次弯，像拉长的 Z
    public static readonly Vector3[] Lane =
    {
        new Vector3(-27f, 0f, -25f), new Vector3(0f, 0f, -25f),
        new Vector3(0f, 0f, 25f), new Vector3(27f, 0f, 25f),
    };

    // 上下两段横的空地：一半的宽，和最外面到哪里
    public const float WingHalf = 9f;
    public const float WingEnd = 36f;

    // 沿着兵线走 distance 米后在哪里
    public static Vector3 LanePoint(float distance)
    {
        for (int i = 0; i + 1 < Lane.Length; i++)
        {
            float length = Distance(Lane[i], Lane[i + 1]);
            if (distance <= length) return Vector3.Lerp(Lane[i], Lane[i + 1], distance / length);
            distance -= length;
        }
        return Lane[Lane.Length - 1];
    }

    // 反过来：某点相当于走到了兵线的第几米。取离它最近的那一段
    public static float LaneProgress(Vector3 point)
    {
        float best = 0f, nearest = float.MaxValue, walked = 0f;
        for (int i = 0; i + 1 < Lane.Length; i++)
        {
            Vector3 along = Lane[i + 1] - Lane[i];
            float t = Mathf.Clamp01(Vector3.Dot(point - Lane[i], along) / along.sqrMagnitude);
            float away = Distance(point, Lane[i] + along * t);
            if (away < nearest)
            {
                nearest = away;
                best = walked + along.magnitude * t;
            }
            walked += along.magnitude;
        }
        return best;
    }

    public static float LaneLength => LaneProgress(Lane[Lane.Length - 1]);

    // 河的中线：一条平缓的正弦曲线，到了两边就变直
    public static float RiverZ(float x)
    {
        return 1.5f * Mathf.Sin(Mathf.Clamp(x, -21f, 21f) * 0.16f);
    }

    // 某点比平地高多少：桥中间拱起，石台也高一截，边上都有一小段斜坡
    public static float HeightAt(Vector3 point)
    {
        float along = Mathf.SmoothStep(0f, 1f, (BridgeHalf.y - Mathf.Abs(point.z)) / 2.8f);
        float across = Mathf.SmoothStep(0f, 1f, (BridgeHalf.x + 0.5f - Mathf.Abs(point.x)) / 0.7f);
        float height = BridgeRise * along * across;

        foreach (Vector3 camp in Camps)
            height += StoneRise * Mathf.SmoothStep(0f, 1f, (StoneRadius + 0.6f - Distance(point, camp)) / 0.7f);

        return height;
    }

    // 走出边界时，拉回到最近的能走的地方。
    // 能走的地方由几块拼成：中路和两头是长方形，水路沿着河弯，野怪空地、商店和小湾是圆形，侧路是一串胶囊
    public static Vector3 KeepInside(Vector3 point, Vector2 half)
    {
        Vector3 best = new Vector3(
            Mathf.Clamp(point.x, -half.x, half.x), point.y, Mathf.Clamp(point.z, -half.y, half.y));

        // 左下和右上的横空地
        foreach (float side in new[] { -1f, 1f })
        {
            Vector3 inWing = InWing(point, side);
            if (Distance(point, inWing) < Distance(point, best)) best = inWing;
        }

        float x = Mathf.Clamp(point.x, Camps[0].x, Camps[1].x);
        float z = Mathf.Clamp(point.z, RiverZ(x) - PathHalf, RiverZ(x) + PathHalf);
        Vector3 onPath = new Vector3(x, point.y, z);
        if (Distance(point, onPath) < Distance(point, best)) best = onPath;

        foreach (Vector3 camp in Camps) Try(camp, CampRadius);
        foreach (Vector3[] trail in Trails)
            for (int i = 0; i + 1 < trail.Length; i++) Try(OnSegment(point, trail[i], trail[i + 1]), TrailHalf);
        foreach (Vector3 shop in Shops) Try(shop, ShopRadius);
        foreach (Vector3 bay in Bays) Try(bay, BayRadius);
        foreach (Bend bend in Bends)
            if (bend.Nearest(point, out Vector3 near) && Distance(point, near) < Distance(point, best)) best = near;
        return best;

        // 以 center 为圆心的一圈里，离 point 最近的地方
        void Try(Vector3 center, float radius)
        {
            center.y = point.y;
            Vector3 near = center + Vector3.ClampMagnitude(point - center, radius);
            if (Distance(point, near) < Distance(point, best)) best = near;
        }
    }

    // 横空地里离 point 最近的点。side 是 -1 指左下，1 指右上
    public static Vector3 InWing(Vector3 point, float side)
    {
        float middle = Lane[3].z * side;
        return new Vector3(
            side * Mathf.Clamp(point.x * side, 0f, WingEnd), point.y,
            Mathf.Clamp(point.z, middle - WingHalf, middle + WingHalf));
    }

    // ---------- 弧形的转角 ----------

    // 树林凸出来的直角，削成圆弧。corner 是原来的角，into 指向树林里面，radius 是圆弧的半径
    public readonly struct Bend
    {
        public readonly Vector3 corner, into;
        public readonly float radius;
        public Vector3 Center => corner + into * radius;

        public Bend(float x, float z, float intoX, float intoZ, float radius)
        {
            corner = new Vector3(x, 0f, z);
            into = new Vector3(intoX, 0f, intoZ);
            this.radius = radius;
        }

        // 转半圈，就是对方那边的同一个角
        public Bend Opposite => new Bend(-corner.x, -corner.z, -into.x, -into.z, radius);

        // 在角上这一小块方格里时，离圆弧外面最近的点。不在方格里返回 false，交给别的形状去管
        public bool Nearest(Vector3 point, out Vector3 near)
        {
            near = point;
            float u = (point.x - corner.x) * into.x, v = (point.z - corner.z) * into.z;
            if (u < 0f || v < 0f || u >= radius || v >= radius) return false;

            Vector3 away = point - Center;
            away.y = 0f;
            if (away.magnitude < radius)
            {
                near = Center + away.normalized * radius;
                near.y = point.y;
            }
            return true;
        }
    }

    // 只写蓝方这边的两个角，红方的算出来
    public static readonly Bend[] Bends = WithOpposites(
        new Bend(-26.6f, -16f, 1f, 1f, 3f), new Bend(-11f, 23f, -1f, -1f, 4f));

    static Bend[] WithOpposites(params Bend[] mine)
    {
        Bend[] all = new Bend[mine.Length * 2];
        for (int i = 0; i < mine.Length; i++)
        {
            all[i * 2] = mine[i];
            all[i * 2 + 1] = mine[i].Opposite;
        }
        return all;
    }

    // 离削出来的空地还有多远，负数就是在里面
    public static float ToBends(Vector3 point)
    {
        float best = float.MaxValue;
        foreach (Bend bend in Bends)
            if (bend.Nearest(point, out _)) best = Mathf.Min(best, bend.radius - Distance(point, bend.Center));
        return best;
    }

    // 蓝方的主塔在桥的中轴线上，水晶藏在小湾靠里的地方。红方的转半圈算出来
    public static readonly Vector3 TowerPost = new Vector3(0f, 0f, -13f);
    public static readonly Vector3 CrystalPost = new Vector3(-15f, 0f, -12f);
    // 镇守法阵的中心在兵线拐角的外侧，和主塔、桥排成一条直线
    public static readonly Vector3 WardPost = new Vector3(0f, 0f, -29f);

    // 树林里挖出来的小湾：一个圆，向里凹进去。先写蓝方的，红方取反
    public const float BayRadius = 4.6f;
    public static readonly Vector3[] Bays = { new Vector3(-14f, 0f, -13f), new Vector3(14f, 0f, 13f) };

    // 管着蓝方镇守法阵的符文开关，在侧路上，从神秘商店去蓝方水晶时会经过。红方取反
    public static readonly Vector3 SealPost = new Vector3(15f, 0f, -25.3f);

    // 蓝方霜符塔的位置，在兵线靠外的一侧，守着去水晶和基地的路
    public static readonly Vector3 FrostPost = new Vector3(-15f, 0f, -29.5f);

    // ---------- 侧路 ----------

    // 基地外侧那个角的方向，复活点和铁匠铺都在这一边
    public static readonly Vector3 SpawnOffset = new Vector3(5f, 0f, 4f);
    public static Vector3 BaseCorner(bool enemy) { return SpawnOffset.normalized * (enemy ? 1f : -1f); }

    // 从自己的基地，经过石灵，到角落的商店空地，再拐到对方水晶旁边。第二条是第一条转半圈
    public const float TrailHalf = 2.4f;
    public const float ShopRadius = 5.6f;
    public static readonly Vector3[] Shops = { new Vector3(-28f, 0f, 25f), new Vector3(28f, 0f, -25f) };
    public static readonly Vector3[][] Trails = { Trail(1f), Trail(-1f) };

    static Vector3[] Trail(float turn)
    {
        Vector2[] points =
        {
            new Vector2(-28.5f, -17f), new Vector2(-29.5f, -10f), new Vector2(-28.3f, -4.5f), new Vector2(-28f, 0.3f),
            new Vector2(-27.6f, 5f), new Vector2(-26.2f, 11f), new Vector2(-27.2f, 17f), new Vector2(-28f, 25f),
            new Vector2(-21f, 26.6f), new Vector2(-15f, 25.2f), new Vector2(-10.2f, 25.6f),
        };
        return System.Array.ConvertAll(points, p => new Vector3(p.x, 0f, p.y) * turn);
    }

    // 线段 a-b 上离 point 最近的点
    static Vector3 OnSegment(Vector3 point, Vector3 a, Vector3 b)
    {
        Vector3 along = b - a;
        point.y = 0f;
        return a + along * Mathf.Clamp01(Vector3.Dot(point - a, along) / along.sqrMagnitude);
    }

    // 离侧路的边还有多远，负数就是在路上
    public static float ToTrail(Vector3 point)
    {
        float best = float.MaxValue;
        foreach (Vector3[] trail in Trails)
            for (int i = 0; i + 1 < trail.Length; i++)
                best = Mathf.Min(best, Distance(point, OnSegment(point, trail[i], trail[i + 1])) - TrailHalf);
        foreach (Vector3 shop in Shops) best = Mathf.Min(best, Distance(point, shop) - ShopRadius);
        foreach (Vector3 bay in Bays) best = Mathf.Min(best, Distance(point, bay) - BayRadius);
        return Mathf.Min(best, ToBends(point));
    }

    // 离中路以外能走的地方（野怪空地、水路、横空地、侧路）还有多远，负数就是在里面
    public static float ToSides(Vector3 point)
    {
        float best = ToTrail(point);
        foreach (Vector3 camp in Camps) best = Mathf.Min(best, Distance(camp, point) - CampRadius);
        if (Mathf.Abs(point.x) > 10f && Mathf.Abs(point.x) < Camps[1].x)
            best = Mathf.Min(best, Mathf.Abs(point.z - RiverZ(point.x)) - PathHalf);

        // 左下的横空地和右上的是对称的，都换算到右上来算
        float side = point.x < 0f ? -1f : 1f;
        float along = point.x * side - WingEnd, across = Mathf.Abs(point.z - Lane[3].z * side) - WingHalf;
        float wing = along > 0f && across > 0f ? new Vector2(along, across).magnitude : Mathf.Max(along, across);
        return Mathf.Min(best, wing);
    }

    // 离所有能走的地方还有多远
    public static float OutsideBy(Vector3 point, Vector2 half)
    {
        float middle = Mathf.Max(Mathf.Abs(point.x) - half.x, Mathf.Abs(point.z) - half.y);
        return middle <= 0f ? middle : Mathf.Min(middle, ToSides(point));
    }

    public static float Distance(Vector3 a, Vector3 b)
    {
        return new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}
