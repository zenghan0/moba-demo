using UnityEngine;
using UnityEngine.UI;

// 一张商品卡：买不起时价格变红，买满了整张变暗，买到时闪一下
public class ShopCard : MonoBehaviour
{
    public CanvasGroup group;
    public Text price;
    public Text owned;
    public Image flash;

    private float glow;

    public void Show(Hero hero, ShopItem item)
    {
        int count = hero.CountOf(item);
        bool full = count >= item.limit;
        string blocked = item.blocked(hero);
        bool ready = blocked == "";

        group.alpha = full || !ready ? 0.45f : 1f;
        price.text = full ? "已买满" : !ready ? blocked : item.price.ToString();
        price.color = full || !ready || hero.Gold >= item.price ? new Color(1f, 0.85f, 0.4f) : new Color(1f, 0.4f, 0.35f);
        owned.text = item.limit > 1 && item.limit < 99 ? count + " / " + item.limit : "";

        glow = Mathf.Max(0f, glow - Time.deltaTime * 2.5f);
        flash.color = new Color(1f, 0.9f, 0.5f, glow * 0.6f);
    }

    public void Flash() { glow = 1f; }
}
