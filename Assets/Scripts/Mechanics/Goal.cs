using UnityEngine;
using System;

/// <summary>
/// Goal zone that triggers episode success when reached by an agent.
/// Should be placed behind the door.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Goal : MonoBehaviour
{
    [Header("Visual Settings")]
    [SerializeField] private Color goalColor = new Color(1f, 0.84f, 0f); // Gold
    [SerializeField] private bool pulseEffect = true;
    [SerializeField] private float pulseSpeed = 2f;
    [SerializeField] private float pulseIntensity = 0.3f;

    [Header("Particle Effect (Optional)")]
    [SerializeField] private ParticleSystem reachEffect;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioClip reachSound;

    // Events
    public event Action<CoopAgentVision> OnGoalReached;

    // Components
    private Renderer goalRenderer;
    private AudioSource audioSource;
    private Material goalMaterial;
    private Color baseEmissionColor;

    private void Awake()
    {
        goalRenderer = GetComponent<Renderer>();
        if (goalRenderer == null)
        {
            goalRenderer = GetComponentInChildren<Renderer>();
        }

        // Create material instance
        if (goalRenderer != null)
        {
            goalMaterial = new Material(goalRenderer.material);
            goalRenderer.material = goalMaterial;
            goalMaterial.color = goalColor;
            
            // Enable emission for glow effect
            goalMaterial.EnableKeyword("_EMISSION");
            baseEmissionColor = goalColor * 0.5f;
            goalMaterial.SetColor("_EmissionColor", baseEmissionColor);
        }

        // Setup audio
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null && reachSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        // Ensure collider is trigger
        var collider = GetComponent<Collider>();
        if (collider != null)
        {
            collider.isTrigger = true;
        }
    }

    private void Update()
    {
        if (pulseEffect && goalMaterial != null)
        {
            // Pulsing glow effect
            float pulse = (Mathf.Sin(Time.time * pulseSpeed) + 1f) / 2f;
            Color emissionColor = baseEmissionColor * (1f + pulse * pulseIntensity);
            goalMaterial.SetColor("_EmissionColor", emissionColor);
        }
    }

    private void OnDestroy()
    {
        if (goalMaterial != null)
        {
            Destroy(goalMaterial);
        }
    }

    /// <summary>
    /// Called when a collider enters the goal zone.
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        CoopAgentVision agent = other.GetComponent<CoopAgentVision>();
        if (agent != null)
        {
            HandleGoalReached(agent);
        }
        else if (other.CompareTag("Agent"))
        {
            // Fallback for tag-based detection
            agent = other.GetComponentInParent<CoopAgentVision>();
            if (agent != null)
            {
                HandleGoalReached(agent);
            }
        }
    }

    /// <summary>
    /// Handles goal reached logic.
    /// </summary>
    private void HandleGoalReached(CoopAgentVision agent)
    {
        // Play effects
        PlaySound();
        PlayParticleEffect();
        Debug.Log($"Agent reached the goal!");
        // Notify listeners
        OnGoalReached?.Invoke(agent);
    }

    /// <summary>
    /// Plays the reach sound if available.
    /// </summary>
    private void PlaySound()
    {
        if (audioSource != null && reachSound != null)
        {
            audioSource.PlayOneShot(reachSound);
        }
    }

    /// <summary>
    /// Plays particle effect if available.
    /// </summary>
    private void PlayParticleEffect()
    {
        if (reachEffect != null)
        {
            reachEffect.Play();
        }
    }

#if UNITY_EDITOR
    /// <summary>
    /// Debug visualization in Scene view.
    /// </summary>
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.84f, 0f, 0.5f);
        
        var collider = GetComponent<Collider>();
        if (collider != null)
        {
            if (collider is BoxCollider box)
            {
                Gizmos.DrawCube(transform.position + box.center, box.size);
                Gizmos.DrawWireCube(transform.position + box.center, box.size);
            }
            else if (collider is SphereCollider sphere)
            {
                Gizmos.DrawSphere(transform.position + sphere.center, sphere.radius);
                Gizmos.DrawWireSphere(transform.position + sphere.center, sphere.radius);
            }
        }
        else
        {
            Gizmos.DrawCube(transform.position, Vector3.one * 2f);
        }
    }
#endif
}
