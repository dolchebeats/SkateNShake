using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using static UnityEngine.ParticleSystem;

public class PlayerMovement : MonoBehaviour {
    public static PlayerMovement Instance { get; private set; }

    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        BaseJumpForce = jumpForce;
        // Awake/OnDestroy, not OnEnable/OnDisable: this component is switched off in the menu and on death.
        GameManager.PlayerDied += OnPlayerDied;
    }
    private void OnDestroy() => GameManager.PlayerDied -= OnPlayerDied;

    // The crash: stop steering and freeze the body where it hit.
    private void OnPlayerDied(RunResult run) {
        enabled = false;
        rb.useGravity = false;
        rb.isKinematic = true;
    }

    public float movementSpeed = 15f;
    // The jump force set in the Inspector; power-ups scale from this and restore it.
    public float BaseJumpForce { get; private set; }

    [SerializeField]
    float hSpeed;
    [SerializeField]
    float vSpeed;
    float hInput = 0;
    [SerializeField]
    Vector3 jump= Vector3.up;
    [SerializeField]
    public float jumpForce = 12;
    float currentSteerInput;


    Vector3 oldPos;
    public bool isGrinding;
    public bool recentJump;
    public  bool isKicking;

    public Rigidbody rb;

    private Coroutine recentJumpRoutine;
    private GameObject currentGrindSurface;
    public GameObject CurrentGrindSurface => currentGrindSurface;

    // In the air after a jump, after leaving a rail, or after rolling off something. Grinding is not airborne.
    public bool IsAirborne { get; private set; }
    // Fires when the rider touches the ground again (not when landing on a rail).
    public event System.Action OnLanded;

    [Tooltip("How long the rider must be off the ground without jumping before it counts as being in the air, so small bumps don't count as landings.")]
    [SerializeField] private float rollOffAirTime = 0.15f;

    [Header("Stumble")]
    [Tooltip("How long a stumble lasts (s). The push fades out and the player's steering fades in over this time.")]
    [SerializeField] private float stumbleDuration = 0.25f;
    [Tooltip("Steering forced at the start of a stumble (1 = full lock).")]
    [SerializeField] private float stumbleSteer = 1f;
    private float stumbleStart;
    private float stumbleUntil = float.NegativeInfinity;
    private float stumbleDirection;
    public bool IsStumbling => Time.time < stumbleUntil;

    // A sloppy landing: steer hard to one side (-1 left, 1 right), fading back to the player's
    // own steering over stumbleDuration.
    public void Stumble(int direction) {
        stumbleDirection = direction;
        stumbleStart = Time.time;
        stumbleUntil = stumbleStart + stumbleDuration;
        currentSteerInput = 0;
        recentJump = false; // the forced steer must not read as "steer after a jump = 180"
    }
    private float ungroundedTime;
    private bool leftGround;
    private float airborneSince;

    void Start() {
        rb = GetComponent<Rigidbody>();
    }
    void ProcessInputs() {
        if (GameManager.Instance.isInControl) {
            float time = 4f * Time.deltaTime;
            int frameTouches = 0;
            foreach (Touch touch in Input.touches) {

                if (touch.phase == TouchPhase.Began || touch.phase == TouchPhase.Stationary) {
                    if (touch.position.x < Screen.width / 2)
                        hInput = hInput - time;
                    if (touch.position.x > Screen.width / 2)
                        hInput = hInput + time;
                }
                frameTouches++;

            }
            if (frameTouches == 0) {
                if (hInput > 0)
                    hInput = hInput - time;
                if (hInput < 0)
                    hInput = hInput + time;

            }
            hInput = Mathf.Clamp(hInput, -1.0f, 1.0f);
            //Debug.Log(hInput); remove this line before luanching pls vvvvvvvvvvvvvvvvvs
            //hInput = SwipeManager.SteeringInput;
            float targetInput = SwipeManager.SteeringInput;
            currentSteerInput = Mathf.MoveTowards(currentSteerInput, targetInput, Time.deltaTime * 5f);
            hInput = currentSteerInput;
            if (isGrinding||!GameManager.Instance.isInControl) {
                hInput = 0;
                currentSteerInput = 0;
            }

        } else {
            // Without control (grinding, intro) drop any steering left over, otherwise jumping
            // out of a grind can read the stale value and trigger a spin nobody asked for.
            hInput = 0;
            currentSteerInput = 0;
        }
        // A stumble starts as a forced push with no control and fades into the player's steering.
        if (IsStumbling && !isGrinding)
            hInput = StumbleSteering.Blend(Time.time - stumbleStart, stumbleDuration, stumbleDirection * stumbleSteer, hInput);
    }
    public void Jump() {
        EndGrind();
        isKicking = false;
        // Restart the spin window instead of stacking coroutines (an older one would end it early).
        if (recentJumpRoutine != null) StopCoroutine(recentJumpRoutine);
        recentJumpRoutine = StartCoroutine(RecentJump());
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.AddForce(jump * jumpForce, ForceMode.Impulse);
        BecomeAirborne(hasLeftGround: false);
    }

    private void BecomeAirborne(bool hasLeftGround) {
        IsAirborne = true;
        leftGround = hasLeftGround;
        airborneSince = Time.time;
        ungroundedTime = 0f;
    }

    private void UpdateAirState() {
        if (isGrinding) {
            ungroundedTime = 0f;
            return;
        }
        bool grounded = isGrounded();
        if (IsAirborne) {
            if (!grounded) {
                leftGround = true;
            }
            // Land once we touch down after leaving the ground. If a jump never got off the ground
            // (blocked), treat it as landed after a moment so the rider isn't stuck "in the air".
            else if (leftGround || Time.time - airborneSince > 0.25f) {
                Land();
            }
        }
        else if (grounded) {
            ungroundedTime = 0f;
        }
        else {
            ungroundedTime += Time.deltaTime;
            if (ungroundedTime >= rollOffAirTime) BecomeAirborne(hasLeftGround: true);
        }
    }

    private void Land() {
        IsAirborne = false;
        ungroundedTime = 0f;
        AudioManager.Instance.PlaySound("Land");
        OnLanded?.Invoke();
    }
    void Update() {

        ProcessInputs();
        
        hSpeed = hInput * movementSpeed / 2;
        vSpeed = movementSpeed;



        if (Mathf.Abs(transform.position.x) > 7.5f) {
            // Keep the current height: using last frame's y froze jumps/falls while touching the edge.
            transform.position = new Vector3(Mathf.Clamp(transform.position.x, -7.5f, 7.5f), transform.position.y, oldPos.z);
            transform.Translate(new Vector3(0, 0, vSpeed) * Time.deltaTime);

        }
        else if (isGrinding) {
            transform.Translate(new Vector3(0, 0, vSpeed) * Time.deltaTime);
            transform.eulerAngles = new Vector3(0, 0, 0);
        }
        else if (isGrounded()) {
            transform.Translate(new Vector3(hSpeed, 0, vSpeed) * Time.deltaTime);
            transform.eulerAngles = new Vector3(0, hInput * 10f, 0);
        }  else { 
            transform.Translate(new Vector3(hSpeed/5, 0, vSpeed) * Time.deltaTime);
            transform.eulerAngles = new Vector3(0, hInput * 10f/5f, 0);
        }


        if (recentJump && Mathf.Abs(hInput) > 0.1f) {
            TrickManager.Instance.TrySpin(hInput);
            recentJump = false;
        }

        UpdateAirState();

        // The landing sound is played by Land()/GrindSurface(). It used to play here whenever the
        // rolling sound restarted, because the "landed" flag was never reset after the first jump.
        if ((isGrounded() || isGrinding ) && !AudioManager.Instance.sounds[2].source.isPlaying) {
            AudioManager.Instance.PlaySound("Skate");
        } else if (!isGrounded() && !isGrinding) {
            AudioManager.Instance.StopSound("Skate");
       }
        oldPos = transform.position;
        
    }

    public IEnumerator RecentJump () {
        recentJump = true;
        yield return new WaitForSeconds(0.4f);
        recentJump = false;
        recentJumpRoutine = null;
    }

    public bool isGrounded() {
        return Physics.Raycast(transform.position, Vector3.down, 0.01f);
    }

    private void OnTriggerEnter(Collider collider) {
        if (collider.CompareTag("SpawnTrigger")) {
            SpawnManager.Instance.SpawnTriggerEntered();
            movementSpeed += 0.25f;
        }
        // Ignore a second rail while already grinding, so touching rail pieces doesn't re-score.
        if ((collider.CompareTag("Grindable")) && GameManager.Instance.isAlive && !isGrounded() && !isGrinding) {
            GrindSurface(collider.gameObject);
        }

    }
    public void OnTriggerExit(Collider collider) {
        // Only end the grind when leaving the rail we are actually on. Before, passing any rail
        // trigger (even on the ground, or during the intro) ran EndGrind and gave back control.
        if (collider.gameObject.CompareTag("Grindable") && GameManager.Instance.isAlive
            && isGrinding && collider.gameObject == currentGrindSurface) {
            EndGrind();
            // Rolled off the end of the rail: falling until we touch the ground.
            BecomeAirborne(hasLeftGround: !isGrounded());
        }
    }


    public void OnCollisionEnter(Collision collider) {
        if (collider.gameObject.CompareTag("Kicker") && GameManager.Instance.isAlive) {
            StartCoroutine("Kick");
        }
                        
    }

    


    public IEnumerator Kick() {
        isKicking = true;
        yield return new WaitForSeconds(0.4f);
        isKicking = false;
    }
    void GrindSurface(GameObject surface) {

        GameManager.Instance.isInControl = false;
        isGrinding = true;
        currentGrindSurface = surface;
        IsAirborne = false; // landing on a rail isn't a landing: the combo keeps going
        ungroundedTime = 0f;
        AudioManager.Instance.PlaySound("Land");
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezeRotation;
        transform.position = new Vector3(surface.transform.position.x, surface.transform.position.y, transform.position.z); 
        transform.eulerAngles = new Vector3 (transform.eulerAngles.x,0,transform.eulerAngles.z);
        TrickManager.Instance.ChooseGrind(); // <-- new

    }
    void EndGrind() {
        GameManager.Instance.isInControl = true;
        isGrinding = false;
        currentGrindSurface = null;
        // The scene starts with rotation frozen; setting None here let physics tip the player over.
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        AnimationManager.Instance.EndGrind();
    }


}
