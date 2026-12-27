using System;
using UnityEngine;

// 选人物界面上的一个技能：图标、名字、一句话介绍
[Serializable]
public class SkillNote
{
    public Sprite icon;
    public string title;
    public string words;
}

// 一个职业：数值、四个技能怎么放、长什么样。骑士、弓手、法师各写一份。
// Hero 只管走路、普攻、冷却这些大家都一样的事；谁来操作由 HeroMovement 和 BotHero 决定。
// 这样“会什么”和“谁在玩”分开，三个职业既能给玩家用，也能给电脑用
public abstract class SkillSet : MonoBehaviour
{
    [Header("选人物界面")]
    public string title;
    public string words;
    public Sprite picture;
    public Sprite badge;
    public Sprite face;
    public SkillNote passive;
    public SkillNote q;
    public SkillNote w;
    public SkillNote e;
    public SkillNote r;

    [Header("身体、移动和普攻")]
    public int health = 450;
    // 血条离地多高
    public float barHeight = 2.7f;
    public float speed = 6f;
    public float attackRange = 5f;
    public int attackDamage = 30;
    public float attackInterval = 0.9f;
    // 近战英雄用剑砍，远程英雄发射飞弹
    public bool melee;
    // 近战挥剑后过多久砍中，要和动画对上
    public float hitDelay = 0.25f;
    public float regenPerSecond = 2.5f;

    [Header("技能")]
    public float qCooldown = 6f;
    public float qRange = 11f;
    public int qDamage = 60;
    public float wCooldown = 10f;
    public float wRadius = 3.5f;
    public int wDamage = 45;
    public float eCooldown = 9f;
    public float eDistance = 5f;
    public float eSpeed = 30f;
    public int rUnlockLevel = 1;
    public float rCooldown = 45f;
    public float rRange = 30f;
    public int rDamage = 220;

    [Header("每升一级")]
    public int healthPerLevel = 40;
    public int damagePerLevel = 5;
    public int skillDamagePerLevel = 12;

    protected Hero owner;

    public void Begin(Hero hero) { owner = hero; }

    // ---------- 每个职业都要回答的 ----------

    // 流光和光翼的颜色
    public abstract Color Glow { get; }

    // 普攻打出去的那一下
    public abstract void Strike(Unit victim);

    // 放技能。返回 false 表示没放成，不进入冷却
    public abstract bool CastQ(Vector3 aim);
    public abstract bool CastW(Vector3 aim);
    public abstract bool CastE(Vector3 aim);
    public abstract bool CastR(Vector3 aim);

    // ---------- 需要时才改写的 ----------

    public virtual float SpeedFactor => 1f;
    public virtual bool CanAttack => true;
    public virtual float RegenRate => owner.regenPerSecond;
    // 挨打时减掉一部分，返回还剩多少
    public virtual int Soften(int amount) { return amount; }

    // ---------- 电脑用这个职业时怎么放技能 ----------

    public virtual void AgainstHero(Hero enemy, Vector3 aim, bool canKill)
    {
        if (owner.InRange(enemy, owner.wRadius)) owner.CastW(aim);
        if (enemy.health < owner.rDamage * 1.3f) owner.CastR(aim);
        owner.CastQ(aim);
    }

    public virtual void AgainstCrowd(Unit victim)
    {
        if (owner.InRange(victim, owner.wRadius)) owner.CastW(victim.transform.position);
    }

    public virtual void Escape(Hero chaser) { }

    // ---------- 技能常用的小工具 ----------

    // 某点周围的敌人都挨一下。技能打不动建筑，拆塔要靠普攻和小兵
    protected void HurtAround(Vector3 center, float radius, int damage, float slow = 0f, float seconds = 0f)
    {
        HurtWhere(unit => unit.FlatDistance(center) <= radius + unit.radius, damage, slow, seconds);
    }

    protected void HurtWhere(Func<Unit, bool> inside, int damage, float slow = 0f, float seconds = 0f)
    {
        // 从后往前数，因为单位死亡时可能会离开这个列表
        for (int i = Unit.All.Count - 1; i >= 0; i--)
        {
            Unit unit = Unit.All[i];
            if (unit.IsStructure || !owner.IsAttackable(unit) || !inside(unit)) continue;

            if (slow > 0f) unit.Chill(slow, seconds);
            unit.TakeDamage(damage, owner);
        }
    }
}
