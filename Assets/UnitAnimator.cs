using UnityEngine;

// 挂在角色模型上：看角色有没有在移动，切换站立和跑步；攻击、施法、死亡由外面通知它播放
public class UnitAnimator : MonoBehaviour
{
    private static readonly int Moving = Animator.StringToHash("Moving");

    private Animator animator;
    private Vector3 lastPosition;
    private float stillTime;

    void Awake()
    {
        animator = GetComponent<Animator>();
        lastPosition = transform.position;
    }

    void Update()
    {
        if (Time.deltaTime <= 0f) return;

        float speed = (transform.position - lastPosition).magnitude / Time.deltaTime;
        lastPosition = transform.position;

        // 停下超过 0.1 秒才算站住，避免动画来回抖动
        stillTime = speed > 0.8f ? 0f : stillTime + Time.deltaTime;
        animator.SetBool(Moving, stillTime < 0.1f);
    }

    // 播放一个动作，名字对应 Animator 窗口里的状态
    public void Play(string state)
    {
        if (animator.isActiveAndEnabled)
            animator.CrossFadeInFixedTime(state, 0.06f, 0, 0f);
    }

    // 小兵死亡：模型留在原地倒下，过一会儿再消失
    public void LeaveBody(float seconds)
    {
        transform.SetParent(null, true);
        animator.SetBool(Moving, false);
        Play("Die");
        enabled = false;
        Destroy(gameObject, seconds);
    }
}
