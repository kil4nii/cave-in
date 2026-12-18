using UnityEngine;

// Shakes the camera for a short time (feedback when rocks land or the player is hit).
public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance { get; private set; }

    Vector3 startPosition;
    float timer;
    float duration;
    float strength;

    void Awake()
    {
        Instance = this;
        startPosition = transform.localPosition;
    }

    public void Shake(float time, float amount)
    {
        if (amount < strength && timer > 0f) return;   // keep the bigger shake
        duration = time;
        timer = time;
        strength = amount;
    }

    void LateUpdate()
    {
        if (timer > 0f)
        {
            timer -= Time.deltaTime;
            float fade = Mathf.Clamp01(timer / duration);
            transform.localPosition = startPosition + Random.insideUnitSphere * strength * fade;
        }
        else
        {
            strength = 0f;
            transform.localPosition = startPosition;
        }
    }
}
