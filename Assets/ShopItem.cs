using System;

// 一件商品：全是数据，没有流程。effect 是“买到以后做什么”，和价格一样，是交进来的一项资料
public class ShopItem
{
    public readonly string name;
    public readonly string words;
    public readonly string icon;
    public readonly int price;
    // 最多买几次
    public readonly int limit;
    public readonly Action<Hero> effect;
    // 现在为什么不能卖给他，空的就是能买
    public readonly Func<Hero, string> blocked;

    public ShopItem(string name, string words, string icon, int price, int limit, Action<Hero> effect, Func<Hero, string> blocked = null)
    {
        this.name = name;
        this.words = words;
        this.icon = icon;
        this.price = price;
        this.limit = limit;
        this.effect = effect;
        this.blocked = blocked ?? (hero => "");
    }
}
