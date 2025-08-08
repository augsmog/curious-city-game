using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CuriousCityAutomated.Gameplay.Interactions;  // ADD THIS LINE
using CuriousCityAutomated.Analytics;

namespace CuriousCityAutomated.Characters
{
/// <summary>
/// First-person player controller for exploration scenes.
/// Handles movement, camera control, and interaction with game objects.
/// Optimized for educational exploration gameplay.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed = 3f;
    public float runSpeed = 6f;
    public float jumpHeight = 1.2f;
    public float gravity = -9.81f;
    public float groundCheckDistance = 0.2f;
    public LayerMask groundMask;
    
    [Header("Mouse Look")]
    public float mouseSensitivity = 100f;
    public float xRotationClamp = 80f;
    public bool invertY = false;
    public Transform cameraTransform;
    
    [Header("Interaction")]
    public float interactionRange = 3f;
    public LayerMask interactableMask;
    public KeyCode interactKey = KeyCode.E;
    public KeyCode alternateInteractKey = KeyCode.Space;
    
    [Header("UI Elements")]
    public GameObject interactionPrompt;
    public TextMeshProUGUI interactionText;
    public Image crosshair;
    public Color interactableCrosshairColor = Color.yellow;
    public Color defaultCrosshairColor = Color.white;
    
    [Header("Audio")]
    public AudioSource footstepAudioSource;
    public List<AudioClip> footstepSounds;
    public float footstepInterval = 0.5f;
    
    [Header("Movement Constraints")]
    public bool canMove = true;
    public bool canLook = true;
    public bool canJump = true;
    public bool canRun = true;
    
    // Private variables
    private CharacterController controller;
    private Vector3 velocity;
    private bool isGrounded;
    private float xRotation = 0f;
    private GameObject currentInteractable;
    private Camera playerCamera;
    private float footstepTimer;
    private bool isMoving;
    private bool isRunning;
    
    // Input tracking for learning analytics
    private Vector2 lastMovementInput;
    private float totalMovementTime;
    private int interactionAttempts;
    private LearningStyleTracker learningTracker;
    
    // Enhanced behavioral tracking variables
    private Queue<Vector3> explorationHistory;
    private const int explorationHistorySize = 20;
    private const float systematicThreshold = 5f;
    private float lastInteractionOpportunity;
    private float hoverTime;
    private bool hasLoggedHesitation;
    
    private void Start()
    {
        InitializeController();
    }
    
    private void InitializeController()
    {
        // Get required components
        controller = GetComponent<CharacterController>();
        
        if (cameraTransform == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera != null)
                cameraTransform = playerCamera.transform;
        }
        
        // Get learning tracker for analytics
        learningTracker = FindFirstObjectByType<LearningStyleTracker>();
        
        // Initialize exploration tracking
        explorationHistory = new Queue<Vector3>();
        
        // Lock cursor for first-person gameplay
        Cursor.lockState = CursorLockMode.Locked;
        
        // Set up audio
        if (footstepAudioSource == null)
        {
            footstepAudioSource = gameObject.AddComponent<AudioSource>();
            footstepAudioSource.spatialBlend = 0f; // 2D sound
            footstepAudioSource.volume = 0.3f;
        }
        
        // Initialize UI
        if (interactionPrompt)
        {
            interactionPrompt.SetActive(false);
        }
        
