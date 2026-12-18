using UnityEngine;

// Instantiates PREFABS: rocks from above, gold / hearts next to rocks (risk vs reward),
// and rolling boulders from the sides when the level allows it.
// Everything spawned becomes a child of the Spawner so it can be cleared in one go.
public class Spawner : MonoBehaviour
{
    [Header("Prefabs")]
    public Rock rockPrefab;
    public Pickup goldPrefab;
    public Pickup heartPrefab;
    public Boulder boulderPrefab;

    public float spawnHeight = 12f;

    float rockTimer = 1f;
    float boulderTimer = 3f;

    void Start()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged += HandleStateChanged;
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged -= HandleStateChanged;
    }

    void HandleStateChanged(GameState state)
    {
        // Level cleared or player buried: remove everything that is still falling
        if (state == GameState.LevelComplete || state == GameState.GameOver)
        {
            foreach (Transform child in transform) Destroy(child.gameObject);
        }
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;
        LevelSettings level = gm.Level;

        rockTimer -= Time.deltaTime;
        if (rockTimer <= 0f)
        {
            rockTimer = level.rockInterval / gm.Danger;   // higher danger = more rocks
            SpawnRockGroup(level);
        }

        if (level.boulderInterval > 0f)
        {
            boulderTimer -= Time.deltaTime;
            if (boulderTimer <= 0f)
            {
                boulderTimer = level.boulderInterval;
                SpawnBoulder(level);
            }
        }
    }

    void SpawnRockGroup(LevelSettings level)
    {
        Vector2 area = level.areaHalfSize;
        Vector3 rockPosition = new Vector3(Random.Range(-area.x, area.x), spawnHeight, Random.Range(-area.y, area.y));

        Rock rock = Instantiate(rockPrefab, rockPosition, Random.rotation, transform);
        rock.fallSpeed = level.rockFallSpeed;

        // Gold lands right next to the rock, so grabbing it is risky
        if (Random.value < level.goldChance) SpawnPickup(goldPrefab, rockPosition, area);
        else if (Random.value < level.heartChance) SpawnPickup(heartPrefab, rockPosition, area);
    }

    void SpawnPickup(Pickup prefab, Vector3 rockPosition, Vector2 area)
    {
        Vector2 offset = Random.insideUnitCircle.normalized * 1.4f;
        Vector3 position = rockPosition + new Vector3(offset.x, 0f, offset.y);
        position.x = Mathf.Clamp(position.x, -area.x, area.x);
        position.z = Mathf.Clamp(position.z, -area.y, area.y);
        Instantiate(prefab, position, Quaternion.identity, transform);
    }

    void SpawnBoulder(LevelSettings level)
    {
        // Start on the left or right edge and roll across the cave
        float side = Random.value < 0.5f ? -1f : 1f;
        Vector3 position = new Vector3(side * (level.areaHalfSize.x - 0.2f), 0.8f, Random.Range(-level.areaHalfSize.y, level.areaHalfSize.y));
        Boulder boulder = Instantiate(boulderPrefab, position, Quaternion.identity, transform);
        boulder.Launch(new Vector3(-side * level.boulderSpeed, 0f, 0f));
    }
}
