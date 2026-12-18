using UnityEngine;

/// <summary>
/// Shared signal cycle for Master Canteen Square. North-south (Janpath) and east-west
/// (Station Road) alternate; each signal head only displays the phase.
/// </summary>
public class TrafficSignal : MonoBehaviour
{
    public const float Green = 14f, Amber = 3f, AllRed = 1.5f;
    public const float Cycle = 2 * (Green + Amber + AllRed);

    public bool northSouth;
    public Renderer red, amber, green;

    public enum Light { Red, Amber, Green }

    public static Light State(bool ns)
    {
        float t = Time.time % Cycle;
        float half = Green + Amber + AllRed;
        if (!ns) t = (t + half) % Cycle;
        if (t < Green) return Light.Green;
        if (t < Green + Amber) return Light.Amber;
        return Light.Red;
    }

    private void Update()
    {
        Light s = State(northSouth);
        Set(red, s == Light.Red, Color.red);
        Set(amber, s == Light.Amber, new Color(1f, 0.6f, 0f));
        Set(green, s == Light.Green, new Color(0.1f, 1f, 0.2f));
    }

    private static void Set(Renderer r, bool on, Color c)
    {
        if (r == null) return;
        r.sharedMaterial = on ? Build.Mat(c, 0.5f, 2.5f) : Build.Mat(c * 0.25f, 0.5f);
    }
}
