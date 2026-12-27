using UnityEngine;

// 弓手：站得远、打得快，身子脆。被动：每第三箭更疼
public class ArcherSkills : SkillSet
{
    [Header("被动：每第三箭更疼")]
    public float thirdBonus = 0.5f;

    [Header("W：减速")]
    public float wSlow = 0.3f;
    public float wSlowTime = 1.5f;

    private static readonly Color Leaf = new Color(0.4f, 1f, 0.5f);
    private static readonly Color Violet = new Color(0.7f, 0.4f, 1f);
    private static readonly Color Fire = new Color(1f, 0.45f, 0.1f);
    private static readonly Color Wind = new Color(0.3f, 0.9f, 1f);
    private static readonly Color Gold = new Color(1f, 0.75f, 0.2f);

    private int shots;

    public override Color Glow => Leaf;

    public override void Strike(Unit victim)
    {
        shots++;
        bool third = shots % 3 == 0;
        int damage = third ? Mathf.RoundToInt(owner.attackDamage * (1f + thirdBonus)) : owner.attackDamage;
        Projectile arrow = Projectile.LaunchAt(owner, victim, damage, third ? Gold : owner.BarColor, third ? 20f : 16f);
        arrow.AsArrow(third ? 1.5f : 1f);
    }

    // 向前射出一支重箭
    public override bool CastQ(Vector3 aim)
    {
        owner.PlayAction("Shoot");
        Vector3 direction = owner.TurnTo(aim);
        Projectile.LaunchStraight(owner, direction, owner.qRange, owner.qDamage, Violet).AsArrow();
        return true;
    }

    // 身边炸开一圈，敌人受伤并减速，方便拉开距离
    public override bool CastW(Vector3 aim)
    {
        owner.PlayAction("Spin");
        Effects.Shockwave(owner.transform.position, Fire, owner.wRadius, 0.5f);
        Effects.Flash(owner.Center, Fire, 5f, 0.3f);
        Effects.Burst(owner.Center, Fire, 70, 10f, 0.5f, 0.6f);
        HurtAround(owner.transform.position, owner.wRadius, owner.wDamage, wSlow, wSlowTime);
        return true;
    }

    // 朝鼠标方向冲出一段
    public override bool CastE(Vector3 aim)
    {
        owner.DashTo(owner.TurnTo(aim), owner.eDistance, owner.eSpeed, Wind);
        return true;
    }

    // 飞过半张地图的巨箭
    public override bool CastR(Vector3 aim)
    {
        owner.PlayAction("Shoot");
        Vector3 direction = owner.TurnTo(aim);
        Effects.Shockwave(owner.transform.position, Gold, 2.5f, 0.5f);
        Effects.Burst(owner.Center, Gold, 40, 7f, 0.4f);
        Projectile.LaunchStraight(owner, direction, owner.rRange, owner.rDamage, Gold, 2f, 28f).AsArrow();
        return true;
    }

    // ---------- 电脑 ----------

    public override void AgainstHero(Hero enemy, Vector3 aim, bool canKill)
    {
        base.AgainstHero(enemy, aim, canKill);
        if (canKill && !owner.InRange(enemy, owner.attackRange)) owner.CastE(aim);
    }

    public override void Escape(Hero chaser)
    {
        if (owner.FlatDistance(owner.SpawnPoint) > owner.eDistance) owner.CastE(owner.SpawnPoint);
    }
}
