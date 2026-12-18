using UnityEngine;

// Makes a torch light flicker using Perlin noise (smooth random values).
[RequireComponent(typeof(Light))]
public class TorchFlicker : MonoBehaviour
{
    public float baseIntensity = 3f;
    public float flickerAmount = 1f;
    public float flickerSpeed = 6f;

    Light torchLight;
    float seed;

    void Awake()
    {
        torchLight = GetComponent<Light>();
        seed = Random.value * 100f;
    }

    void Update()
    {
        float noise = Mathf.PerlinNoise(seed, Time.time * flickerSpeed);
        torchLight.intensity = baseIntensity + (noise - 0.5f) * 2f * flickerAmount;
    }
}
