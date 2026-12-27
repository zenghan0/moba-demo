using UnityEngine;

// 疾跑：每个英雄身上都有一个。条件是买了流光符、又脱战了几秒；或者刚在基地复活。
// 一动手、放技能或者挨打就停。这里只管“能不能跑”，好看的部分在 LightWings 里
public class Sprint : MonoBehaviour
{
    public float bonus = 0.4f;
    // 多久没动手、没挨打才算脱战
    public float calmTime = 3f;

    // 买了流光符，死了也不会掉
    public bool Owned { get; set; }
    public bool IsRunning { get; private set; }
    public float Boost => IsRunning ? 1f + bonus : 1f;

    private Hero owner;
    private LightWings wings;
    private float freeUntil;
    // 复活送的疾跑，等他迈出第一步才开始计时
    private float freeTime;
    private float lastFight = -99f;
    private float lastWait;
    private float lastMoved = -99f;
    private Vector3 before;

    void Awake()
    {
        owner = GetComponent<Hero>();
        before = transform.position;
        NewWings();
    }

    // 每个职业的光翼颜色不同，换了职业要重做
    public void NewWings()
    {
        if (wings != null) Destroy(wings.gameObject);
        wings = LightWings.Create(owner);
    }

    // 复活时送的几秒。站着不动不会浪费掉
    public void Give(float seconds) { freeTime = seconds; }

    void Update()
    {
        Watch();
        bool moving = Time.time - lastMoved < 0.12f;
        if (freeTime > 0f && moving)
        {
            freeUntil = Time.time + freeTime;
            freeTime = 0f;
        }

        bool calm = Time.time - lastFight > calmTime, free = Time.time < freeUntil;
        IsRunning = !owner.IsDead && (free || Owned && calm) && moving;
        // 刚复活还没动，光翼就先张开，提醒玩家可以疾跑。藏起来的时候不能被光翼出卖
        wings.Show(!owner.IsDead && (IsRunning || freeTime > 0f) && !owner.OutOfSight && !owner.Has(BuffKind.Shadow));
    }

    // 看看这一帧有没有打架、有没有在走
    void Watch()
    {
        // 冷却时间突然变长，说明刚放了技能
        float wait = owner.QReadyIn + owner.WReadyIn + owner.EReadyIn + owner.RReadyIn;
        if (wait > lastWait + 0.1f) Fought();
        lastWait = wait;
        if (Mathf.Max(owner.LastHurtTime, owner.LastHitTime) > Time.time - 0.1f) Fought();

        // 一帧走得太远是传送，不算走
        float step = Ground.Distance(transform.position, before);
        if (step > 0.001f && step < 2f) lastMoved = Time.time;
        before = transform.position;
    }

    void Fought()
    {
        lastFight = Time.time;
        freeUntil = freeTime = 0f;
    }
}
