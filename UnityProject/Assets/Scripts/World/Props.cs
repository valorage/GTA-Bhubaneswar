using UnityEngine;

/// <summary>Trees, lamps, poles, signals, cows and other street props.</summary>
public static class Props
{
    public static float TextSize(float metres) => metres * 10f / 64f;

    public static void Tree(Transform parent, Vector3 p, System.Random rng, float scale = 1f)
    {
        float s = scale * (0.85f + (float)rng.NextDouble() * 0.5f);
        Transform t = new GameObject("Tree").transform; t.SetParent(parent, false); t.localPosition = p;
        Build.Cyl("Trunk", t, new Vector3(0, 1.6f * s, 0), 0.38f * s, 3.2f * s, new Color(0.36f, 0.26f, 0.18f), true);
        Color leaf = Color.Lerp(new Color(0.16f, 0.4f, 0.14f), new Color(0.3f, 0.5f, 0.16f), (float)rng.NextDouble());
        Build.Ball("Canopy", t, new Vector3(0, 4.2f * s, 0), new Vector3(4.2f, 3f, 4.2f) * s, leaf);
        Build.Ball("Canopy", t, new Vector3(0.9f * s, 3.6f * s, 0.6f * s), new Vector3(2.8f, 2.2f, 2.8f) * s, leaf * 0.9f);
        Build.Ball("Canopy", t, new Vector3(-0.8f * s, 3.8f * s, -0.7f * s), new Vector3(2.6f, 2f, 2.6f) * s, leaf * 1.1f);
    }

    public static void StreetLamp(Transform parent, Vector3 p, Vector3 towardRoad)
    {
        Transform t = new GameObject("Street lamp").transform; t.SetParent(parent, false); t.localPosition = p;
        Build.Cyl("Pole", t, new Vector3(0, 3.5f, 0), 0.18f, 7f, new Color(0.45f, 0.47f, 0.5f), true);
        Build.Box("Arm", t, towardRoad * 0.9f + Vector3.up * 6.9f, new Vector3(Mathf.Abs(towardRoad.x) * 1.8f + 0.1f, 0.1f, Mathf.Abs(towardRoad.z) * 1.8f + 0.1f), new Color(0.45f, 0.47f, 0.5f));
        GameObject head = Build.Box("Lamp", t, towardRoad * 1.8f + Vector3.up * 6.8f, new Vector3(0.7f, 0.18f, 0.7f), new Color(0.95f, 0.9f, 0.75f));
        CityBuilder.StreetLamps.Add(head.GetComponent<Renderer>());
    }

    public static void ElectricPole(Transform parent, Vector3 p, Vector3? previous)
    {
        Transform t = new GameObject("Electric pole").transform; t.SetParent(parent, false); t.localPosition = p;
        Color concrete = new Color(0.68f, 0.67f, 0.64f);
        Build.Box("Pole", t, new Vector3(0, 4.5f, 0), new Vector3(0.22f, 9f, 0.22f), concrete, true);
        Build.Box("Cross arm", t, new Vector3(0, 8.4f, 0), new Vector3(1.6f, 0.12f, 0.12f), new Color(0.3f, 0.3f, 0.3f));
        Build.Box("Transformer box", t, new Vector3(0.25f, 3f, 0), new Vector3(0.3f, 0.5f, 0.3f), new Color(0.5f, 0.52f, 0.5f));
        if (previous.HasValue)
        {
            Vector3 a = previous.Value - p; // local vector to previous pole
            foreach (float off in new[] { -0.7f, 0f, 0.7f })
            {
                Vector3 from = new Vector3(off, 8.4f, 0), to = a + new Vector3(off, 8.4f, 0);
                Vector3 mid = (from + to) / 2 + Vector3.down * 0.5f;
                Wire(t, from, mid); Wire(t, mid, to);
            }
        }
    }

    private static void Wire(Transform t, Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        Build.Box("Wire", t, (a + b) / 2, new Vector3(0.03f, 0.03f, d.magnitude), new Color(0.08f, 0.08f, 0.08f), false, Quaternion.LookRotation(d));
    }

    public static void Cow(Transform parent, Vector3 p, float yaw)
    {
        Transform t = new GameObject("Cow").transform; t.SetParent(parent, false); t.localPosition = p; t.localRotation = Quaternion.Euler(0, yaw, 0);
        Color hide = new Color(0.92f, 0.9f, 0.85f);
        Build.Box("Body", t, new Vector3(0, 0.55f, 0), new Vector3(0.7f, 0.7f, 1.7f), hide, true);
        Build.Box("Head", t, new Vector3(0, 0.75f, 1.05f), new Vector3(0.38f, 0.42f, 0.55f), hide);
        Build.Box("Hump", t, new Vector3(0, 0.98f, 0.55f), new Vector3(0.4f, 0.25f, 0.4f), hide * 0.95f);
        Build.Box("Horn L", t, new Vector3(0.15f, 1.02f, 1.0f), new Vector3(0.06f, 0.22f, 0.06f), new Color(0.3f, 0.25f, 0.2f));
        Build.Box("Horn R", t, new Vector3(-0.15f, 1.02f, 1.0f), new Vector3(0.06f, 0.22f, 0.06f), new Color(0.3f, 0.25f, 0.2f));
        Build.Box("Folded legs", t, new Vector3(0, 0.12f, 0.1f), new Vector3(0.9f, 0.24f, 1.4f), hide * 0.9f);
    }

    public static TrafficSignal Signal(Transform parent, Vector3 p, Vector3 facing, bool northSouth)
    {
        Transform t = new GameObject("Traffic signal").transform; t.SetParent(parent, false); t.localPosition = p;
        t.localRotation = Quaternion.LookRotation(facing);
        Build.Cyl("Pole", t, new Vector3(0, 2f, 0), 0.15f, 4f, new Color(0.2f, 0.2f, 0.2f), true);
        Build.Box("Housing", t, new Vector3(0, 3.6f, 0), new Vector3(0.45f, 1.3f, 0.35f), new Color(0.1f, 0.1f, 0.1f));
        var sig = t.gameObject.AddComponent<TrafficSignal>();
        sig.northSouth = northSouth;
        sig.red = Build.Ball("Red", t, new Vector3(0, 4.0f, 0.18f), Vector3.one * 0.3f, Color.red).GetComponent<Renderer>();
        sig.amber = Build.Ball("Amber", t, new Vector3(0, 3.6f, 0.18f), Vector3.one * 0.3f, new Color(1f, 0.6f, 0f)).GetComponent<Renderer>();
        sig.green = Build.Ball("Green", t, new Vector3(0, 3.2f, 0.18f), Vector3.one * 0.3f, Color.green).GetComponent<Renderer>();
        return sig;
    }

    public static void Barricade(Transform parent, Vector3 p, float yaw)
    {
        Transform t = new GameObject("Police barricade").transform; t.SetParent(parent, false); t.localPosition = p; t.localRotation = Quaternion.Euler(0, yaw, 0);
        Build.Box("Frame", t, new Vector3(0, 0.6f, 0), new Vector3(2.4f, 1.1f, 0.12f), new Color(0.85f, 0.85f, 0.82f), true);
        for (int i = 0; i < 4; i++)
            Build.Box("Stripe", t, new Vector3(-0.9f + i * 0.6f, 0.75f, -0.07f), new Vector3(0.28f, 0.6f, 0.02f), new Color(0.85f, 0.15f, 0.12f));
        Build.Label("POLICE", t, new Vector3(0, 0.3f, -0.08f), Quaternion.identity, TextSize(0.25f), Color.black);
    }
}
