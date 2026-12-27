using UnityEngine;
using UnityEngine.InputSystem;

// LOL 式镜头：Y 切换锁定，自由时鼠标推屏幕边缘移动，空格回到英雄，滚轮缩放
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public bool locked = true;
    public float panSpeed = 25f;
    public float edgeSize = 12f;
    public float minZoom = 0.6f;
    public float maxZoom = 1.4f;

    private Vector3 offset;
    private Vector3 focus;
    private float zoom = 1f;

    void Start()
    {
        if (target == null) return;
        offset = transform.position - target.position;
        focus = target.position;
    }

    void LateUpdate()
    {
        if (target == null) return;
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

        Keyboard keys = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keys != null && keys.yKey.wasPressedThisFrame) locked = !locked;

        if (locked || (keys != null && keys.spaceKey.isPressed))
            // 只跟左右前后，上桥时镜头不跟着抬高
            focus = new Vector3(target.position.x, focus.y, target.position.z);
        else if (mouse != null && Application.isFocused)
            PanAtScreenEdge(mouse.position.ReadValue());

        if (mouse != null && mouse.scroll.ReadValue().y != 0f)
            zoom = Mathf.Clamp(
                zoom - Mathf.Sign(mouse.scroll.ReadValue().y) * 0.08f, minZoom, maxZoom
            );

        transform.position = focus + offset * zoom;
    }

    void PanAtScreenEdge(Vector2 mouse)
    {
        Vector3 move = Vector3.zero;
        if (mouse.x <= edgeSize) move.x = -1f;
        if (mouse.x >= Screen.width - edgeSize) move.x = 1f;
        if (mouse.y <= edgeSize) move.z = -1f;
        if (mouse.y >= Screen.height - edgeSize) move.z = 1f;

        focus += move.normalized * panSpeed * Time.unscaledDeltaTime;
        focus.x = Mathf.Clamp(focus.x, Ground.Camps[0].x, Ground.Camps[1].x);
        focus.z = Mathf.Clamp(focus.z, -Unit.mapHalfSize.y, Unit.mapHalfSize.y);
    }
}
