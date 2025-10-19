using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerControllerV2 : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float speed = 3.0f;
    [SerializeField] private float jumpForce = 5.0f; // Was 5 in your code, jumpSpeed var was unused
    [SerializeField] private float laneWidth = 1.8f;
    [SerializeField] private float groundCheckHeight = 0.6f;

    [Header("Controls")]
    public KeyCode leftControll;
    public KeyCode rightControll;
    public KeyCode jumpControll;

    [Header("Object References")]
    public GameObject CameraObject;
    public GameObject TargetObject;
    public GameObject InvincibleParticles;
    public GameObject PickUpParticles; // Prefab for pickup particles

    [Header("PowerUp Settings")]
    public GameObject[] PowerUpPrefabs;
    public GameObject[] PowerUpPositions;
    [SerializeField] private float powerUpSpawnInterval = 8.0f;
    [SerializeField] private float powerUpDespawnTime = 5.0f;
    [SerializeField] private float invincibleDuration = 5.0f;
    [SerializeField] private float particleDespawnTime = 1.5f;

    // Private state
    private bool isDead;
    private bool invinciblePowerUp;
    private GameObject otherGameObject; // Current lane
    
    // Cached Components
    private Rigidbody rb;
    private ScoreController scoreController;
    private CameraControllerRunner cameraController;

    private void Awake()
    {
        // Cache components on Awake for performance
        rb = GetComponent<Rigidbody>();
        scoreController = GetComponent<ScoreController>();
        
        if (CameraObject != null)
        {
            cameraController = CameraObject.GetComponent<CameraControllerRunner>();
        }
        else
        {
            Debug.LogError("CameraObject is not assigned in the Inspector!");
        }
    }

    void Start()
    {
        // Use the serialized variable for the interval
        InvokeRepeating("SpawnPowerUp", powerUpSpawnInterval, powerUpSpawnInterval);
    }

    void Update()
    {
        // Use the cached cameraController. Check for null in case it wasn't assigned.
        if (cameraController != null && Time.time < cameraController.animDuration)
        {
            // Don't move while the animation is running
            return;
        }

        // Handle input and movement
        HandleMovement();
    }

    /// <summary>
    /// Handles all player movement logic (lane switching, jumping, forward motion).
    /// </summary>
    private void HandleMovement()
    {
        if (isDead || !otherGameObject)
        {
            return;
        }

        // --- Input Checks ---
        // These helper functions contain the platform-specific logic
        bool leftInput = GetLeftInput();
        bool rightInput = GetRightInput();
        bool jumpInput = GetJumpInput();

        // --- Lane Switching ---
        // Use 'else if' to prevent switching left and right in the same frame
        if (leftInput)
        {
            if (otherGameObject.CompareTag("middleLane") || otherGameObject.CompareTag("rightLane"))
            {
                // Use laneWidth variable
                this.transform.position = new Vector3(this.transform.position.x - laneWidth,
                     this.transform.position.y,
                     this.transform.position.z);
            }
        }
        else if (rightInput)
        {
            if (otherGameObject.CompareTag("middleLane") || otherGameObject.CompareTag("leftLane"))
            {
                // Use laneWidth variable
                this.transform.position = new Vector3(this.transform.position.x + laneWidth, this.transform.position.y,
                     this.transform.position.z);
            }
        }

        // --- Jumping ---
        // Use IsGrounded() helper and cached Rigidbody 'rb'
        if (jumpInput && IsGrounded())
        {
            // Use jumpForce variable
            rb.velocity = new Vector3(0, jumpForce, 0);
        }

        // --- Forward Movement ---
        float step = speed * Time.deltaTime;
        Vector3 ForwardTarget = new Vector3(otherGameObject.transform.position.x,
            this.gameObject.transform.position.y, TargetObject.transform.position.z);

        this.gameObject.transform.position = Vector3.MoveTowards(transform.position,
            ForwardTarget, step);
    }

    #region Input Helper Methods

    /// <summary>
    /// Checks if the player is on the ground based on Y position.
    /// </summary>
    private bool IsGrounded()
    {
        // Use groundCheckHeight variable
        return this.gameObject.transform.position.y < groundCheckHeight;
    }

    /// <summary>
    /// Returns true if the left input is triggered (keyboard or touch).
    /// </summary>
    private bool GetLeftInput()
    {
        // Fixed the original script's bug with redundant MouseButtonDown checks
        bool touch = Input.GetMouseButtonDown(0) && Input.mousePosition.x < Screen.width / 2 && Input.mousePosition.y < Screen.height / 2;

#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        return Input.GetKeyDown(leftControll) || touch;
#elif UNITY_ANDROID && !UNITY_EDITOR
        return touch;
#else
        return false;
#endif
    }

    /// <summary>
    /// Returns true if the right input is triggered (keyboard or touch).
    /// </summary>
    private bool GetRightInput()
    {
        bool touch = Input.GetMouseButtonDown(0) && Input.mousePosition.x > Screen.width / 2 && Input.mousePosition.y < Screen.height / 2;

#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        return Input.GetKeyDown(rightControll) || touch;
#elif UNITY_ANDROID && !UNITY_EDITOR
        return touch;
#else
        return false;
#endif
    }

    /// <summary>
    /// Returns true if the jump input is triggered (keyboard or touch).
    /// </summary>
    private bool GetJumpInput()
    {
        bool touch = Input.GetMouseButtonDown(0) && Input.mousePosition.y > Screen.height / 2;

#if UNITY_EDITOR || UNITY_STANDALONE_WIN
        return Input.GetKeyDown(jumpControll) || touch;
#elif UNITY_ANDROID && !UNITY_EDITOR
        return touch;
#else
        return false;
#endif
    }

    #endregion

    public void SetSpeed(float speedModifier)
    {
        speed += speedModifier;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Use CompareTag for better performance (avoids string allocation)
        if (other.CompareTag("middleLane") || other.CompareTag("leftLane") || other.CompareTag("rightLane"))
        {
            otherGameObject = other.gameObject;
        }

        if (other.CompareTag("invincible"))
        {
            // You cannot die for 5 seconds, no need for object pooling, only 1 particle system
            GameObject particles = Instantiate(PickUpParticles, other.gameObject.transform.position,
                other.gameObject.transform.rotation);
            other.gameObject.SetActive(false);

            // Use StartCoroutine instead of Invoke
            StartCoroutine(InvincibleCoroutine());
            
            Destroy(particles, particleDespawnTime); // Use variable
        }

        if (other.CompareTag("double_points"))
        {
            GameObject particles = Instantiate(PickUpParticles, other.gameObject.transform.position,
               other.gameObject.transform.rotation);
            Destroy(particles, particleDespawnTime); // Use variable
        }

        if (other.CompareTag("obstacle"))
        {
            if (!invinciblePowerUp)
            {
                isDead = true;
                scoreController.Dead(); // Use cached component
            }
        }

        if (other.CompareTag("obstacle_hole"))
        {
            isDead = true;
            scoreController.Dead(); // Use cached component
        }
    }

    /// <summary>
    /// Coroutine to handle the invincible power-up duration.
    /// This is cleaner than Invoke and stops automatically if the object is destroyed.
    /// </summary>
    private IEnumerator InvincibleCoroutine()
    {
        invinciblePowerUp = true;
        InvincibleParticles.SetActive(true);

        yield return new WaitForSeconds(invincibleDuration); // Use variable

        InvincibleParticles.SetActive(false);
        invinciblePowerUp = false;
    }
    
    // The old TurnOffInvincible() method is no longer needed.

    private void spawnPowerUp()
    {
        int RandomPowerUpPrefab = Random.Range(0, PowerUpPrefabs.Length);
        int RandomPosition = Random.Range(0, PowerUpPositions.Length);

        currentPowerUp = Instantiate(PowerUpPrefabs[RandomPowerUpPrefab],
                PowerUpPositions[RandomPosition].transform.position,
                Quaternion.identity);

        Destroy(currentPowerUp, powerUpDespawnTime); // Use variable
    }
}