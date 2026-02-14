using UnityEngine;
using System.Collections;

/// <summary>
/// Door that opens/closes based on puzzle state.
/// Controlled by PuzzleEnvironment when pressure plates are activated.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Door : MonoBehaviour
{
    [Header("Animation Settings")]
    [SerializeField] private DoorAnimationType animationType = DoorAnimationType.Slide;
    [SerializeField] private Vector3 openOffset = new Vector3(0f, 3f, 0f);
    [SerializeField] private float animationDuration = 0.5f;
    [SerializeField] private AnimationCurve animationCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Visual Settings")]
    [SerializeField] private Color closedColor = Color.red;
    [SerializeField] private Color openColor = Color.green;

    [Header("Audio (Optional)")]
    [SerializeField] private AudioClip openSound;
    [SerializeField] private AudioClip closeSound;

    // State
    public bool IsOpen { get; private set; }
    private bool isAnimating;

    // Components
    private Collider doorCollider;
    private Renderer doorRenderer;
    private AudioSource audioSource;
    private Material doorMaterial;

    // Animation
    private Vector3 closedPosition;
    private Vector3 openPosition;
    private Quaternion closedRotation;
    private Quaternion openRotation;
    private Coroutine animationCoroutine;

    public enum DoorAnimationType
    {
        Slide,
        Rotate,
        Scale
    }

    private void Awake()
    {
        doorCollider = GetComponent<Collider>();
        doorRenderer = GetComponent<Renderer>();
        
        if (doorRenderer == null)
        {
            doorRenderer = GetComponentInChildren<Renderer>();
        }

        // Create material instance
        if (doorRenderer != null)
        {
            doorMaterial = new Material(doorRenderer.material);
            doorRenderer.material = doorMaterial;
        }

        // Setup audio
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null && (openSound != null || closeSound != null))
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        // Store initial positions for animation
        closedPosition = transform.localPosition;
        closedRotation = transform.localRotation;
        
        openPosition = closedPosition + openOffset;
        openRotation = closedRotation * Quaternion.Euler(0f, 90f, 0f);

        UpdateVisuals();
    }

    private void OnDestroy()
    {
        if (doorMaterial != null)
        {
            Destroy(doorMaterial);
        }
    }

    /// <summary>
    /// Opens the door.
    /// </summary>
    public void Open()
    {
        if (IsOpen || isAnimating) return;

        IsOpen = true;
        PlaySound(openSound);

        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }
        animationCoroutine = StartCoroutine(AnimateDoor(true));
    }

    /// <summary>
    /// Closes the door.
    /// </summary>
    public void Close()
    {
        if (!IsOpen || isAnimating) return;

        IsOpen = false;
        PlaySound(closeSound);

        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }
        animationCoroutine = StartCoroutine(AnimateDoor(false));
    }

    /// <summary>
    /// Animates the door opening or closing.
    /// </summary>
    private IEnumerator AnimateDoor(bool opening)
    {
        isAnimating = true;

        Vector3 startPos = transform.localPosition;
        Vector3 endPos = opening ? openPosition : closedPosition;

        Quaternion startRot = transform.localRotation;
        Quaternion endRot = opening ? openRotation : closedRotation;

        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;
            float t = animationCurve.Evaluate(elapsed / animationDuration);

            switch (animationType)
            {
                case DoorAnimationType.Slide:
                    transform.localPosition = Vector3.Lerp(startPos, endPos, t);
                    break;

                case DoorAnimationType.Rotate:
                    transform.localRotation = Quaternion.Lerp(startRot, endRot, t);
                    break;

                case DoorAnimationType.Scale:
                    float scale = opening ? Mathf.Lerp(1f, 0f, t) : Mathf.Lerp(0f, 1f, t);
                    transform.localScale = new Vector3(1f, scale, 1f);
                    break;
            }

            yield return null;
        }

        // Ensure final position
        switch (animationType)
        {
            case DoorAnimationType.Slide:
                transform.localPosition = endPos;
                break;
            case DoorAnimationType.Rotate:
                transform.localRotation = endRot;
                break;
            case DoorAnimationType.Scale:
                transform.localScale = opening ? Vector3.zero : Vector3.one;
                break;
        }

        // Update collider state
        if (doorCollider != null)
        {
            doorCollider.enabled = !opening;
        }

        UpdateVisuals();
        isAnimating = false;
    }

    /// <summary>
    /// Updates visual appearance based on state.
    /// </summary>
    private void UpdateVisuals()
    {
        if (doorMaterial != null)
        {
            doorMaterial.color = IsOpen ? openColor : closedColor;
        }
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
    /// Instantly resets door to closed state without animation.
    /// </summary>
    public void ResetDoor()
    {
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }

        IsOpen = false;
        isAnimating = false;
        transform.localPosition = closedPosition;
        transform.localRotation = closedRotation;
        transform.localScale = Vector3.one;

        if (doorCollider != null)
        {
            doorCollider.enabled = true;
        }

        UpdateVisuals();
    }

    /// <summary>
    /// Updates the closed/open position references after the door has been moved.
    /// Call this when domain randomization repositions the door.
    /// </summary>
    public void ResetPositionReference()
    {
        // Stop any ongoing animation
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }

        // Update position references based on current position
        closedPosition = transform.localPosition;
        openPosition = closedPosition + openOffset;
        closedRotation = transform.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0f, 90f, 0f);

        // Force to closed state
        IsOpen = false;
        isAnimating = false;
        transform.localScale = Vector3.one;

        if (doorCollider != null)
        {
            doorCollider.enabled = true;
        }

        UpdateVisuals();
    }

#if UNITY_EDITOR
    /// <summary>
    /// Debug visualization in Scene view.
    /// </summary>
    private void OnDrawGizmos()
    {
        Gizmos.color = IsOpen ? Color.green : Color.red;
        Gizmos.DrawWireCube(transform.position, new Vector3(4f, 3f, 0.5f));

        // Show open position
        Gizmos.color = Color.cyan;
        Vector3 openPreview = Application.isPlaying ? openPosition : transform.localPosition + openOffset;
        Gizmos.DrawWireCube(transform.parent != null ? transform.parent.TransformPoint(openPreview) : openPreview, new Vector3(4f, 3f, 0.5f));
    }
#endif
}
