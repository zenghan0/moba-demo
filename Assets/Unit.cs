using System.Collections.Generic;
using UnityEngine;

// 所有能挨打的东西（英雄、小兵、防御塔、基地）的共同部分：阵营、血量、受击、移动避让
public abstract class Unit : MonoBehaviour
{
    public static readonly List<Unit> All = new List<Unit>();

    // 地图可走范围（以原点为中心的一半长宽），由 GameManager 设置
    public static Vector2 mapHalfSize = new Vector2(14f, 34f);

    public bool isEnemy;
    public int health = 100;
    public float radius = 0.5f;
    public float barHeight = 1.5f;
    public float barWidth = 60f;
    public int expReward = 0;
    // 越难打的给得越多，所以直接按经验算，不用每种单位再填一个数
    public int GoldReward => Mathf.RoundToInt(expReward * 1.2f);
    // 飞弹从离地多高的地方射出
    public float shootHeight = 0.5f;

    public int MaxHealth { get; protected set; }
    public bool IsDead => health <= 0;
    public virtual bool CanBeTargeted => !IsDead;
    // 建筑：不会动、挡路、不怕灼烧
    public virtual bool IsStructure => false;
    // 中立单位（野怪）不属于任何一边
    public virtual bool IsNeutral => false;
    // 身体中间的位置，飞弹和火花都瞄准这里
    public Vector3 Center => transform.position + Vector3.up * barHeight * 0.4f;

    private Renderer[] renderers;
    // 有些部件本来就发光（比如水晶），闪完要变回原来的亮度
    private Color[] ownGlow;
    protected float footHeight { get; private set; }
    protected UnitAnimator Body { get; private set; }
    private float flashTimer;

    protected virtual void Awake()
    {
        MaxHealth = health;
        footHeight = transform.position.y - Ground.HeightAt(transform.position);
        FindBody();
        UnitBar.Create(this);
    }

