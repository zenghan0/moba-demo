using System.Collections;
using UnityEngine;

// 法师：普攻一般，技能范围大、能减速。被动：放完技能，下一次普攻更疼
public class MageSkills : SkillSet
{
    [Header("被动：放完技能，下一次普攻更疼")]
    public float echoBonus = 0.7f;
    public float echoTime = 5f;

    [Header("Q 火球：命中后炸开多大")]
    public float qSplash = 2.2f;

    [Header("W 冰环：减速")]
    public float wSlow = 0.45f;
    public float wSlowTime = 2f;

    [Header("E 扇形能量波：伤害、多宽、多远、减速")]
    public int eDamage = 40;
    public float eAngle = 80f;
    public float eRange = 6.5f;
    public float eSlow = 0.4f;
    public float eSlowTime = 1.5f;

    [Header("R 陨石：砸多大、多久落地")]
    public float rRadius = 3.6f;
    public float rDelay = 0.9f;
    public GameObject rock;
    public Material rockSkin;

    private static readonly Color Arcane = new Color(0.5f, 0.42f, 1f);
    private static readonly Color Flame = new Color(1f, 0.36f, 0.08f);
    private static readonly Color Ice = new Color(0.5f, 0.85f, 1f);

    private float echoUntil;
    private ParticleSystem echoDust;

    public override Color Glow => Arcane;

    // ---------- 普攻和被动 ----------

    public override void Strike(Unit victim)
    {
        bool echo = Time.time < echoUntil;
        echoUntil = 0f;
        int damage = echo ? Mathf.RoundToInt(owner.attackDamage * (1f + echoBonus)) : owner.attackDamage;
        Projectile.LaunchAt(owner, victim, damage, echo ? Arcane : owner.BarColor, echo ? 18f : 14f);
        if (echo) Effects.Flash(owner.Center, Arcane, 2.5f, 0.2f);
    }

    void Echo()
    {
        echoUntil = Time.time + echoTime;
        if (echoDust == null) StartCoroutine(GlowWhileEchoing());
    }

    IEnumerator GlowWhileEchoing()
    {
        echoDust = Effects.AddSparkles(owner.transform, Arcane, 35f, 0.3f);
        while (Time.time < echoUntil && !owner.IsDead) yield return null;
        Effects.Release(echoDust);
        echoDust = null;
    }

    // ---------- Q 火球 ----------

    public override bool CastQ(Vector3 aim)
    {
        owner.PlayAction("Attack");
        Vector3 direction = owner.TurnTo(aim);
        Projectile.LaunchStraight(owner, direction, owner.qRange, owner.qDamage, Flame, 0.7f, 18f).Splash(qSplash);
        Echo();
        return true;
    }

    // ---------- W 冰环 ----------

    public override bool CastW(Vector3 aim)
    {
        owner.PlayAction("Shoot");
        Vector3 center = owner.transform.position;
        Effects.Shockwave(center, Ice, owner.wRadius, 0.7f);
        Effects.Burst(owner.Center, Ice, 50, 8f, 0.35f, 0.6f);
        StartCoroutine(IceSpikes(center, owner.wRadius));
        HurtAround(center, owner.wRadius, owner.wDamage, wSlow, wSlowTime);
        Echo();
        return true;
    }

    // 一圈冰刺从地里冒出来，再缩回去
    IEnumerator IceSpikes(Vector3 center, float radius)
    {
        const int count = 14;
        const float life = 0.8f;
        GameObject ring = new GameObject("IceSpikes");
        ring.transform.position = center;
        for (int i = 0; i < count; i++)
        {
            GameObject spike = new GameObject("Spike", typeof(MeshFilter), typeof(MeshRenderer));
            spike.GetComponent<MeshFilter>().sharedMesh = SpikeMesh();
            Quaternion turn = Quaternion.Euler(0f, i * 360f / count, 0f);
            spike.transform.SetParent(ring.transform, false);
            spike.transform.localPosition = turn * Vector3.forward * radius * 0.85f;
            // 尖端朝外斜着
            spike.transform.localRotation = turn * Quaternion.Euler(25f, 0f, 0f);
            Effects.MakeGlow(spike.GetComponent<Renderer>(), Ice * 0.4f);
        }

        for (float t = 0f; t < life; t += Time.deltaTime)
        {
            // 很快冒出来，慢慢缩回去
            float height = t < 0.12f ? t / 0.12f : 1f - Mathf.InverseLerp(0.45f, life, t);
            foreach (Transform spike in ring.transform)
                spike.localScale = new Vector3(0.55f, 1.7f * height + 0.01f, 0.55f);
            yield return null;
        }
        Destroy(ring);
    }

    private static Mesh spikeMesh;

