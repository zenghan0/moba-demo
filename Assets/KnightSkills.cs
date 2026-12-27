using System.Collections;
using UnityEngine;

// 骑士：血厚、贴身打。被动：一会儿没挨打，回血就变快
public class KnightSkills : SkillSet
{
    [Header("骑士 Q：跑得更快，下一刀更疼")]
    public float qSpeedBonus = 0.35f;
    public float qDuration = 3.5f;

    [Header("骑士 W：受到的伤害减少")]
    public float wReduction = 0.4f;
    public float wDuration = 3f;

    [Header("骑士 E：转圈")]
    public float spinDuration = 3f;
    public float spinInterval = 0.4f;
    public float spinRadius = 2.3f;
    public float spinDamageRatio = 0.35f;

    [Header("骑士 R：对方血越少越疼")]
    public float rMissingRatio = 0.35f;

    [Header("被动：没挨打时回血变快")]
    public float calmTime = 6f;
    public float calmRegenRatio = 0.02f;

    private static readonly Color Gold = new Color(1f, 0.75f, 0.2f);
    private static readonly Color Steel = new Color(0.4f, 0.75f, 1f);

    private float empoweredUntil;
    private float guardUntil;
    private bool spinning;

    private bool Empowered => Time.time < empoweredUntil;
    private bool Guarding => Time.time < guardUntil;

    // ---------- Q ----------

    public override Color Glow => Gold;
    public override float SpeedFactor => Empowered ? 1f + qSpeedBonus : 1f;

    public override bool CastQ(Vector3 aim)
    {
        empoweredUntil = Time.time + qDuration;

        Effects.Shockwave(transform.position, Gold, 1.6f);
        StartCoroutine(GlowWhileEmpowered());
        return true;
    }

    IEnumerator GlowWhileEmpowered()
    {
        ParticleSystem sparkles = Effects.AddSparkles(transform, Gold, 60f, 0.35f);
        while (Empowered && !owner.IsDead) yield return null;
        Effects.Release(sparkles);
    }

    // 剑砍中的一瞬间
    public override void Strike(Unit victim)
    {
        if (!Empowered)
        {
            Color spark = new Color(1f, 0.8f, 0.35f);
            Effects.Flash(victim.Center, spark, 1.6f, 0.15f);
            Effects.Burst(victim.Center, spark, 14, 6f, 0.25f, 0.35f);
            victim.TakeDamage(owner.attackDamage, owner);
            return;
        }

        // 强化只管一刀，砍完就用掉
        empoweredUntil = 0f;
        Effects.Flash(victim.Center, Gold, 3f, 0.25f);
        Effects.Burst(victim.Center, Gold, 40, 9f, 0.4f, 0.5f);
        victim.TakeDamage(owner.attackDamage + owner.qDamage, owner);
    }

    // ---------- W ----------

    public override bool CastW(Vector3 aim)
    {
        guardUntil = Time.time + wDuration;

        Effects.Flash(owner.Center, Steel, 4f, 0.3f);
        StartCoroutine(GlowWhileGuarding());
        return true;
    }

    IEnumerator GlowWhileGuarding()
    {
        while (Guarding && !owner.IsDead)
        {
            Effects.Shockwave(transform.position, Steel, 1.5f, 0.5f);
            yield return new WaitForSeconds(0.4f);
        }
    }

    public override int Soften(int amount)
    {
        return Guarding ? Mathf.CeilToInt(amount * (1f - wReduction)) : amount;
    }

    // ---------- E ----------

    // 转圈时可以走，但不能普攻
    public override bool CanAttack => !spinning;

    public override bool CastE(Vector3 aim)
    {
        if (spinning) return false;
        StartCoroutine(Spin());
        return true;
    }

    IEnumerator Spin()
    {
        spinning = true;
        Transform body = GetComponentInChildren<UnitAnimator>().transform;
        SwordTrail sword = GetComponentInChildren<SwordTrail>();
        if (sword != null) sword.Swing(spinDuration);

        GameObject ring = Effects.AddRing(owner.transform, Gold, spinRadius);
        GameObject wind = MakeWind();

        float endTime = Time.time + spinDuration;
        float nextHitTime = Time.time;

        while (Time.time < endTime && !owner.IsDead)
        {
            body.Rotate(0f, 900f * Time.deltaTime, 0f);
            wind.transform.position = transform.position;
            wind.transform.Rotate(0f, 900f * Time.deltaTime, 0f);

            if (Time.time >= nextHitTime)
            {
                nextHitTime += spinInterval;
                HitAround();
            }

            yield return null;
        }

        Destroy(ring);
        Destroy(wind, 0.3f);
        body.localRotation = Quaternion.identity;
        spinning = false;
    }

