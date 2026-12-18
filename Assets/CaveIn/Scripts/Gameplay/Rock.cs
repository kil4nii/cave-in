using UnityEngine;

// A falling rock (prefab). Uses a Rigidbody + collider so Unity's physics reports collisions.
// OnCollisionEnter: hit the player -> damage. Hit the floor/pillar -> dust particles + sound.
[RequireComponent(typeof(Rigidbody))]
public class Rock : MonoBehaviour
{
    public float fallSpeed = 6f;               // set by the Spawner from LevelSettings
    public ParticleSystem dustEffectPrefab;    // played when it lands
    public ParticleSystem hitEffectPrefab;     // played when it hits the player

    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;   // constant, readable fall speed instead of gravity acceleration
    }

    void FixedUpdate()
    {
        float danger = GameManager.Instance != null ? GameManager.Instance.Danger : 1f;
        rb.linearVelocity = Vector3.down * fallSpeed * danger;   // speed grows with danger (greed)
    }

    void OnCollisionEnter(Collision collision)
    {
        Player player = collision.collider.GetComponentInParent<Player>();
        if (player != null)
        {
            if (player.TakeHit()) Effects.Spawn(hitEffectPrefab, transform.position);
        }
        else
        {
            Effects.Spawn(dustEffectPrefab, transform.position + Vector3.down * 0.4f);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("RockLand");
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.1f, 0.06f);
        }
        Destroy(gameObject);
    }
}
