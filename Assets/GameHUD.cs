using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 屏幕界面：每一帧把游戏里的数据填进画布上的图片和文字。排版在场景的 HUD 物体里调
public class GameHUD : MonoBehaviour
{
    [Header("底部：英雄状态")]
    public Text level;
    public Text healthText;
    public Image health;
    public Image exp;
    public Text stats;
    public GameObject deadShade;
    public Text respawnSeconds;

    [Header("底部：技能")]
    public SkillIcon q;
    public SkillIcon w;
    public SkillIcon e;
    public SkillIcon r;
    public SkillIcon b;
    public SkillIcon d;

    [Header("顶部：比分")]
    public Text allyKills;
    public Text enemyKills;
    public Text clock;
    public Text progress;

    [Header("提示和结算")]
    public CanvasGroup hints;
    public float hintTime = 15f;
    public GameObject result;
    public Text resultTitle;
    public Text resultStats;

    void Update()
    {
        GameManager game = GameManager.Instance;
        HeroMovement hero = HeroMovement.Instance;
        if (game == null || hero == null) return;

        ShowHero(hero);
        ShowSkills(hero);
        ShowScore(game, hero);

        // 开局提示，过一会儿慢慢消失
        hints.alpha = Mathf.Clamp01(hintTime - game.PlayTime);

        ShowResult(game, hero);
        if (game.IsOver && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            Restart();
    }

    void ShowHero(HeroMovement hero)
    {
        level.text = hero.Level.ToString();
        healthText.text = hero.health + " / " + hero.MaxHealth;
        health.fillAmount = (float)hero.health / hero.MaxHealth;
        exp.fillAmount = hero.Level >= hero.maxLevel ? 1f : (float)hero.Exp / hero.ExpToNext;
        stats.text = "攻击  " + hero.attackDamage + "\n移速  " + (hero.RunSpeed * hero.Pace).ToString("0.#");

        deadShade.SetActive(hero.IsDead);
        if (hero.IsDead) respawnSeconds.text = Mathf.CeilToInt(hero.RespawnIn).ToString();
    }

    void ShowSkills(HeroMovement hero)
    {
        q.Show(hero.QReadyIn, hero.qCooldown);
        w.Show(hero.WReadyIn, hero.wCooldown);
        e.Show(hero.EReadyIn, hero.eCooldown);
        r.Show(hero.RReadyIn, hero.rCooldown, hero.RUnlocked);
        b.Show(0f, 1f);
        d.Show(hero.Travel.TeleportReadyIn, hero.Travel.teleportCooldown);
    }

    void ShowScore(GameManager game, HeroMovement hero)
    {
        int seconds = Mathf.FloorToInt(game.PlayTime);
        clock.text = string.Format("{0:00}:{1:00}", seconds / 60, seconds % 60);
        allyKills.text = hero.Kills.ToString();
        enemyKills.text = hero.Deaths.ToString();
        progress.text = "第 " + game.Wave + " 波    补刀 " + hero.LastHits;
    }

    void ShowResult(GameManager game, HeroMovement hero)
    {
        if (result.activeSelf == game.IsOver) return;

        result.SetActive(game.IsOver);
        resultTitle.text = game.PlayerWon ? "胜利" : "失败";
        resultTitle.color = game.PlayerWon ? new Color(1f, 0.85f, 0.35f) : new Color(0.9f, 0.35f, 0.3f);
        resultStats.text = "等级 " + hero.Level + "    击杀 " + hero.Kills
            + "    死亡 " + hero.Deaths + "    补刀 " + hero.LastHits;
    }

    // “再来一局”按钮也调用它
    public void Restart()
    {
        GameManager.Instance.Restart();
    }
}
