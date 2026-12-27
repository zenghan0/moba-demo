using UnityEngine;

// 飞行道具。有 victim 时是追踪的普攻，没有时是沿直线飞、打中第一个敌人的技能
public class Projectile : MonoBehaviour
{
    private Unit attacker;
    private Unit victim;
    private Vector3 direction;
    private float remainingRange;
    private int damage;
    private float speed;
    private Color color;
    private float size;
    private float splash;
    private ParticleSystem sparkles;

    public static Projectile LaunchAt(Unit attacker, Unit victim, int damage, Color color, float speed = 14f)
    {
        Projectile p = Create(attacker, damage, color, 0.4f, speed);
        p.victim = victim;
        return p;
    }

    public static Projectile LaunchStraight(
        Unit attacker, Vector3 direction, float range, int damage, Color color, float size = 0.8f, float speed = 22f)
    {
        Projectile p = Create(attacker, damage, color, size, speed);
        p.direction = direction;
        p.remainingRange = range;
        return p;
    }

    // 命中后炸开，周围的敌人也受伤
    public void Splash(float radius) { splash = radius; }

    // 拉长成一支箭，飞的时候箭头朝前
    public void AsArrow(float scale = 1f)
    {
        transform.localScale = new Vector3(0.38f, 0.38f, 1.9f) * (size * scale);
        PointForward();
    }

    void PointForward()
    {
        Vector3 toward = direction != Vector3.zero ? direction : victim.Center - transform.position;
        if (toward.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(toward);
    }

    static Projectile Create(Unit attacker, int damage, Color color, float size, float speed)
    {
        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "Projectile";
        orb.transform.localScale = Vector3.one * size;
        orb.transform.position = attacker.transform.position + Vector3.up * attacker.shootHeight;
        Destroy(orb.GetComponent<Collider>());

        Renderer renderer = orb.GetComponent<Renderer>();
        Effects.MakeGlow(renderer, color);
        Effects.AddTrail(orb, color, size, 0.25f);

        Projectile p = orb.AddComponent<Projectile>();
        p.attacker = attacker;
        p.damage = damage;
        p.speed = speed;
        p.color = color;
        p.size = size;

        // 技能飞弹比普攻大，多加一层光点和灯光
        if (size > 0.5f)
        {
            p.sparkles = Effects.AddSparkles(orb.transform, color, 90f * size, size * 0.7f);
            Effects.AddLight(orb, color, 5f * size, 6f);
        }

        return p;
    }

    void Update()
    {
        float step = speed * Time.deltaTime;

        if (direction != Vector3.zero)
            FlyStraight(step);
        else
            Chase(step);
    }

    void Chase(float step)
    {
        if (!Unit.IsValidTarget(victim))
        {
            Destroy(gameObject);
            return;
        }

        transform.position = Vector3.MoveTowards(
            transform.position, victim.Center, step
        );
        PointForward();

        if (Vector3.Distance(transform.position, victim.Center) <= 0.15f)
            Hit(victim);
    }

    void FlyStraight(float step)
    {
        // 贴着地面高低飞，过拱桥时不会钻进石头里
        Vector3 next = transform.position + direction * step;
        next.y = attacker.shootHeight + Ground.HeightAt(next);
        transform.position = next;
        remainingRange -= step;

        foreach (Unit unit in Unit.All)
        {
            // 技能从建筑旁边飞过去，拆塔要靠普攻和小兵
            if (!attacker.IsFoe(unit) || !unit.CanBeTargeted || unit.IsStructure) continue;
            if (unit.FlatDistance(transform.position) > unit.radius + size * 0.6f) continue;

            Hit(unit);
            return;
        }

        if (remainingRange <= 0f)
            Destroy(gameObject);
    }

    void Hit(Unit unit)
    {
        Explode();
        unit.TakeDamage(damage, attacker);
        if (splash > 0f) HurtNear(unit);
        Destroy(gameObject);
    }

    // 被火球溅到的，受六成伤害
    void HurtNear(Unit hit)
    {
        Effects.Shockwave(transform.position, color, splash, 0.4f);
        for (int i = Unit.All.Count - 1; i >= 0; i--)
        {
            Unit unit = Unit.All[i];
            if (unit == hit || unit.IsStructure || !attacker.IsFoe(unit) || !unit.CanBeTargeted) continue;
            if (unit.FlatDistance(transform.position) <= splash + unit.radius) unit.TakeDamage(Mathf.RoundToInt(damage * 0.6f), attacker);
        }
    }

    // 命中效果：飞弹越大，炸得越厉害
    void Explode()
    {
        Vector3 point = transform.position;
        Effects.Flash(point, color, size * 4f);
        Effects.Burst(point, color, Mathf.RoundToInt(30 * size), 4f + 4f * size, 0.2f + 0.2f * size);

        if (size > 0.5f)
            Effects.Shockwave(point, color, size * 2f);
    }

    void OnDestroy()
    {
        Effects.Release(sparkles);
        Destroy(GetComponent<Renderer>().material);
    }
}
