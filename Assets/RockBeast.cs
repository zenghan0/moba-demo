using System.Collections;
using UnityEngine;

// 水晶守护灵：一头钻地的岩甲兽。打法从守护者继承，只改两件事——
// 怎么换地方（钻地）、用什么打（脚下冒出的岩刺）
public class RockBeast : Guardian
{
    public RockSpikes spikes;

    [Header("突袭：有人打被保护的飞龙，就钻到他脚下")]
    public float ambushCooldown = 7f;
    public float ambushDelay = 0.6f;
    public float ambushDamage = 2.5f;

    private const float DigTime = 1.2f;
    private float nextAmbush;
    private float nextStir;
    private static readonly Color Dirt = new Color(0.45f, 0.36f, 0.26f);

    protected override void Awake()
    {
        // 岩刺从敌人脚下冒，不跟着身体走
        spikes.transform.SetParent(null, true);
        base.Awake();
    }

    protected override void Update()
    {
        base.Update();
        // 睡觉时露出一点背甲，隔几秒翻个身，抖落几块碎石
        bool dozing = !IsAwake && !IsDead && !IsMoving;
        ((BeastBody)body).Dozing = dozing;
        if (!dozing || Time.time < nextStir) return;
        if (nextStir > 0f)
        {
            ((BeastBody)body).Stir();
            Effects.Burst(transform.position + Vector3.up * 0.5f, Dirt, 14, 3.5f, 0.3f, 0.8f);
        }
        nextStir = Time.time + Random.Range(4f, 7f);
    }

    public void Ambush(Unit prey)
    {
        if (!IsReady || Time.time < nextAmbush || !(prey is Hero) || TooFarFromHome(prey.transform.position)) return;
        nextAmbush = Time.time + ambushCooldown;
        Rush(AmbushSteps(prey));
    }

    // 钻下去 → 那人脚下裂开（这时走开就能躲） → 从地里撞出来
    IEnumerator AmbushSteps(Unit prey)
    {
        body.SetAwake(false);
        Dust();
        yield return new WaitForSeconds(0.8f);

        Vector3 place = prey.transform.position;
        spikes.Crack(place, ambushDelay);
        yield return new WaitForSeconds(ambushDelay);

        Vector3 aside = transform.position - place;
        aside.y = 0f;
        transform.position = new Vector3(place.x, transform.position.y, place.z) + aside.normalized * 1.8f;
        if (aside != Vector3.zero) transform.rotation = Quaternion.LookRotation(-aside);
        body.SetAwake(true);
        Dust();
        ShowHit(place);
        HurtAround(place, fireRadius, Mathf.RoundToInt(attackDamage * ambushDamage));
        Chase(prey);
        yield return new WaitForSeconds(0.5f);
    }

    // 钻下去，到了新地方再钻出来
    protected override IEnumerator Relocate(Vector3 place)
    {
        body.SetAwake(false);
        Dust();
        yield return new WaitForSeconds(DigTime);
        place.y = transform.position.y;
        transform.position = place;
        yield return new WaitForSeconds(0.4f);
    }

    protected override void Arrive()
    {
        base.Arrive();
        Dust();
    }

    void Dust() { Effects.Burst(transform.position + Vector3.up * 0.4f, Dirt, 50, 7f, 0.5f, 0.9f); }

    protected override void ShowWarning(Vector3 place) { spikes.Crack(place, hitDelay); }

    protected override void ShowHit(Vector3 place)
    {
        Effects.Burst(place + Vector3.up * 0.3f, BarColor, 24, 6f, 0.3f, 0.5f);
        Effects.Burst(place + Vector3.up * 0.2f, Dirt, 16, 5f, 0.35f, 0.6f);
    }

    void OnDestroy()
    {
        if (spikes != null) Destroy(spikes.gameObject);
    }
}
