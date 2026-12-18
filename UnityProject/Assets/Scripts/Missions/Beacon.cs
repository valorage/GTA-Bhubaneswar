using UnityEngine;

/// <summary>Glowing pulsing marker (mission start points, destinations, pickups).</summary>
public class Beacon : MonoBehaviour
{
    private Transform ring, column;
    private float t;

    public static Beacon Create(Vector3 pos, Color color, float radius = 1.2f)
    {
        var go = new GameObject("Beacon");
        go.transform.position = pos;
        var b = go.AddComponent<Beacon>();
        Color glow = new Color(color.r, color.g, color.b, 1f);
        b.ring = Build.Prim(PrimitiveType.Cylinder, "Ring", go.transform, new Vector3(0, 0.06f, 0), new Vector3(radius * 2, 0.03f, radius * 2), Build.Mat(glow, 0.5f, 1.5f)).transform;
        b.column = Build.Prim(PrimitiveType.Cylinder, "Column", go.transform, new Vector3(0, 2.5f, 0), new Vector3(0.25f, 2.5f, 0.25f), Build.Mat(glow, 0.5f, 2f)).transform;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point; l.color = glow; l.range = 6f; l.intensity = 1.5f;
        return b;
    }

    private void Update()
    {
        t += Time.deltaTime;
        float k = 1f + Mathf.Sin(t * 3f) * 0.12f;
        ring.localScale = new Vector3(2.4f * k, 0.03f, 2.4f * k);
        column.localRotation = Quaternion.Euler(0, t * 90f, 0);
    }
}
