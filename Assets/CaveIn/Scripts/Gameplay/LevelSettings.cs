using UnityEngine;

// Put one of these in every level scene. It describes how hard the level is.
// The GameManager finds it when the scene loads; the Spawner and UI read from it.
// Changing these numbers in the Inspector is how Level 1, 2 and 3 are made different.
public class LevelSettings : MonoBehaviour
{
    [Header("Info")]
    public string levelName = "Level 1";
    public string subtitle = "The Upper Tunnels";
    public float duration = 30f;              // seconds to survive to clear the level

    [Header("Falling rocks")]
    public float rockInterval = 0.9f;         // seconds between rocks (divided by danger)
    public float rockFallSpeed = 6f;          // multiplied by danger

    [Header("Pickups")]
    [Range(0f, 1f)] public float goldChance = 0.4f;    // chance a rock comes with a gold bar
    [Range(0f, 1f)] public float heartChance = 0f;     // chance a rock comes with an extra life

    [Header("Rolling boulders (0 = off)")]
    public float boulderInterval = 0f;
    public float boulderSpeed = 5f;

    [Header("Greed / difficulty curve")]
    public float startDanger = 1f;
    public float dangerPerSecond = 0.025f;
    public float dangerPerGold = 0.06f;

    [Header("Play area (half size)")]
    public Vector2 areaHalfSize = new Vector2(8f, 5f);
}
