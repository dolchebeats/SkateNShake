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

    // Hide a picked-up item rather than destroying it: obstacles are reused (PrefabPool), and
    // reuse shows the obstacle's own coins again and has PowerupHandler roll a fresh power-up.
    private static void Collect(GameObject item) {
        item.SetActive(false);
    }

    public void OnTriggerEnter(Collider item) {
        if (item.gameObject.tag == "Coin") {
            GameManager.Instance.Coins = GameManager.Instance.coins + 1 * coinMultiplier;
            Collect(item.gameObject);
            AudioManager.Instance.PlaySound("Coin");

        }
        else if (item.gameObject.tag == "Stopwatch") {
            Collect(item.gameObject);
            AudioManager.Instance.PlaySound("ClockTick");
            StopCoroutine("Stopwatch");
            StartCoroutine("Stopwatch");
        }
        else if (item.gameObject.tag == "Coin3x") {
            Collect(item.gameObject);
            AudioManager.Instance.PlaySound("Coin");
            StopCoroutine("Coin3x");
            StartCoroutine("Coin3x");

        }
        else if (item.gameObject.tag == "JumpBoost") {
            Collect(item.gameObject);
            AudioManager.Instance.PlaySound("Boing");
            StopCoroutine("JumpBoost");
            StartCoroutine("JumpBoost");

        } else if (item.gameObject.tag == "Shield") {
            Collect(item.gameObject);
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
    public int timerJumpBoost;
    public int timerCoin3x;
    public int timerStopwatch;
    public int timerShield;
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
    public IEnumerator Stopwatch() {
        hasStopwatch = true;
        ShowPowerupIcon("Stopwatch", stopwatchSprite, 7.5f);
        stopwatchAnim.SetBool("isStopwatch", true);
        Time.timeScale = 0.5f;
        
        AudioManager.Instance.ChangePitch(0.5f);
        //yield return new WaitForSeconds(7.5f);
        timerStopwatch = 15;
        for (int i = 0; i < 15; i++) {
            yield return new WaitForSeconds(0.5f);
            timerStopwatch--;

        }
        if (Time.timeScale == 0.5f && GameManager.Instance.isAlive) {
            Time.timeScale = 1f;
            AudioManager.Instance.ChangePitch(1f);
        }
        stopwatchAnim.SetBool("isStopwatch", false); ;
        hasStopwatch = false;
    }

    public IEnumerator Coin3x() {
        hasCoin3x = true;
        ShowPowerupIcon("Coin3x", coin3xSprite, 15f);
        coinMultiplier = 3;

        //yield return new WaitForSeconds(15);
        timerCoin3x = 15;
        for (int i = 0; i < 15; i++) {
            yield return new WaitForSeconds(1);
            timerCoin3x--;

        }

        coinMultiplier = 1;
        hasCoin3x = false;
    }
    public IEnumerator JumpBoost() {
        ShowPowerupIcon("JumpBoost", jumpboostSprite, 15f);
        hasJumpBoost = true;
        springModel.SetActive(hasJumpBoost);
        // 1.5x the Inspector value (18 with the default 12) instead of hard-coded numbers.
        PlayerMovement.Instance.jumpForce = PlayerMovement.Instance.BaseJumpForce * 1.5f;

        //yield return new WaitForSeconds(15);
        timerJumpBoost = 15;
        for (int i = 0; i < 15; i++) {
            yield return new WaitForSeconds(1);
            timerJumpBoost--;

        }
        PlayerMovement.Instance.jumpForce = PlayerMovement.Instance.BaseJumpForce;

        hasJumpBoost = false;
        springModel.SetActive(hasJumpBoost);
    }

    public IEnumerator Shield() {
        hasShield = true;
        shieldModel.SetActive(hasShield);
        ShowPowerupIcon("Shield", shieldSprite, 15f);
        //GameManager.Instance.isAlive = false;

        //yield return new WaitForSeconds(15);
        timerShield = 15;
        for (int i = 0; i < 15; i++) {
            yield return new WaitForSeconds(1);
            timerShield--;

        }
        //GameManager.Instance.isAlive = true;

        hasShield = false;
        shieldModel.SetActive(hasShield);
    }

    public IEnumerator RunPowerupIcon(string powerupTag, Sprite iconSprite, float duration) {
        // Create & show icon
        GameObject icon = Instantiate(iconPrefab, powerupPanel);
        icon.GetComponent<Image>().sprite = iconSprite;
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