    // 六棱的尖刺，每一面深浅不同，看起来才有棱角
    static Mesh SpikeMesh()
    {
        if (spikeMesh != null) return spikeMesh;

        const int sides = 6;
        Vector3[] points = new Vector3[sides * 3];
        Color[] colors = new Color[sides * 3];
        int[] corners = new int[sides * 3];
        for (int i = 0; i < sides; i++)
        {
            for (int k = 0; k < 2; k++)
                points[i * 3 + k] = Quaternion.Euler(0f, (i + k) * 360f / sides, 0f) * Vector3.forward * 0.5f;
            points[i * 3 + 2] = Vector3.up;
            float shade = 0.35f + 0.65f * Mathf.Abs(Mathf.Cos(i * 1.3f));
            for (int k = 0; k < 3; k++)
            {
                colors[i * 3 + k] = new Color(1f, 1f, 1f, shade);
                corners[i * 3 + k] = i * 3 + k;
            }
        }

        spikeMesh = new Mesh { name = "Spike", vertices = points, colors = colors, triangles = corners };
        spikeMesh.RecalculateBounds();
        return spikeMesh;
    }

    // ---------- E 扇形能量波 ----------

    // 前面一片扇形受伤减速，自己被反推着后退一小段，脸仍然朝着敌人
    public override bool CastE(Vector3 aim)
    {
        owner.PlayAction("Attack");
        Vector3 direction = owner.TurnTo(aim), from = owner.transform.position;
        ConeWave.Create(from, direction, eAngle, eRange, Arcane);
        Effects.Burst(owner.Center + direction, Arcane, 30, 7f, 0.35f, 0.4f);
        HurtWhere(unit => InCone(unit, from, direction), eDamage + owner.Level * 8, eSlow, eSlowTime);
        owner.DashTo(-direction, owner.eDistance, owner.eSpeed, Arcane);
        Echo();
        return true;
    }

    // 够近，而且和正前方的夹角不超过一半
    bool InCone(Unit unit, Vector3 from, Vector3 direction)
    {
        Vector3 toward = unit.transform.position - from;
        toward.y = 0f;
        if (toward.magnitude > eRange + unit.radius) return false;
        // 贴在身上的一定算中
        return toward.magnitude < 1f || Vector3.Angle(direction, toward) <= eAngle / 2f;
    }

    // ---------- R 陨石 ----------

    public override bool CastR(Vector3 aim)
    {
        owner.PlayAction("Shoot");
        owner.TurnTo(aim);
        // 指得太远，就落在够得着的最远处
        Vector3 from = owner.transform.position, offset = aim - from;
        offset.y = 0f;
        Vector3 place = from + Vector3.ClampMagnitude(offset, owner.rRange);
        place.y = Ground.HeightAt(place);
        StartCoroutine(DropMeteor(place));
        Echo();
        return true;
    }

    IEnumerator DropMeteor(Vector3 place)
    {
        // 地上先亮一圈，对手有机会躲开
        GameObject mark = new GameObject("MeteorMark");
        mark.transform.position = place;
        Effects.AddRing(mark.transform, Flame * 0.35f, rRadius);

        GameObject meteor = new GameObject("Meteor");
        Transform stone = Instantiate(rock, meteor.transform).transform;
        stone.localScale = Vector3.one * 4.5f;
        foreach (Renderer part in stone.GetComponentsInChildren<Renderer>()) part.sharedMaterial = rockSkin;
        Effects.AddTrail(meteor, Flame, 2.6f, 0.4f);
        Effects.AddLight(meteor, Flame, 12f, 8f);
        ParticleSystem sparks = Effects.AddSparkles(meteor.transform, Flame, 120f, 0.6f);

        Vector3 high = place + new Vector3(-5f, 14f, 3f);
        for (float t = 0f; t < rDelay; t += Time.deltaTime)
        {
            // 越落越快
            meteor.transform.position = Vector3.Lerp(high, place, t * t / (rDelay * rDelay));
            stone.Rotate(200f * Time.deltaTime, 300f * Time.deltaTime, 0f);
            yield return null;
        }

        Effects.Release(sparks);
        Destroy(meteor);
        Destroy(mark);
        Effects.Shockwave(place, Flame, rRadius, 0.6f);
        Effects.Flash(place + Vector3.up, Flame, 9f, 0.35f);
        Effects.Burst(place + Vector3.up * 0.5f, Flame, 110, 12f, 0.6f, 0.9f);
        HurtAround(place, rRadius, owner.rDamage);
    }

    // ---------- 电脑 ----------

    public override void AgainstHero(Hero enemy, Vector3 aim, bool canKill)
    {
        base.AgainstHero(enemy, aim, canKill);
        // 贴得太近就推开
        if (owner.InRange(enemy, 3.5f)) owner.CastE(aim);
    }

    public override void Escape(Hero chaser)
    {
        // 往追兵那边放，自己正好被推向另一边
        owner.CastE(chaser.transform.position);
    }
}
