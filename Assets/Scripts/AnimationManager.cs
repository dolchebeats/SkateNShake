using System.Collections.Generic;
using UnityEngine;

public class AnimationManager : MonoBehaviour {
    public static AnimationManager Instance { get; private set; }
    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        GameManager.PlayerDied += OnPlayerDied;
    }
    private void OnDestroy() => GameManager.PlayerDied -= OnPlayerDied;

    [SerializeField] private ParticleSystem grindSparks;
    public GameObject skateboard;
    public GameObject fries;
    //public GameObject model;
    public Animator modelAnim;
    public Animator cameraAnim;
    public Animator fryAnim;
    public Animator skateAnim;
    public Animator springAnim;

    public float normalSpeed = 1f;
    public float jumpBoostSpeed = 0.5f;
    private void Update() {
        // Always keep animators in sync with jump boost state
        float targetSpeed = PowerupManager.Instance.hasJumpBoost ? jumpBoostSpeed : normalSpeed;

        // Apply to the animators that matter
        modelAnim.speed = targetSpeed;
        fryAnim.speed = targetSpeed;
        // The board keeps normal speed. At half speed a boosted flip finished exactly as the rider
        // landed, which now counts as a bail. Normal speed also leaves room for late flips.
        skateAnim.speed = normalSpeed;
    }

    // Balancing on the back wheels (Manual) or front wheels (nose). The clips are placeholders.
    public void SetManual(bool on, bool nose) {
        skateAnim.SetBool("Manual", on && !nose);
        skateAnim.SetBool("NoseManual", on && nose);
        fryAnim.SetBool("Manual", on && !nose);
        fryAnim.SetBool("NoseManual", on && nose);
    }

    // On landing, cut whatever the board was still playing (the tail of a flip or pop after the
    // catch) and go straight to Idle, so no trick movement carries on along the ground.
    public void SnapBoardToIdle() {
        foreach (var p in skateAnim.parameters)
            if (p.type == AnimatorControllerParameterType.Trigger) skateAnim.ResetTrigger(p.name);
        var state = skateAnim.GetCurrentAnimatorStateInfo(0);
        if (state.IsName("Idle") && !skateAnim.IsInTransition(0)) return; // already idle: don't restart its loop
        skateAnim.Play("Idle", 0, 0f);
    }

    // A trick done in the air: only the board moves, the character doesn't jump again.
    public void PlayBoardTrick(string trigger) {
        if (string.IsNullOrEmpty(trigger)) return;
        skateAnim.SetTrigger(trigger);
    }
    // The crash: the animations stop and the board and fries fly off under physics.
    private void OnPlayerDied(RunResult run) {
        skateAnim.enabled = false;
        skateboard.GetComponent<BoxCollider>().enabled=true;
        skateboard.AddComponent<Rigidbody>();
        skateboard.GetComponent<Rigidbody>().AddForce(Vector3.up * 10f, ForceMode.Impulse);
        fryAnim.enabled = false;
        fries.AddComponent<Rigidbody>();
        fries.AddComponent<BoxCollider>();
        modelAnim.enabled = false;
        for (int i = 0; i < fries.transform.childCount; i++) {
            fries.transform.GetChild(i).gameObject.AddComponent<Rigidbody>();
            fries.transform.GetChild(i).gameObject.AddComponent<BoxCollider>();
        }
        
    }

    public void StartGame() {
        cameraAnim.SetTrigger("Start");
        fryAnim.SetTrigger("Start");
        skateAnim.SetTrigger("Start");
    }

    public void EndGrind() {
        skateAnim.SetBool("5-0", false);
        skateAnim.SetBool("50-50", false);
        skateAnim.SetBool("Nosegrind", false);
        skateAnim.SetBool("leftCrooked", false);
        skateAnim.SetBool("rightCrooked", false);
        skateAnim.SetBool("Salad", false);
        skateAnim.SetBool("Suski", false);
        skateAnim.SetBool("Feeble", false);
        skateAnim.SetBool("Smith", false);
        skateAnim.SetBool("Willy", false);
        skateAnim.SetBool("OverWilly", false);
        grindSparks.Stop();
    }


    public void ChooseJumpTrick(string trick) {

        if (string.IsNullOrEmpty(trick))
            return;

        skateAnim.SetTrigger(trick); // assumes trigger names match trick strings
        fryAnim.SetTrigger("Jump");
        TriggerSpringJump();

    }
    public void JumpAnimation(string trick) {
        skateAnim.SetTrigger(trick);
        fryAnim.SetTrigger("Jump");
        TriggerSpringJump();
    }

    // The spring model is hidden unless Jump Boost is active; triggering its Animator while
    // inactive logs "Animator is not playing an AnimatorController" on every jump.
    private void TriggerSpringJump() {
        if (springAnim != null && springAnim.isActiveAndEnabled)
            springAnim.SetTrigger("Jump");
    }


    public void PlayGrind(string trick) {
        fryAnim.SetTrigger("Grind");
        skateAnim.SetBool(trick, true);
        grindSparks.Play();

    }

    public void PlaySpin(string trick) {
        modelAnim.SetTrigger(trick);
    }
}