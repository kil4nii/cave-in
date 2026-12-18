using UnityEngine;

// Small helper to create a one-shot particle effect from a prefab.
// The particle prefabs use "Stop Action = Destroy", so they delete themselves when finished.
public static class Effects
{
    public static void Spawn(ParticleSystem prefab, Vector3 position)
    {
        if (prefab == null) return;
        Object.Instantiate(prefab, position, prefab.transform.rotation);
    }
}
