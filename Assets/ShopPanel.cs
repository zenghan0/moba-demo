using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// 商店界面：基地商店和神秘商店各有一块。走近自动出现，走开自动收起。按数字键或点卡片购买
public class ShopPanel : MonoBehaviour
{
    public CanvasGroup group;
    public ShopCard[] cards;
    public bool mystery;

    private ShopItem[] Items => Shop.ItemsOf(mystery);

    public bool IsOpen { get; private set; }

    void Update()
    {
        HeroMovement hero = HeroMovement.Instance;
        GameManager game = GameManager.Instance;
        Shop shop = hero != null ? Shop.Near(hero) : null;
        IsOpen = shop != null && shop.mystery == mystery && !hero.IsDead && !game.IsOver && !game.IsPaused;

        group.alpha = Mathf.MoveTowards(group.alpha, IsOpen ? 1f : 0f, Time.unscaledDeltaTime * 6f);
        group.interactable = group.blocksRaycasts = IsOpen;
        if (!IsOpen) return;

        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].Show(hero, Items[i]);
            KeyControl key = Keyboard.current?[Key.Digit1 + i];
            if (key != null && key.wasPressedThisFrame) Buy(i);
        }
    }

    // 卡片按钮也调用它
    public void Buy(int index)
    {
        if (IsOpen && HeroMovement.Instance.Buy(Items[index])) cards[index].Flash();
    }
}
