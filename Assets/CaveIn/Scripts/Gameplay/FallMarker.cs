using UnityEngine;

// Shows a circle on the floor where a falling object will land (from the midterm).
// The circle grows as the object gets closer, so the player can see how much time is left.
public class FallMarker : MonoBehaviour
{
    public GameObject markerPrefab;
    public Color color = Color.red;
    public float minSize = 0.3f;
    public float maxSize = 1.4f;
    public float groundY = 0.4f;

    GameObject marker;
    float startY;

    void Start()
    {
        startY = transform.position.y;
        Vector3 floorPosition = new Vector3(transform.position.x, 0.02f, transform.position.z);
        marker = Instantiate(markerPrefab, floorPosition, Quaternion.identity);
        marker.GetComponent<Renderer>().material.color = color;
        SetSize(minSize);
    }

    void Update()
    {
        if (marker == null) return;
        float progress = Mathf.InverseLerp(startY, groundY, transform.position.y);  // 0 = just dropped, 1 = landing
        SetSize(Mathf.Lerp(minSize, maxSize, progress));
        if (progress >= 1f) Destroy(marker);
    }

    void SetSize(float size)
    {
        marker.transform.localScale = new Vector3(size, 0.01f, size);
    }

    void OnDestroy()
    {
        if (marker != null) Destroy(marker);
    }
}
