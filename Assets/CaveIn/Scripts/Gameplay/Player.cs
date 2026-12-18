using UnityEngine;
using UnityEngine.InputSystem;

// The miner. Moves with a Rigidbody (physics), so walls and pillars block it.
// Drives the Animator ("Speed" parameter switches between Idle and Run animations).
[RequireComponent(typeof(Rigidbody))]
public class Player : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 6f;
    public float turnSpeed = 720f;            // degrees per second

    [Header("Damage")]
    public float invulnerableTime = 1f;       // can't be hit again right after a hit (fairness)

    [Header("References")]
    public Animator animator;                 // on the "Visual" child
    public Renderer bodyRenderer;             // flashes red / yellow

    static readonly int SpeedParam = Animator.StringToHash("Speed");

    Rigidbody rb;
    Renderer[] allRenderers;
    Color normalColor;
    Vector3 input;
    float invulnerableTimer;
    float flashTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        allRenderers = GetComponentsInChildren<Renderer>();
        normalColor = bodyRenderer.material.color;
    }

    bool CanMove => GameManager.Instance != null && GameManager.Instance.State == GameState.Playing;

    void Update()
    {
        input = CanMove ? ReadInput() : Vector3.zero;
        animator.SetFloat(SpeedParam, input.magnitude);

        // Feedback: return to normal colour after a flash
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f) bodyRenderer.material.color = normalColor;
        }

        // Feedback: blink while invulnerable after a hit
        if (invulnerableTimer > 0f)
        {
            invulnerableTimer -= Time.deltaTime;
            bool visible = invulnerableTimer <= 0f || Mathf.Repeat(invulnerableTimer, 0.2f) > 0.1f;
            foreach (Renderer r in allRenderers) r.enabled = visible;
        }
    }

    // Physics code goes in FixedUpdate
    void FixedUpdate()
    {
        Vector3 velocity = input * moveSpeed;
        velocity.y = rb.linearVelocity.y;      // keep gravity
        rb.linearVelocity = velocity;

        if (input.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(input);
            rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, target, turnSpeed * Time.fixedDeltaTime));
        }
    }

    static Vector3 ReadInput()
    {
        Keyboard k = Keyboard.current;
        if (k == null) return Vector3.zero;
        float x = 0f, z = 0f;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
        if (k.sKey.isPressed || k.downArrowKey.isPressed) z -= 1f;
        if (k.wKey.isPressed || k.upArrowKey.isPressed) z += 1f;
        return new Vector3(x, 0f, z).normalized;
    }

    // Called by Rock and Boulder when they collide with the player. Returns true if damage was taken.
    public bool TakeHit()
    {
        if (!CanMove || invulnerableTimer > 0f) return false;

        invulnerableTimer = invulnerableTime;
        Flash(Color.red);
        GameManager.Instance.PlayerHit();
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("Hit");
        if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.3f, 0.3f);
        return true;
    }

    public void Flash(Color color)
    {
        bodyRenderer.material.color = color;
        flashTimer = 0.2f;
    }
}
