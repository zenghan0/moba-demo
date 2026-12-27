using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 一张地图的外观：地面、树、河都是它的子物体，灯光和雾的数值记在这里。
// 英雄、塔、小兵不在这里，所有地图共用同一份
public class MapTheme : MonoBehaviour
{
    public string title;
    public string description;
    public Sprite minimap;
    public Sprite preview;

    [Header("阳光")]
    public Color sunColor = Color.white;
    public float sunIntensity = 1.5f;
    public Vector3 sunAngle = new Vector3(45f, -40f, 0f);
    // 树叶漏下来的光斑，没有树荫的地图留空
    public Texture2D leafShade;
    public float leafShadeSize = 26f;

    [Header("影子里的颜色")]
    public Color skyColor;
    public Color sideColor;
    public Color groundColor;

    [Header("雾")]
    public Color fogColor;
    public float fogStart = 26f;
    public float fogEnd = 62f;

    // 打开这张地图，换上它的灯光
    public void Show()
    {
        gameObject.SetActive(true);

        Light sun = RenderSettings.sun;
        if (sun == null) sun = GameObject.Find("Directional Light").GetComponent<Light>();
        sun.color = sunColor;
        sun.intensity = sunIntensity;
        sun.transform.rotation = Quaternion.Euler(sunAngle);
        sun.cookie = leafShade;
        sun.GetUniversalAdditionalLightData().lightCookieSize = Vector2.one * leafShadeSize;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = skyColor;
        RenderSettings.ambientEquatorColor = sideColor;
        RenderSettings.ambientGroundColor = groundColor;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = fogEnd;
        if (Camera.main != null) Camera.main.backgroundColor = fogColor;
    }
}
