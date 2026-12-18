using UnityEngine;

public enum PickupType { Gold, Heart }

// Used by both the Gold prefab and the Heart prefab (one reusable script, two prefabs).
// Falls to the floor, waits a few seconds (blinking before it disappears), and is collected
// with a TRIGGER collider: OnTriggerEnter fires when the player walks into it.
public class Pickup : MonoBehaviour
{
    public PickupType type = PickupType.Gold;
    public int value = 1;
    public float fallSpeed = 6f;
    public float restHeight = 0.4f;
    public float lifetimeOnGround = 4f;
    public ParticleSystem collectEffectPrefab;

    Renderer[] renderers;
    bool landed;
    float groundTimer;

    void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;

        if (!landed)
        {
            transform.position += Vector3.down * fallSpeed * gm.Danger * Time.deltaTime;
            if (transform.position.y <= restHeight)
            {
                transform.position = new Vector3(transform.position.x, restHeight, transform.position.z);
                landed = true;
                groundTimer = lifetimeOnGround;
            }
            return;
        }

        // On the ground: blink during the last second, then vanish
        groundTimer -= Time.deltaTime;
        bool visible = groundTimer > 1.2f || Mathf.Repeat(groundTimer, 0.2f) > 0.1f;
        foreach (Renderer r in renderers) r.enabled = visible;
        if (groundTimer <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        Player player = other.GetComponentInParent<Player>();
        if (player == null) return;
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;

        if (type == PickupType.Gold)
        {
            gm.AddGold(value);
            player.Flash(Color.yellow);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("Gold");
        }
        else
        {
            gm.AddLife();
            player.Flash(Color.green);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("Heart");
        }

        Effects.Spawn(collectEffectPrefab, transform.position);
        Destroy(gameObject);
    }
}