        if (crosshair)
        {
            crosshair.color = defaultCrosshairColor;
        }
    }
    
    private void Update()
    {
        if (!enabled) return;
        
        HandleGroundCheck();
        HandleMovement();
        HandleMouseLook();
        HandleInteraction();
        HandleAudio();
        TrackBehavior();
    }
    
    private void HandleGroundCheck()
    {
        // Check if grounded
        Vector3 spherePosition = transform.position - new Vector3(0, controller.height / 2 - controller.radius + groundCheckDistance, 0);
        isGrounded = Physics.CheckSphere(spherePosition, controller.radius, groundMask);
        
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f; // Small downward force to stay grounded
        }
    }
    
    private void HandleMovement()
    {
        if (!canMove) return;
        
        // Get input
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        
        lastMovementInput = new Vector2(x, z);
        isMoving = lastMovementInput.magnitude > 0.1f;
        
        // Determine if running
        isRunning = canRun && Input.GetKey(KeyCode.LeftShift) && isMoving;
        
        // Calculate movement
        Vector3 move = transform.right * x + transform.forward * z;
        float currentSpeed = isRunning ? runSpeed : walkSpeed;
        
        controller.Move(move * currentSpeed * Time.deltaTime);
        
        // Handle jumping
        if (canJump && Input.GetButtonDown("Jump") && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            
            // Track jumping behavior for kinesthetic learning style
            if (learningTracker)
            {
                learningTracker.LogInteractionPattern("jump_action", 0f);
            }
        }
        
        // Apply gravity
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
        
        // Track movement time
        if (isMoving)
        {
            totalMovementTime += Time.deltaTime;
        }
    }
    
    private void HandleMouseLook()
    {
        if (!canLook) return;
        
        // Get mouse input
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;
        
        if (invertY)
            mouseY = -mouseY;
        
        // Rotate camera vertically
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -xRotationClamp, xRotationClamp);
        
        if (cameraTransform)
        {
            cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        }
        
        // Rotate player horizontally
        transform.Rotate(Vector3.up * mouseX);
    }
    
    private void HandleInteraction()
    {
        // Raycast for interactables
        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        RaycastHit hit;
        
        GameObject newInteractable = null;
        
        if (Physics.Raycast(ray, out hit, interactionRange, interactableMask))
        {
            var interactable = hit.collider.GetComponent<IInteractable>();
            if (interactable != null)
            {
                newInteractable = hit.collider.gameObject;
            }
        }
        
        // Update current interactable
        if (newInteractable != currentInteractable)
        {
            if (currentInteractable != null)
            {
                OnInteractableExit(currentInteractable);
            }
            
            currentInteractable = newInteractable;
            
            if (currentInteractable != null)
            {
                OnInteractableEnter(currentInteractable);
            }
        }
        
        // Handle interaction input
        if (currentInteractable != null && (Input.GetKeyDown(interactKey) || Input.GetKeyDown(alternateInteractKey)))
        {
            InteractWithObject(currentInteractable);
        }
        
        // Update UI
        UpdateInteractionUI();
    }
    
    private void OnInteractableEnter(GameObject interactable)
    {
        // Record interaction opportunity time for response analysis
        lastInteractionOpportunity = Time.time;
        
        // Show interaction prompt
        if (interactionPrompt)
        {
            interactionPrompt.SetActive(true);
        }
        
        // Update interaction text
        var interactableComponent = interactable.GetComponent<IInteractable>();
        if (interactableComponent != null && interactionText)
        {
            interactionText.text = interactableComponent.GetInteractionPrompt();
        }
        
        // Change crosshair color
        if (crosshair)
        {
            crosshair.color = interactableCrosshairColor;
        }
        
        // Track visual inspection behavior
        if (learningTracker)
        {
            learningTracker.LogInteractionPattern("visual_inspection", 0f);
        }
    }
    
    private void OnInteractableExit(GameObject interactable)
    {
        // Hide interaction prompt
        if (interactionPrompt)
        {
            interactionPrompt.SetActive(false);
        }
        
        // Reset crosshair color
        if (crosshair)
        {
            crosshair.color = defaultCrosshairColor;
        }
    }
    
    private void InteractWithObject(GameObject interactable)
    {
        var interactableComponent = interactable.GetComponent<IInteractable>();
        if (interactableComponent != null)
        {
            interactableComponent.Interact(this);
            interactionAttempts++;
            
            // Track interaction pattern
            if (learningTracker)
            {
                string interactionType = interactableComponent.GetInteractionType();
                learningTracker.LogInteractionPattern(interactionType, 0f);
            }
        }
    }
    
    private void UpdateInteractionUI()
    {
        // Update interaction prompt position if needed
        if (interactionPrompt && interactionPrompt.activeInHierarchy)
        {
            // Keep prompt centered or position relative to crosshair
        }
    }
    
    private void HandleAudio()
    {
        // Footstep audio
        if (isMoving && isGrounded)
        {
            footstepTimer += Time.deltaTime;
            
            float currentInterval = isRunning ? footstepInterval * 0.7f : footstepInterval;
            
            if (footstepTimer >= currentInterval)
            {
                PlayFootstepSound();
                footstepTimer = 0f;
            }
        }
        else
        {
            footstepTimer = 0f;
        }
    }
    
    private void PlayFootstepSound()
    {
        if (footstepAudioSource && footstepSounds.Count > 0)
        {
            var randomClip = footstepSounds[Random.Range(0, footstepSounds.Count)];
            footstepAudioSource.pitch = Random.Range(0.9f, 1.1f);
            footstepAudioSource.PlayOneShot(randomClip);
        }
    }
    
    private void TrackBehavior()
    {
        // Comprehensive behavioral tracking for learning analytics
        if (learningTracker)
        {
            // Track movement patterns
            if (isMoving)
            {
                Vector3 worldMovement = transform.right * lastMovementInput.x + transform.forward * lastMovementInput.y;
                float currentSpeed = isRunning ? runSpeed : walkSpeed;
                string movementType = DetermineMovementType();
                
                learningTracker.LogMovementBehavior(worldMovement, currentSpeed, movementType);
                
                // Track movement decision patterns
                if (Input.GetKeyDown(KeyCode.LeftShift) && canRun)
                {
                    learningTracker.LogDecision("movement_speed", "run", 0.1f, new List<string> {"walk", "run"});
                }
            }
            
            // Track camera behavior and visual attention
            TrackCameraBehavior();
            
            // Track interaction attempts and focus patterns
            TrackInteractionBehavior();
            
            // Track exploration vs goal-directed behavior
            TrackExplorationPatterns();
        }
    }
    
    private void TrackCameraBehavior()
    {
        if (cameraTransform && learningTracker)
        {
            Vector3 cameraDirection = cameraTransform.forward;
            
            // Detect what the player is looking at
            RaycastHit hit;
            string focusTarget = "environment";
            
            if (Physics.Raycast(cameraTransform.position, cameraDirection, out hit, 50f))
            {
                focusTarget = DetermineFocusTarget(hit.collider.gameObject);
            }
            
            learningTracker.LogCameraBehavior(cameraDirection, Time.deltaTime, focusTarget);
            
            // Track rapid camera movements (scanning behavior)
            float cameraMovementSpeed = Mathf.Abs(Input.GetAxis("Mouse X")) + Mathf.Abs(Input.GetAxis("Mouse Y"));
            if (cameraMovementSpeed > 5f)
            {
                learningTracker.LogDetailedEvent("rapid_scanning", "Fast camera movement detected", "visual_exploration",
                    new Dictionary<string, object>
                    {
                        {"camera_speed", cameraMovementSpeed},
                        {"scan_direction", new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"))}
                    });
            }
        }
    }
    
    private void TrackInteractionBehavior()
    {
        // Track interaction attempts and response times
        if (Input.GetKeyDown(interactKey) || Input.GetKeyDown(alternateInteractKey))
        {
            float responseTime = Time.time - lastInteractionOpportunity;
            string interactionContext = currentInteractable ? "valid_target" : "no_target";
            
            learningTracker.LogDetailedEvent("interaction_attempt", $"Player attempted interaction", interactionContext,
                new Dictionary<string, object>
                {
                    {"response_time", responseTime},
                    {"has_target", currentInteractable != null},
                    {"interaction_key", Input.GetKeyDown(interactKey) ? "primary" : "alternate"}
                });
            
            // Track reaction time to interaction opportunities
            if (currentInteractable != null && lastInteractionOpportunity > 0)
            {
                learningTracker.LogDecision("interaction_timing", "interact", responseTime,
                    new List<string> {"wait", "interact", "ignore"});
            }
        }
        
        // Track hesitation patterns (hovering over interactables)
        if (currentInteractable != null)
        {
            hoverTime += Time.deltaTime;
            
            if (hoverTime > 2f && !hasLoggedHesitation)
            {
                learningTracker.LogDetailedEvent("interaction_hesitation", "Extended hover over interactable", "decision_making",
                    new Dictionary<string, object>
                    {
                        {"hover_duration", hoverTime},
                        {"interactable_type", currentInteractable.GetComponent<IInteractable>()?.GetInteractionType()}
                    });
                hasLoggedHesitation = true;
            }
        }
        else
        {
            hoverTime = 0f;
            hasLoggedHesitation = false;
        }
    }
    
    private void TrackExplorationPatterns()
    {
        // Track systematic vs exploratory movement patterns
        explorationHistory.Enqueue(transform.position);
        if (explorationHistory.Count > explorationHistorySize)
        {
            explorationHistory.Dequeue();
        }
        
        if (explorationHistory.Count >= explorationHistorySize)
        {
            float explorationVariance = CalculateExplorationVariance();
            bool isSystematicExploration = explorationVariance < systematicThreshold;
            
            string explorationType = isSystematicExploration ? "systematic" : "exploratory";
            
            learningTracker.LogDetailedEvent("exploration_pattern", $"{explorationType} exploration detected", "navigation",
                new Dictionary<string, object>
                {
                    {"exploration_variance", explorationVariance},
                    {"is_systematic", isSystematicExploration},
                    {"position_history_size", explorationHistory.Count}
                });
        }
        
        // Track backtracking behavior
        DetectBacktracking();
    }
    
    private string DetermineMovementType()
    {
        float movementMagnitude = lastMovementInput.magnitude;
        
        if (movementMagnitude > 0.9f)
        {
            if (isRunning) return "active_running";
            return "confident_walking";
        }
        else if (movementMagnitude > 0.3f)
        {
            return "careful_movement";
        }
        else
        {
            return "hesitant_movement";
        }
    }
    
    private string DetermineFocusTarget(GameObject target)
    {
        // Analyze what type of object the player is looking at
        if (target.GetComponent<IInteractable>() != null)
        {
            return $"interactable_{target.GetComponent<IInteractable>().GetInteractionType()}";
        }
        else if (target.CompareTag("Puzzle"))
        {
            return "puzzle_element";
        }
        else if (target.CompareTag("Character"))
        {
            return $"character_{target.name}";
        }
        else if (target.GetComponent<Renderer>() != null)
        {
            if (target.name.ToLower().Contains("text") || target.name.ToLower().Contains("sign"))
            {
                return "text_element";
            }
            else if (target.name.ToLower().Contains("art") || target.name.ToLower().Contains("decoration"))
            {
                return "visual_art";
            }
        }
        
        return "environment";
    }
    
    private float CalculateExplorationVariance()
    {
        if (explorationHistory.Count < 3) return 0f;
        
        var positions = explorationHistory.ToArray();
        Vector3 center = Vector3.zero;
        
        // Calculate centroid
        foreach (var pos in positions)
        {
            center += pos;
        }
        center /= positions.Length;
        
        // Calculate variance from center
        float totalVariance = 0f;
        foreach (var pos in positions)
        {
            totalVariance += Vector3.Distance(pos, center);
        }
        
        return totalVariance / positions.Length;
    }
    
    private void DetectBacktracking()
    {
        if (explorationHistory.Count < 5) return;
        
        var positions = explorationHistory.ToArray();
        var currentPos = positions[positions.Length - 1];
        
        // Check if current position is close to a previous position
        for (int i = 0; i < positions.Length - 3; i++)
        {
            if (Vector3.Distance(currentPos, positions[i]) < 2f)
            {
                learningTracker.LogDetailedEvent("backtracking_detected", "Player returned to previous location", "navigation",
                    new Dictionary<string, object>
                    {
                        {"return_distance", Vector3.Distance(currentPos, positions[i])},
                        {"steps_since_last_visit", positions.Length - 1 - i}
                    });
                break;
            }
        }
    }
    
    // Public API for external control
    public void SetMovementEnabled(bool enabled)
    {
        canMove = enabled;
    }
    
    public void SetLookEnabled(bool enabled)
    {
        canLook = enabled;
    }
    
    public void SetControlsEnabled(bool move, bool look, bool jump, bool run)
    {
        canMove = move;
        canLook = look;
        canJump = jump;
        canRun = run;
    }
    
    public void TeleportTo(Vector3 position, Vector3 eulerAngles)
    {
        // Disable controller temporarily
        controller.enabled = false;
        
        // Set position and rotation
        transform.position = position;
        transform.eulerAngles = new Vector3(0, eulerAngles.y, 0);
        
        // Set camera rotation
        if (cameraTransform)
        {
            xRotation = eulerAngles.x;
            cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        }
        
        // Re-enable controller
        controller.enabled = true;
        
        // Reset velocity
        velocity = Vector3.zero;
    }
    
    public void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
    }
    
    public Vector3 GetMovementInput()
    {
        return new Vector3(lastMovementInput.x, 0, lastMovementInput.y);
    }
    
    public bool IsMoving()
    {
        return isMoving;
    }
    
    public bool IsRunning()
    {
        return isRunning;
    }
    
    public float GetTotalMovementTime()
    {
        return totalMovementTime;
    }
    
    public int GetInteractionAttempts()
    {
        return interactionAttempts;
    }
    
    // Handle escape key for puzzle exit or menu
    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
        {
            Cursor.lockState = CursorLockMode.Locked;
        }
    }
    
    private void OnDestroy()
    {
        // Unlock cursor when destroyed
        Cursor.lockState = CursorLockMode.None;
    }
}
}