    // 记下身体有哪些部件，挨打时要让它们闪白。换了身体要重新记一遍
    protected void FindBody()
    {
        Body = GetComponentInChildren<UnitAnimator>();
        renderers = GetComponentsInChildren<Renderer>();
        ownGlow = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            Material skin = renderers[i].material;
            if (skin.IsKeywordEnabled("_EMISSION")) ownGlow[i] = skin.GetColor("_EmissionColor");
            skin.EnableKeyword("_EMISSION");
        }
    }

    protected virtual void OnEnable() { All.Add(this); }
    protected virtual void OnDisable() { All.Remove(this); }

    protected virtual void Update()
    {
        Burn();

        if (flashTimer <= 0f) return;

        flashTimer -= Time.deltaTime;
        if (flashTimer <= 0f)
            Glow(Color.black);
    }

    // 让整个身体发光，黑色就是回到原来的样子
    void Glow(Color color)
    {
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].material.SetColor("_EmissionColor", ownGlow[i] + color);
    }

    // 有动画的单位播放动作，没有动画的（塔、基地）什么都不做
    public void PlayAction(string state)
    {
        if (Body != null) Body.Play(state);
    }

    // ---------- 视野 ----------

    // 对方看不看得见自己。一般单位总能被看见，英雄躲进草丛时除外
    public virtual bool IsHiddenFrom(Unit viewer)
    {
        return false;
    }

    // ---------- 战斗 ----------

    // 能不能互相打：一方是中立就能打，否则看阵营是否不同
    public bool IsFoe(Unit other)
    {
        return IsNeutral != other.IsNeutral || isEnemy != other.isEnemy;
    }

    public static bool IsValidTarget(Unit unit)
    {
        return unit != null && unit.CanBeTargeted;
    }

    public virtual void TakeDamage(int amount, Unit attacker = null)
    {
        if (!CanBeTargeted) return;

        if (attacker is Hero striker)
        {
            // 动手打人会暴露自己，躲在草丛里也没用
            striker.Reveal(1.5f);
            if (striker.Has(BuffKind.Violet) && !IsStructure) Ignite(striker);
        }

        // 在塔下打对方英雄，会被塔盯上
        if (this is Hero && attacker is Hero)
            foreach (Unit unit in All)
                if (unit is TowerHealth tower && tower.isEnemy == isEnemy)
                    tower.Defend(attacker);

        LoseHealth(amount, attacker);
    }

    // 真正扣血的地方。灼烧直接走这里，所以不会再点燃一次
    protected virtual void LoseHealth(int amount, Unit attacker)
    {
        health = Mathf.Max(0, health - amount);

        Glow(new Color(0.55f, 0.55f, 0.55f));
        flashTimer = 0.1f;

        if (health == 0)
        {
            // 佣兵打倒的，算雇主的
            Unit killer = attacker is Mercenary helper ? helper.Owner : attacker;
            foreach (Unit unit in All)
                // 野怪的经验只给击杀的人，其他单位在附近也能分到
                if (unit is Hero hero && IsFoe(hero) && (!IsNeutral || killer == hero))
                    hero.OnEnemyDied(this, killer == hero);

            Effects.Burst(Center, BarColor, 15 + (int)(radius * 25f), 6f, radius * 0.7f, 0.7f);
            Die();
        }
    }

    public void Heal(int amount) { if (!IsDead) health = Mathf.Min(MaxHealth, health + amount); }

    // ---------- 灼烧 ----------

    private const int BurnTicks = 3;
    private Hero burner;
    private int burnTicksLeft;
    private float nextBurnTime;
    private ParticleSystem flames;

    // 已经在烧时，只把剩余次数加满，不打乱正在走的节奏
    void Ignite(Hero by)
    {
        if (burnTicksLeft == 0)
        {
            nextBurnTime = Time.time + 1f;
            flames = Effects.AddSparkles(transform, Hero.BuffColor(BuffKind.Violet), 45f, 0.4f);
        }
        burner = by;
        burnTicksLeft = BurnTicks;
    }

    void Burn()
    {
        if (burnTicksLeft == 0 || Time.time < nextBurnTime) return;

        nextBurnTime += 1f;
        burnTicksLeft--;
        if (CanBeTargeted) LoseHealth(burner.BurnDamage, burner);

        if (burnTicksLeft == 0 || IsDead)
        {
            burnTicksLeft = 0;
            Effects.Release(flames);
        }
    }

    protected virtual void Die()
    {
        Destroy(gameObject);
    }

    public float FlatDistance(Vector3 point)
    {
        return new Vector2(
            transform.position.x - point.x,
            transform.position.z - point.z
        ).magnitude;
    }

    // 攻击距离算到对方身体边缘，这样大体积的塔和基地也能正常打到
    public bool InRange(Unit other, float range)
    {
        return FlatDistance(other.transform.position) <= range + other.radius;
    }

    // 找射程内最近的 T 类敌人
    public T FindNearestEnemy<T>(float range) where T : Unit
    {
        T best = null;
        float bestDistance = float.MaxValue;

        foreach (Unit unit in All)
        {
            if (!(unit is T candidate) || !IsFoe(unit)) continue;
            if (!unit.CanBeTargeted || !InRange(unit, range)) continue;
            if (unit.IsHiddenFrom(this)) continue;

            float distance = FlatDistance(unit.transform.position);
            if (distance < bestDistance)
            {
                best = candidate;
                bestDistance = distance;
            }
        }

        return best;
    }

    // ---------- 移动 ----------

    private float chill;
    private float chilledUntil;

    // 现在能跑出原来速度的几成
    public float Pace => Time.time < chilledUntil ? 1f - chill : 1f;

    public void Chill(float slow, float seconds)
    {
        // 两座塔一起减速时不叠加，只算更强的那个
        if (Time.time < chilledUntil && slow < chill) return;
        chill = slow;
        chilledUntil = Time.time + seconds;
    }

    protected void MoveTowards(Vector3 destination, float speed)
    {
        Vector3 position = transform.position;
        destination = Route.NextStop(position, destination, mapHalfSize);
        destination.y = position.y;

        Vector3 direction = destination - position;
        if (direction.sqrMagnitude < 0.0001f) return;

        float step = speed * Pace * Time.deltaTime;
        Vector3 next = Vector3.MoveTowards(position, destination, step);
        transform.position = KeepOutOfStructures(next, direction.normalized, step);
        transform.rotation = Quaternion.LookRotation(direction);
    }

    // 撞到塔或基地时沿着边缘滑过去；slideStep 为 0 时只把位置推到外面
    protected Vector3 KeepOutOfStructures(Vector3 position, Vector3 direction, float slideStep)
    {
        foreach (Unit unit in All)
        {
            if (unit == this || !unit.IsStructure) continue;

            Vector3 center = unit.transform.position;
            center.y = position.y;
            Vector3 normal = position - center;
            float minimum = radius + unit.radius;
            if (normal.magnitude >= minimum) continue;

            normal = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.back;
            Vector3 tangent = Vector3.Cross(Vector3.up, normal);
            if (Vector3.Dot(tangent, direction) < 0f) tangent = -tangent;

            position = center + normal * minimum + tangent * slideStep;
        }

        // 边界和高低都问 Ground：上桥、上石台时脚跟着抬高
        position = Ground.KeepInside(position, mapHalfSize);
        position.y = footHeight + Ground.HeightAt(position);
        return position;
    }

    // ---------- 血条 ----------

    public virtual bool ShowBar => !IsDead;

    // 血条外面那圈细边
    public virtual Color BorderColor => new Color(0f, 0f, 0f, 0.85f);

    // 血条的颜色；血条本身在 UnitBar 里
    public virtual Color BarColor =>
        isEnemy ? new Color(0.9f, 0.25f, 0.2f) : new Color(0.25f, 0.6f, 1f);
}
