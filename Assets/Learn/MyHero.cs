using UnityEngine;
using UnityEngine.InputSystem;

public class MyHero : MonoBehaviour
{
    public float speed = 3f;
    public float attackRange = 2f;

    private Vector3 target;
    private MyMinion enemy; // 正在打谁，空着表示没有
    private float nextAttackTime; // 下一次可以攻击的时间

    // 游戏开始时执行一次
    void Start()
    {
        target = transform.position;
    }

    // Unity 每一帧都会自动执行一次 Update
    void Update()
    {
        // 如果这一帧按下了右键，就换一个目标
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            ChooseTarget();
        }

        // 有敌人就攻击它
        if (enemy != null)
        {
            Attack();
        }

        // 朝目标走一小步，到了就停
        transform.position = Vector3.MoveTowards(
            transform.position, target, speed * Time.deltaTime);
    }

    void Attack()
    {
        float distance = Vector3.Distance(transform.position, enemy.transform.position);

        if (distance > attackRange)
        {
            // 太远了，先走过去
            target = enemy.transform.position;
        }
        else
        {
            // 够近了，站住，每秒打一下
            target = transform.position;

            if (Time.time >= nextAttackTime)
            {
                enemy.TakeDamage(25);
                nextAttackTime = Time.time + 1f;
            }
        }
    }

    void ChooseTarget()
    {
        // 从摄像机向鼠标的方向射出一条线
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());

        // 线碰到了东西，就把碰到的位置当作目标
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            // 碰到的东西是小兵吗？不是的话，enemy 就是空的
            enemy = hit.collider.GetComponent<MyMinion>();

            target = hit.point;
            target.y = transform.position.y; // 高度不变，不然会钻进地里
        }
    }
}
