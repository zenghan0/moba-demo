using UnityEngine;
using UnityEngine.InputSystem;

// 玩家英雄：把键盘鼠标操作翻译成 Hero 的命令
public class HeroMovement : Hero
{
    public static HeroMovement Instance { get; private set; }

    public override Color BarColor => new Color(0.3f, 0.9f, 0.35f);

    protected override void Awake()
    {
        base.Awake();
        Instance = this;
    }

    protected override void Think()
    {
        if (!TryGetMousePoint(out Ray ray, out Vector3 point)) return;

        if (Mouse.current.rightButton.wasPressedThisFrame)
            HandleRightClick(ray, point);

        Keyboard keys = Keyboard.current;
        if (keys == null) return;

        if (keys.sKey.wasPressedThisFrame) Stop();
        if (keys.aKey.wasPressedThisFrame) AttackMoveTo(point);

        // 放技能会打断回城和传送
        if (keys.qKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame
            || keys.eKey.wasPressedThisFrame || keys.rKey.wasPressedThisFrame) Travel.Interrupt();
        if (keys.qKey.wasPressedThisFrame) CastQ(point);
        if (keys.wKey.wasPressedThisFrame) CastW(point);
        if (keys.eKey.wasPressedThisFrame) CastE(point);
        if (keys.rKey.wasPressedThisFrame) CastR(point);

        if (keys.bKey.wasPressedThisFrame) Travel.Recall();
        if (keys.dKey.wasPressedThisFrame) Travel.Teleport(point);
    }

    // 点到敌人就攻击，否则走过去
    void HandleRightClick(Ray ray, Vector3 point)
    {
        // 小地图太小，点不准小兵，所以在上面点右键只当作走路
        if (Minimap.Instance != null && Minimap.Instance.TryGetWorldPoint(Mouse.current.position.ReadValue(), out _))
        {
            MoveTo(point);
            return;
        }

        Unit clicked = null;
        if (Physics.Raycast(ray, out RaycastHit hit))
            clicked = hit.collider.GetComponentInParent<Unit>();

        // 没有正好点中时，点在敌人脚边也算
        if (!IsAttackable(clicked) || clicked.IsHiddenFrom(this))
            clicked = FindEnemyNear(point, 0.6f);

        if (IsAttackable(clicked))
            Attack(clicked);
        else
            MoveTo(point);
    }

    Unit FindEnemyNear(Vector3 point, float tolerance)
    {
        Unit best = null;
        float bestDistance = tolerance;

        foreach (Unit unit in All)
        {
            if (!IsAttackable(unit) || unit.IsHiddenFrom(this)) continue;

            float distance = unit.FlatDistance(point) - unit.radius;
            if (distance < bestDistance)
            {
                best = unit;
                bestDistance = distance;
            }
        }

        return best;
    }

    // 鼠标射线，以及它和地面的交点
    bool TryGetMousePoint(out Ray ray, out Vector3 point)
    {
        ray = default;
        point = default;
        if (Mouse.current == null || Camera.main == null) return false;

        Vector2 mouse = Mouse.current.position.ReadValue();

        // 鼠标在小地图上时，当作正对着那块地面往下点
        if (Minimap.Instance != null && Minimap.Instance.TryGetWorldPoint(mouse, out point))
        {
            ray = new Ray(point + Vector3.up * 50f, Vector3.down);
            return true;
        }

        ray = Camera.main.ScreenPointToRay(mouse);

        // 桥和石台比平地高：先按平地算出一点，再用那里的高度重算，三次就很准了
        for (int i = 0; i < 3; i++)
        {
            Plane ground = new Plane(Vector3.up, Vector3.up * Ground.HeightAt(point));
            if (!ground.Raycast(ray, out float distance)) return false;
            point = ray.GetPoint(distance);
        }
        return true;
    }
}
