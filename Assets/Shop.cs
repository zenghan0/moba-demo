using System.Collections.Generic;
using UnityEngine;

// 商店：卖什么、谁能买、站在哪里能买。想加新商品，只要在表里加一行。
// 基地商店卖常规装备，买了一直有效；神秘商店卖别处买不到的东西
public class Shop : MonoBehaviour
{
    public static readonly ShopItem[] BaseItems =
    {
        new ShopItem("磨刀石", "攻击 +8", "ItemBlade", 250, 3, hero => hero.Strengthen(0, 8, 0f)),
        new ShopItem("厚铁甲", "最大生命 +120", "ItemArmor", 250, 3, hero => hero.Strengthen(120, 0, 0f)),
        new ShopItem("守卫盾", "受到伤害 -8%", "ItemShield", 250, 2, hero => hero.Harden(0.08f)),
        new ShopItem("急速沙漏", "技能冷却 -10%", "ItemHourglass", 250, 2, hero => hero.Hasten(0.1f)),
        new ShopItem("疾风靴", "移速 +0.6", "ItemBoots", 200, 1, hero => hero.Strengthen(0, 0, 0.6f)),
    };

    public static readonly ShopItem[] MysteryItems =
    {
        Hire("重甲佣兵", "替你挡 25% 伤害", "MercHeavy", 300, Trade.Heavy),
        Hire("弓手佣兵", "远程输出", "MercArcher", 300, Trade.Archer),
        Hire("治疗佣兵", "每 4 秒治疗伤得最重的人", "MercHealer", 350, Trade.Healer),
        new ShopItem("生命圣杯", "血低于 40% 时自动回复 25%", "ItemGrail", 400, 1, hero => hero.gameObject.AddComponent<Grail>()),
        new ShopItem("流光符", "脱战 3 秒后自动疾跑 +40%", "ItemStream", 350, 1, hero => hero.Sprint.Owned = true),
        new ShopItem("岩灵护符", "60 秒内受到伤害 -20%", "ItemCharm", 150, 99, hero => hero.GainBuff(BuffKind.Amber, 60f)),
        new ShopItem("隐身药水", "隐身 10 秒，动手就现形", "ItemPotion", 120, 99, hero => hero.GainBuff(BuffKind.Shadow, 10f)),
    };

    public static ShopItem[] ItemsOf(bool mystery) { return mystery ? MysteryItems : BaseItems; }

    public bool mystery;
    // 基地商店只给自己人用
    public bool isEnemy;
    public float radius = 6f;
    public Transform merchant;
    public Mercenary[] mercenaries;

    private static readonly List<Shop> All = new List<Shop>();

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    // 三种佣兵只是名字、价格和种类不同，所以用一个方法来做
    static ShopItem Hire(string name, string words, string icon, int price, Trade trade)
    {
        return new ShopItem(name, words, icon, price, 99,
            hero => FindForHire(hero, trade).Join(hero),
            hero => HasHired(hero, trade) ? "已雇" : FindForHire(hero, trade) == null ? "不在" : "");
    }

    // 同一种只能带一个
    static bool HasHired(Hero hero, Trade trade)
    {
        foreach (Unit unit in Unit.All)
            if (unit is Mercenary hired && hired.Owner == hero && hired.trade == trade && !hired.IsDead) return true;
        return false;
    }

    // 这家店里能跟他走的那一个
    static Mercenary FindForHire(Hero hero, Trade trade)
    {
        Shop shop = Near(hero);
        if (shop == null) return null;
        foreach (Mercenary one in shop.mercenaries)
            if (one.trade == trade && one.IsForHire) return one;
        return null;
    }

    // 他现在站在哪家店里，不在店里就返回 null
    public static Shop Near(Hero hero)
    {
        foreach (Shop shop in All)
            if ((shop.mystery || shop.isEnemy == hero.isEnemy) && hero.FlatDistance(shop.transform.position) <= shop.radius) return shop;
        return null;
    }

    public bool Sells(ShopItem item) { return System.Array.IndexOf(ItemsOf(mystery), item) >= 0; }

    // 有人来了，商人就转过去看着他
    void Update()
    {
        HeroMovement hero = HeroMovement.Instance;
        if (hero == null || hero.IsDead || hero.FlatDistance(transform.position) > radius + 2f) return;

        Vector3 toward = hero.transform.position - merchant.position;
        toward.y = 0f;
        if (toward.sqrMagnitude > 0.01f)
            merchant.rotation = Quaternion.RotateTowards(merchant.rotation, Quaternion.LookRotation(toward), 200f * Time.deltaTime);
    }
}
