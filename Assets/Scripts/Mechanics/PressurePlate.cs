using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Pressure plate that activates when an agent stands on it.
/// Uses trigger collider for detection.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class PressurePlate : MonoBehaviour
{
    [Header("Visual Settings")]
    [SerializeField] private Color inactiveColor = Color.gray;
    [SerializeField] private Color activeColor = Color.green;
    [SerializeField] private float pressedHeight = 0.05f;
    [SerializeField] private float unpressedHeight = 0.15f;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioClip activateSound;
    [SerializeField] private AudioClip deactivateSound;

    // Events
    public event Action<bool> OnStateChanged;

    // State
    public bool IsActive { get; private set; }
    [Header("Timing")]
    [SerializeField] private float activationHoldTime = 0.5f;

    // Track occupant hold times keyed by occupant root GameObject
    private Dictionary<GameObject, float> occupantHoldTimes = new Dictionary<GameObject, float>();

    // Components
    private Renderer plateRenderer;
    private AudioSource audioSource;
    private Vector3 originalPosition;
    private Material plateMaterial;

    private void Awake()
    {
        // Get or create renderer
        plateRenderer = GetComponent<Renderer>();
        if (plateRenderer == null)
        {
            plateRenderer = GetComponentInChildren<Renderer>();
        }

        // Create material instance to avoid modifying shared material
        if (plateRenderer != null)
        {
            plateMaterial = new Material(plateRenderer.material);
            plateRenderer.material = plateMaterial;
        }

        // Get or add audio source
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null && (activateSound != null || deactivateSound != null))
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        // Store original position for visual feedback
        originalPosition = transform.localPosition;

        // Ensure collider is trigger
        var collider = GetComponent<BoxCollider>();
        if (collider != null)
        {
            collider.isTrigger = true;
        }

        // Set initial visual state
        UpdateVisuals();
    }

    private void OnDestroy()
    {
        // Clean up material instance
        if (plateMaterial != null)
        {
            Destroy(plateMaterial);
        }
    }

    /// <summary>
    /// Called when a collider enters the trigger zone.
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (IsAgent(other))
        {
            GameObject root = other.transform.root.gameObject;
            if (!occupantHoldTimes.ContainsKey(root))
            {
                occupantHoldTimes[root] = 0f;
            }
        }
    }

    /// <summary>
    /// Called when a collider exits the trigger zone.
    /// </summary>
    private void OnTriggerExit(Collider other)
    {
        if (IsAgent(other))
        {
            GameObject root = other.transform.root.gameObject;
            if (occupantHoldTimes.ContainsKey(root))
            {
                occupantHoldTimes.Remove(root);
            }

            if (occupantHoldTimes.Count == 0)
            {
                Deactivate();
            }
        }
    }

    /// <summary>
    /// Checks if the collider belongs to an agent.
    /// </summary>
    private bool IsAgent(Collider other)
    {
        return other.GetComponent<CoopAgentVision>() != null || other.CompareTag("Agent");
    }

    /// <summary>
    /// Activates the pressure plate.
    /// </summary>
    private void Activate()
    {
        if (IsActive) return;

        IsActive = true;
        UpdateVisuals();
        PlaySound(activateSound);
        OnStateChanged?.Invoke(true);
    }

    /// <summary>
    /// Deactivates the pressure plate.
    /// </summary>
    private void Deactivate()
    {
        if (!IsActive) return;

        IsActive = false;
        UpdateVisuals();
        PlaySound(deactivateSound);
        OnStateChanged?.Invoke(false);
    }

    /// <summary>
    /// Updates visual appearance based on state.
    /// </summary>
    private void UpdateVisuals()
    {
        // Update color
        if (plateMaterial != null)
        {
            plateMaterial.color = IsActive ? activeColor : inactiveColor;
        }

        // Update height (pressed effect)
        Vector3 newPosition = new Vector3(transform.localPosition.x, IsActive ? pressedHeight : unpressedHeight, transform.localPosition.z);
        transform.localPosition = newPosition;
    }

    /// <summary>
    /// Plays a sound effect if available.
    /// </summary>
    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    /// <summary>
    /// Resets the plate to initial state.
    /// </summary>
    public void ResetPlate()
    {
        occupantHoldTimes.Clear();
        IsActive = false;
        UpdateVisuals();
    }

    private void Update()
    {
        // If already active, nothing to do (deactivation handled on exit)
        if (IsActive) return;

        if (occupantHoldTimes.Count == 0) return;

        var keys = new List<GameObject>(occupantHoldTimes.Keys);
        foreach (var go in keys)
        {
            occupantHoldTimes[go] += Time.deltaTime;
            if (occupantHoldTimes[go] >= activationHoldTime)
            {
                Activate();
                break;
            }
        }
    }

#if UNITY_EDITOR
    /// <summary>
    /// Debug visualization in Scene view.
    /// </summary>
    private void OnDrawGizmos()
    {
        Gizmos.color = IsActive ? Color.green : Color.gray;
        Gizmos.DrawWireCube(transform.position, new Vector3(2f, 0.2f, 2f));
    }
#endif
}
