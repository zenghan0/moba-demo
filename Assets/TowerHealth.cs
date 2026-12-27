using System.Collections;
using UnityEngine;

// 防御塔：有血量，会自动攻击射程内的敌人，先打小兵，再打佣兵，最后才打英雄。
// 激光先细细地连着目标，每隔一秒变粗打一下
public class TowerHealth : Unit
{
    public float attackRange = 8f;
    public int attackDamage = 40;
    public float attackInterval = 1f;
    public LineRenderer rangeRing;
    // 从变粗到打中差多久
    public float hitDelay = 0.3f;
    // 激光从塔顶的水晶发出
    public Transform muzzle;

    private LaserBeam beam;
    private TowerBody body;

    private Unit target;
    private float nextAttackTime;

    public override bool IsStructure => true;

    // 原来的 SampleScene 里没有保存塔的阵营，这里默认是敌方塔
    public TowerHealth()
    {
        isEnemy = true;
    }

    protected override void Awake()
    {
        base.Awake();
        body = GetComponentInChildren<TowerBody>();
    }

    protected override void Update()
    {
        base.Update();

        if (!IsValidTarget(target) || !InRange(target, attackRange) || target.IsHiddenFrom(this))
        {
            target = FindNearestEnemy<MinionAI>(attackRange);
            if (target == null) target = FindNearestEnemy<Mercenary>(attackRange);
            if (target == null) target = FindNearestEnemy<Hero>(attackRange);
        }

        if (target != null && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackInterval;
            StartCoroutine(Shoot(target));
        }

        UpdateBeam();

        UpdateRangeRing();
    }

    // 瞄准时细细的一道光连着目标，让人知道塔盯上谁了
    void UpdateBeam()
    {
        if (muzzle == null) return;
        if (beam == null) beam = LaserBeam.Create(BarColor);

        float charge = 0f;
        if (target != null)
        {
            // 离下一次打中越近越亮
            float wait = (nextAttackTime + hitDelay - Time.time) % attackInterval;
            charge = 1f - wait / attackInterval;
            beam.Show(muzzle.position, target.Center, charge);
        }
        else beam.Hide();
        if (body != null) body.Charge = charge;
    }

    IEnumerator Shoot(Unit victim)
    {
        yield return new WaitForSeconds(hitDelay);
        if (!IsValidTarget(victim)) yield break;

        if (beam != null) beam.Fire();
        if (muzzle != null) Effects.Flash(muzzle.position, BarColor, 2.4f);
        Effects.Flash(victim.Center, BarColor, 1.8f);
        Effects.Burst(victim.Center, BarColor, 14, 5f, 0.25f, 0.4f);
        victim.TakeDamage(attackDamage, this);
    }

    void OnDestroy()
    {
        if (beam != null) Destroy(beam.gameObject);
    }

    // 己方英雄被 attacker 攻击时，如果对方在射程内就优先打它
    public void Defend(Unit attacker)
    {
        if (IsValidTarget(attacker) && InRange(attacker, attackRange))
            target = attacker;
    }

    // 英雄靠近敌方塔时显示射程圈，被塔盯上时变红
    void UpdateRangeRing()
    {
        if (rangeRing == null) return;

        HeroMovement hero = HeroMovement.Instance;
        rangeRing.enabled = hero != null && !hero.IsDead
            && hero.isEnemy != isEnemy && InRange(hero, attackRange + 4f);

        Color color = target == hero ? Color.red : new Color(1f, 0.85f, 0.3f);
        rangeRing.startColor = color;
        rangeRing.endColor = color;
    }
}
