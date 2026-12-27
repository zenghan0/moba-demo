using UnityEngine;

public class MyMinion : MonoBehaviour
{
    public int health = 100;

    // 谁打了小兵，就调用这个方法，并告诉它扣多少血
    public void TakeDamage(int amount)
    {
        health -= amount;
        Debug.Log("小兵剩余血量：" + health);

        // 没血了就从游戏里消失
        if (health <= 0)
        {
            Destroy(gameObject);
        }
    }
}