    // 三道剑风，绕着骑士在范围边缘转
    GameObject MakeWind()
    {
        GameObject wind = new GameObject("SpinWind");
        wind.transform.position = transform.position;

        for (int i = 0; i < 3; i++)
        {
            GameObject blade = new GameObject("Blade");
            blade.transform.SetParent(wind.transform, false);
            Vector3 outward = Quaternion.Euler(0f, 120f * i, 0f) * Vector3.forward;
            blade.transform.localPosition = outward * spinRadius * 0.85f + Vector3.up * 0.7f;
            Effects.AddTrail(blade, new Color(1f, 0.9f, 0.6f), 0.6f, 0.12f);
        }

        return wind;
    }

    void HitAround()
    {
        owner.PlayAction("Spin");
        Effects.Shockwave(transform.position, Gold, spinRadius, 0.35f);
        HurtAround(transform.position, spinRadius, Mathf.RoundToInt(owner.attackDamage * spinDamageRatio));
    }

    // ---------- R ----------

    public override bool CastR(Vector3 aim)
    {
        // 身边没有敌方英雄就不放，也不进入冷却
        Hero victim = owner.FindNearestEnemy<Hero>(owner.rRange);
        if (victim == null) return false;

        owner.PlayAction("Attack");
        StartCoroutine(DropSword(victim));
        return true;
    }

    // 一把巨剑从天上落到敌人头上
    IEnumerator DropSword(Hero victim)
    {
        const float size = 4f, fallHeight = 10f, fallTime = 0.45f;

        SwordTrail sword = GetComponentInChildren<SwordTrail>();
        GameObject giant = new GameObject("GiantSword");
        giant.AddComponent<MeshFilter>().sharedMesh = sword.GetComponent<MeshFilter>().sharedMesh;
        Effects.MakeGlow(giant.AddComponent<MeshRenderer>(), Gold);
        Effects.AddLight(giant, Gold, 9f, 6f);
        giant.transform.localScale = Vector3.one * size;
        giant.transform.rotation = Quaternion.Euler(180f, 0f, 0f);

        for (float t = 0f; t < fallTime; t += Time.deltaTime)
        {
            float height = sword.tip.y * size + fallHeight * (1f - t / fallTime);
            giant.transform.position = victim.transform.position + Vector3.up * height;
            yield return null;
        }

        Destroy(giant, 0.25f);
        if (owner.IsAttackable(victim)) Execute(victim);
    }

    void Execute(Hero victim)
    {
        Effects.Shockwave(victim.transform.position, Gold, 4f, 0.6f);
        Effects.Flash(victim.Center, Gold, 7f, 0.35f);
        Effects.Burst(victim.Center, Gold, 90, 12f, 0.5f, 0.8f);

        int missing = victim.MaxHealth - victim.health;
        victim.TakeDamage(owner.rDamage + Mathf.RoundToInt(missing * rMissingRatio), owner);
    }

    // ---------- 被动 ----------

    public override float RegenRate =>
        Time.time - owner.LastHurtTime > calmTime
            ? owner.regenPerSecond + owner.MaxHealth * calmRegenRatio
            : owner.regenPerSecond;

    // ---------- 电脑 ----------

    public override void AgainstHero(Hero enemy, Vector3 aim, bool canKill)
    {
        owner.CastQ(aim);
        if (owner.InRange(enemy, 3f) && owner.health < owner.MaxHealth * 0.7f) owner.CastW(aim);
        if (owner.InRange(enemy, spinRadius)) owner.CastE(aim);
        if (enemy.health < owner.rDamage * 1.3f) owner.CastR(aim);
    }

    public override void AgainstCrowd(Unit victim)
    {
        if (owner.InRange(victim, spinRadius)) owner.CastE(victim.transform.position);
    }

    // 跑得快一点，再少挨一点
    public override void Escape(Hero chaser)
    {
        owner.CastQ(owner.SpawnPoint);
        owner.CastW(owner.SpawnPoint);
    }
}
