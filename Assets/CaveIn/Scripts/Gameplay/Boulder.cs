using UnityEngine;

// A rolling boulder (Level 3). It is pushed once by the Spawner and then real physics
// (gravity, friction, bouncing off pillars) does the rest.
[RequireComponent(typeof(Rigidbody))]
public class Boulder : MonoBehaviour
{
    public float maxLifetime = 8f;
    public ParticleSystem breakEffectPrefab;
    public ParticleSystem hitEffectPrefab;

    Rigidbody rb;
    float age;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void Launch(Vector3 velocity)
    {
        rb.linearVelocity = velocity;
        // spin it in the direction it rolls so it looks right from the first frame
        rb.angularVelocity = Vector3.Cross(Vector3.up, velocity.normalized) * velocity.magnitude * 1.5f;
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("Boulder");
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age > maxLifetime) Break();
    }

    void OnCollisionEnter(Collision collision)
    {
        Player player = collision.collider.GetComponentInParent<Player>();
        if (player != null)
        {
            if (player.TakeHit()) Effects.Spawn(hitEffectPrefab, transform.position);
            Break();
        }
        else if (collision.collider.CompareTag("Wall") && age > 0.5f)
        {
            Break();
        }
    }

    void Break()
    {
        Effects.Spawn(breakEffectPrefab, transform.position);
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("RockLand");
        Destroy(gameObject);
    }
}
