using UnityEngine;
using System.Collections;
using UnityEngine.UI;
using System.Collections.Generic;

public class PowerupManager : MonoBehaviour
{
    public static PowerupManager Instance { get; private set; }

    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void OnTriggerEnter(Collider item) {
        if (item.gameObject.tag == "Coin") {
            GameManager.Instance.Coins = GameManager.Instance.coins + 1 * coinMultiplier;
            Destroy(item.gameObject);
            AudioManager.Instance.PlaySound("Coin");

        }
        else if (item.gameObject.tag == "Stopwatch") {
            Destroy(item.gameObject);
            AudioManager.Instance.PlaySound("ClockTick");
            StopCoroutine("Stopwatch");
            StartCoroutine("Stopwatch");
        }
        else if (item.gameObject.tag == "Coin3x") {
            Destroy(item.gameObject);
            AudioManager.Instance.PlaySound("Coin");
            StopCoroutine("Coin3x");
            StartCoroutine("Coin3x");

        }
        else if (item.gameObject.tag == "JumpBoost") {
            Destroy(item.gameObject);
            AudioManager.Instance.PlaySound("Boing");
            StopCoroutine("JumpBoost");
            StartCoroutine("JumpBoost");

        } else if (item.gameObject.tag == "Shield") {
            Destroy(item.gameObject);
            //AudioManager.Instance.PlaySound("Boing");
            StopCoroutine("Shield");
            StartCoroutine("Shield");

        }
    }

    public int coinMultiplier = 1;
    public bool hasJumpBoost;
    public bool hasCoin3x;
    public bool hasStopwatch;
    public bool hasShield;
    public GameObject springModel;
    public GameObject coin3xModel;
    public GameObject shieldModel;

    public Animator stopwatchAnim;
    private Dictionary<string, GameObject> activeIcons = new Dictionary<string, GameObject>();
    private Dictionary<string, Coroutine> iconRoutines = new Dictionary<string, Coroutine>();

    // Picking up a power-up that is already active restarts its effect coroutine, but the icon
    // coroutine kept running, so a second icon appeared. Replace the old icon instead.
    private void ShowPowerupIcon(string powerupTag, Sprite iconSprite, float duration) {
        if (iconRoutines.TryGetValue(powerupTag, out var running) && running != null) {
            StopCoroutine(running);
        }
        if (activeIcons.TryGetValue(powerupTag, out var oldIcon) && oldIcon != null) {
            Destroy(oldIcon);
        }
        activeIcons.Remove(powerupTag);
        iconRoutines[powerupTag] = StartCoroutine(RunPowerupIcon(powerupTag, iconSprite, duration));
    }
    [SerializeField] GameObject iconPrefab;
    [SerializeField] Transform powerupPanel;
    [SerializeField] Sprite stopwatchSprite, coin3xSprite, jumpboostSprite, shieldSprite;
    private static GameTuning.PowerupSettings Tuning => GameTuning.Current.powerups;

    // Durations are game seconds (WaitForSeconds), so pausing holds them.
    public IEnumerator Stopwatch() {
        float slow = Tuning.stopwatchTimeScale;
        hasStopwatch = true;
        ShowPowerupIcon("Stopwatch", stopwatchSprite, Tuning.stopwatchDuration);
        stopwatchAnim.SetBool("isStopwatch", true);
        Time.timeScale = slow;
        AudioManager.Instance.ChangePitch(slow);

        yield return new WaitForSeconds(Tuning.stopwatchDuration);

        if (Time.timeScale == slow && GameManager.Instance.isAlive) {
            Time.timeScale = 1f;
            AudioManager.Instance.ChangePitch(1f);
        }
        stopwatchAnim.SetBool("isStopwatch", false);
        hasStopwatch = false;
    }

    public IEnumerator Coin3x() {
        hasCoin3x = true;
        ShowPowerupIcon("Coin3x", coin3xSprite, Tuning.coin3xDuration);
        coinMultiplier = Tuning.coinMultiplier;

        yield return new WaitForSeconds(Tuning.coin3xDuration);

        coinMultiplier = 1;
        hasCoin3x = false;
    }

    public IEnumerator JumpBoost() {
        ShowPowerupIcon("JumpBoost", jumpboostSprite, Tuning.jumpBoostDuration);
        hasJumpBoost = true;
        springModel.SetActive(hasJumpBoost);
        PlayerMovement.Instance.JumpMultiplier = Tuning.jumpBoostMultiplier;

        yield return new WaitForSeconds(Tuning.jumpBoostDuration);

        PlayerMovement.Instance.JumpMultiplier = 1f;
        hasJumpBoost = false;
        springModel.SetActive(hasJumpBoost);
    }

    public IEnumerator Shield() {
        hasShield = true;
        shieldModel.SetActive(hasShield);
        ShowPowerupIcon("Shield", shieldSprite, Tuning.shieldDuration);

        yield return new WaitForSeconds(Tuning.shieldDuration);

        hasShield = false;
        shieldModel.SetActive(hasShield);
    }

    public IEnumerator RunPowerupIcon(string powerupTag, Sprite iconSprite, float duration) {
        // Create & show icon
        GameObject icon = Instantiate(iconPrefab, powerupPanel);
        icon.GetComponent<Image>().sprite = iconSprite;
        if (icon.TryGetComponent(out PowerupIconTimer timer)) timer.Begin(duration);
        activeIcons[powerupTag] = icon;

        float solidTime = duration * (2f / 3f); // 10s of 15, or 5s of 7.5
        float flashTime = duration - solidTime; // 5s of 15, or 2.5s of 7.5

        yield return new WaitForSeconds(solidTime);

        // Trigger flashing
        icon.GetComponent<Animator>().SetTrigger("Flash");

        yield return new WaitForSeconds(flashTime);

        Destroy(icon);
        activeIcons.Remove(powerupTag);
        iconRoutines.Remove(powerupTag);
    }

}
