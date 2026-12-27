using UnityEngine;
using UnityEngine.UI;

// Esc 菜单里的音乐音量
public class VolumeSlider : MonoBehaviour
{
    public Slider slider;
    public Text words;

    void Awake() { slider.onValueChanged.AddListener(Change); }

    void OnEnable()
    {
        slider.SetValueWithoutNotify(Music.Volume);
        Write();
    }

    // 关掉菜单时才真正写进电脑，拖动时不用一直写
    void OnDisable() { PlayerPrefs.Save(); }

    void Change(float value)
    {
        Music.Volume = value;
        Write();
    }

    void Write() { words.text = "音乐  " + Mathf.RoundToInt(slider.value * 100f) + "%"; }
}
