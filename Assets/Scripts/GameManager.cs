using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
//using static UnityEditor.Progress;

public class GameManager : MonoBehaviour {
    public static GameManager Instance { get; private set; }

    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }
    public event Action<int> OnCoinsChanged;
    public event Action<int> OnScoreChanged;
    public int coins;
    public int distance;
    public int trickScore=0;
    public int tricksDone = 0;
    public int score;
    public bool isAlive;
    public  bool isGameStarted;

    public  bool isInControl = false;

    public int Coins {
        get => coins;
        set {
            coins = value;
            OnCoinsChanged?.Invoke(coins);
        }
    }

    public int Score {
        get => score;
        set {
            score = value;
            OnScoreChanged?.Invoke(score);
        }
    }
    private void Start() {
        SaveManager.Load();
        UIManager.Instance.Initialize();
        ShopManager.Instance.RefreshUI();

        
        Time.timeScale = 1.0f;
        AudioListener.pause = false; // in case the scene was reloaded while paused
        isAlive = true;
        isGameStarted = false;

        PlayerMovement.Instance.enabled = false;
        CameraManager.Instance.enabled = false;
        Physics.gravity = new Vector3(0, -GameTuning.Current.player.gravity, 0);
        
        if (SaveManager.saveData.newLevel) {
            UIManager.Instance.ShowLevelReward();
        }
    }

    private void Update() {
        distance = Mathf.RoundToInt(transform.position.z) / 10;
        Score = distance + trickScore;

    }

    //private void OnEnable() {
       // UIManager.Instance.Initialize();

    //}   
    public void AddScore (int amount) {
        trickScore += amount;
    }
    public void OnCollisionEnter(Collision collider) {
        if ((collider.gameObject.tag == "Obstacle") && isAlive) {
            PlayerDeath();
            
        }
        
    }  
    
    // Announced once when a run ends. Each system that reacts to a crash (combo, player, animation,
    // audio, UI) listens for this itself, so adding a reaction doesn't mean editing PlayerDeath.
    // The save already includes this run when it fires. Static so listeners can subscribe in Awake
    // regardless of which singleton wakes first; they unsubscribe in OnDestroy (scene reloads).
    public static event Action<RunResult> PlayerDied;

    // Ends the run, unless a Shield blocks it. Returns true if the player died.
    // reason is shown above the score on the game-over screen, e.g. "BAILED!".
    public bool PlayerDeath(string reason = null) {
        if (!isAlive) return false;
        if (PowerupManager.Instance.hasShield) return false;

        isAlive = false;
        var run = new RunResult(score, distance, coins, tricksDone, reason);
        RunStats.Apply(SaveManager.saveData, run);

        GetComponent<BoxCollider>().enabled = false;
        Time.timeScale = GameTuning.Current.world.deathTimeScale;

        PlayerDied?.Invoke(run);
        SaveManager.Save();
        return true;
    }
    public void StartGameCoroutine() {
        StartCoroutine(StartGame());
    }
    public IEnumerator StartGame() {
        AudioManager.Instance.sounds[0].source.volume = AudioManager.Instance.sounds[0].source.volume / 2;
        AnimationManager.Instance.StartGame();
 
        UIManager.Instance.startPanel.SetActive(false);
        
        PlayerMovement.Instance.enabled = true;
        isInControl = false;
        CameraManager.Instance.enabled = true;
        
        
        yield return new WaitForSeconds(1);
        isGameStarted = true;
        isInControl = true;
        UIManager.Instance.gameplayPanel.SetActive(true);
        
    }


    

    

    
}
