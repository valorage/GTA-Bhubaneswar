using UnityEngine;

/// <summary>Builds 3D vehicles out of primitives: cars, taxis, auto-rickshaws, scooters, bikes, buses, police jeeps.</summary>
public static class VehicleFactory
{
    private static readonly Color Glass = new Color(0.12f, 0.16f, 0.2f);
    private static readonly Color Tyre = new Color(0.07f, 0.07f, 0.07f);
    private static readonly Color Chrome = new Color(0.75f, 0.75f, 0.78f);

    private static readonly Color[] CarColors =
    {
        new Color(0.92f, 0.92f, 0.92f), new Color(0.75f, 0.1f, 0.1f), new Color(0.15f, 0.2f, 0.45f), new Color(0.55f, 0.56f, 0.58f),
        new Color(0.1f, 0.1f, 0.1f), new Color(0.85f, 0.45f, 0.1f), new Color(0.2f, 0.45f, 0.3f), new Color(0.6f, 0.15f, 0.25f),
    };

    public static Vehicle Create(VehicleKind kind, Vector3 position, Quaternion rotation, System.Random rng, Transform parent = null)
    {
        GameObject go = new GameObject(kind.ToString());
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, rotation);
        go.AddComponent<Rigidbody>();
        var v = go.AddComponent<Vehicle>();
        v.kind = kind;
        Transform body = new GameObject("Body").transform; body.SetParent(go.transform, false);
        v.body = body;
        Color paint = CarColors[rng.Next(CarColors.Length)];

        switch (kind)
        {
            case VehicleKind.Hatchback: Car(v, paint, 3.8f, 1.65f, 1.5f, false); v.displayName = "Hatchback"; break;
            case VehicleKind.Sedan: Car(v, paint, 4.4f, 1.75f, 1.45f, true); v.displayName = "Sedan"; v.maxSpeed = 25f; break;
            case VehicleKind.Taxi:
                Car(v, new Color(0.95f, 0.95f, 0.95f), 4.3f, 1.72f, 1.5f, true); v.displayName = "Taxi";
                Build.Box("Taxi sign", body, new Vector3(0, 1.62f, -0.2f), new Vector3(0.6f, 0.15f, 0.25f), new Color(0.95f, 0.8f, 0.1f));
                Build.Box("Stripe", body, new Vector3(0, 0.75f, 0), new Vector3(1.74f, 0.12f, 4.2f), new Color(0.95f, 0.75f, 0.1f));
                break;
            case VehicleKind.Auto: Auto(v); break;
            case VehicleKind.Scooter: TwoWheeler(v, paint, false); break;
            case VehicleKind.Motorbike: TwoWheeler(v, paint * 0.6f, true); break;
            case VehicleKind.Bus: Bus(v); break;
            case VehicleKind.PoliceJeep: Jeep(v); break;
        }
        // Lights, hubs and trim are too small to cast visible shadows: skip them in the shadow pass.
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            string n = r.gameObject.name;
            if (n == "Hub" || n.Contains("light") || n.Contains("Light") || n == "Handlebar" || n == "Exhaust" || n == "Fork"
                || n.StartsWith("Siren") || n == "Taxi sign" || n == "Stripe" || n == "Band" || n == "Route board" || n == "Windscreen")
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return v;
    }

    private static Transform Wheel(Vehicle v, Vector3 local, float diameter, float widthM)
    {
        GameObject w = Build.Cyl("Wheel", v.transform, local, diameter, widthM, Tyre, false, Quaternion.Euler(0, 0, 90));
        Build.Cyl("Hub", w.transform, Vector3.zero, 0.5f, 1.05f, Chrome);
        v.wheels.Add(w.transform);
        return w.transform;
    }

    private static void Lights(Transform body, float len, float w, float y)
    {
        Build.Box("Headlight", body, new Vector3(-w * 0.32f, y, len / 2), new Vector3(0.3f, 0.14f, 0.05f), new Color(1f, 0.97f, 0.85f));
        Build.Box("Headlight", body, new Vector3(w * 0.32f, y, len / 2), new Vector3(0.3f, 0.14f, 0.05f), new Color(1f, 0.97f, 0.85f));
        Build.Box("Tail light", body, new Vector3(-w * 0.35f, y, -len / 2), new Vector3(0.25f, 0.12f, 0.05f), new Color(0.8f, 0.05f, 0.05f));
        Build.Box("Tail light", body, new Vector3(w * 0.35f, y, -len / 2), new Vector3(0.25f, 0.12f, 0.05f), new Color(0.8f, 0.05f, 0.05f));
    }

    private static void Car(Vehicle v, Color paint, float len, float w, float h, bool boot)
    {
        Transform b = v.body;
        float lowerH = h * 0.45f;
        Build.Box("Lower body", b, new Vector3(0, 0.3f + lowerH / 2, 0), new Vector3(w, lowerH, len), paint, false, null, 0.6f);
        float cabinLen = boot ? len * 0.5f : len * 0.6f;
        float cabinZ = boot ? -len * 0.04f : -len * 0.1f;
        float cabinH = h - 0.3f - lowerH;
        Build.Box("Cabin", b, new Vector3(0, 0.3f + lowerH + cabinH / 2, cabinZ), new Vector3(w * 0.9f, cabinH, cabinLen), paint, false, null, 0.6f);
        Build.Box("Windows", b, new Vector3(0, 0.3f + lowerH + cabinH * 0.5f, cabinZ), new Vector3(w * 0.92f, cabinH * 0.7f, cabinLen * 0.9f), Glass, false, null, 0.9f);
        Build.Box("Windscreen", b, new Vector3(0, 0.3f + lowerH + cabinH * 0.45f, cabinZ + cabinLen / 2 + 0.01f), new Vector3(w * 0.82f, cabinH * 0.75f, 0.04f), Glass, false, null, 0.9f);
        Build.Box("Bumper", b, new Vector3(0, 0.38f, len / 2 + 0.03f), new Vector3(w * 0.98f, 0.18f, 0.08f), new Color(0.15f, 0.15f, 0.15f));
        Build.Box("Bumper", b, new Vector3(0, 0.38f, -len / 2 - 0.03f), new Vector3(w * 0.98f, 0.18f, 0.08f), new Color(0.15f, 0.15f, 0.15f));
        Build.Box("Number plate", b, new Vector3(0, 0.5f, -len / 2 - 0.05f), new Vector3(0.5f, 0.12f, 0.02f), Color.white);
        Lights(b, len, w, 0.3f + lowerH * 0.7f);
        float wz = len / 2 - 0.7f;
        Wheel(v, new Vector3(-w / 2 + 0.1f, 0.3f, wz), 0.6f, 0.22f);
        Wheel(v, new Vector3(w / 2 - 0.1f, 0.3f, wz), 0.6f, 0.22f);
        Wheel(v, new Vector3(-w / 2 + 0.1f, 0.3f, -wz), 0.6f, 0.22f);
        Wheel(v, new Vector3(w / 2 - 0.1f, 0.3f, -wz), 0.6f, 0.22f);
        v.length = len; v.width = w; v.height = h;
        v.seatLocal = new Vector3(w * 0.22f, 0.45f, cabinZ + 0.1f); // right-hand drive
        v.Configure(1150f, new Vector3(w, h - 0.15f, len), new Vector3(0, (h - 0.15f) / 2 + 0.12f, 0));
        v.maxSpeed = Mathf.Max(v.maxSpeed, 22f); v.accel = 7f; v.turnRate = 80f;
    }

    private static void Auto(Vehicle v)
    {
        Transform b = v.body;
        Color green = new Color(0.1f, 0.5f, 0.2f), yellow = new Color(0.95f, 0.8f, 0.1f), black = new Color(0.08f, 0.08f, 0.08f);
        Build.Box("Floor", b, new Vector3(0, 0.45f, 0), new Vector3(1.35f, 0.2f, 2.6f), green);
        Build.Box("Nose", b, new Vector3(0, 0.85f, 1.1f), new Vector3(0.6f, 0.8f, 0.45f), green);
        Build.Box("Front panel", b, new Vector3(0, 0.95f, 0.9f), new Vector3(1.3f, 0.6f, 0.1f), yellow);
        Build.Box("Windscreen", b, new Vector3(0, 1.45f, 0.88f), new Vector3(1.15f, 0.45f, 0.04f), Glass, false, null, 0.9f);
        Build.Box("Rear body", b, new Vector3(0, 0.85f, -0.8f), new Vector3(1.4f, 0.6f, 1.0f), green);
        Build.Box("Seat", b, new Vector3(0, 0.95f, -0.6f), new Vector3(1.2f, 0.15f, 0.55f), new Color(0.3f, 0.2f, 0.15f));
        Build.Box("Canopy", b, new Vector3(0, 1.8f, -0.1f), new Vector3(1.42f, 0.12f, 2.1f), yellow);
        Build.Box("Canopy back", b, new Vector3(0, 1.45f, -1.12f), new Vector3(1.42f, 0.75f, 0.08f), black);
        Build.Box("Canopy side", b, new Vector3(0.69f, 1.55f, -0.75f), new Vector3(0.04f, 0.5f, 0.75f), black);
        Build.Box("Canopy side", b, new Vector3(-0.69f, 1.55f, -0.75f), new Vector3(0.04f, 0.5f, 0.75f), black);
        Build.Box("Headlight", b, new Vector3(0, 1.1f, 1.34f), new Vector3(0.22f, 0.22f, 0.05f), new Color(1f, 0.97f, 0.85f));
        Wheel(v, new Vector3(0, 0.25f, 1.05f), 0.5f, 0.15f);
        Wheel(v, new Vector3(-0.62f, 0.25f, -0.9f), 0.5f, 0.15f);
        Wheel(v, new Vector3(0.62f, 0.25f, -0.9f), 0.5f, 0.15f);
        v.displayName = "Auto-rickshaw"; v.length = 2.7f; v.width = 1.4f; v.height = 1.9f;
        v.seatLocal = new Vector3(0, 0.55f, 0.35f);
        v.Configure(380f, new Vector3(1.4f, 1.7f, 2.7f), new Vector3(0, 0.97f, 0));
        v.maxSpeed = 15f; v.accel = 5f; v.turnRate = 100f;
    }

    private static void TwoWheeler(Vehicle v, Color paint, bool bike)
    {
        Transform b = v.body;
        float len = bike ? 2.0f : 1.8f;
        if (bike)
        {
            Build.Box("Tank", b, new Vector3(0, 0.85f, 0.25f), new Vector3(0.32f, 0.28f, 0.55f), paint, false, null, 0.6f);
            Build.Box("Engine", b, new Vector3(0, 0.5f, 0.1f), new Vector3(0.3f, 0.32f, 0.5f), new Color(0.3f, 0.3f, 0.32f));
            Build.Box("Seat", b, new Vector3(0, 0.85f, -0.35f), new Vector3(0.28f, 0.12f, 0.7f), new Color(0.1f, 0.1f, 0.1f));
            Build.Box("Exhaust", b, new Vector3(0.18f, 0.45f, -0.45f), new Vector3(0.08f, 0.08f, 0.7f), Chrome);
        }
        else
        {
            Build.Box("Deck", b, new Vector3(0, 0.38f, 0.05f), new Vector3(0.36f, 0.1f, 0.7f), new Color(0.2f, 0.2f, 0.2f));
            Build.Box("Apron", b, new Vector3(0, 0.75f, 0.55f), new Vector3(0.45f, 0.75f, 0.12f), paint, false, Quaternion.Euler(-12, 0, 0), 0.6f);
            Build.Box("Rear body", b, new Vector3(0, 0.65f, -0.5f), new Vector3(0.42f, 0.4f, 0.75f), paint, false, null, 0.6f);
            Build.Box("Seat", b, new Vector3(0, 0.9f, -0.45f), new Vector3(0.32f, 0.1f, 0.65f), new Color(0.1f, 0.1f, 0.1f));
        }
        Build.Box("Fork", b, new Vector3(0, 0.75f, 0.75f), new Vector3(0.06f, 0.75f, 0.06f), Chrome, false, Quaternion.Euler(-15, 0, 0));
        Build.Box("Handlebar", b, new Vector3(0, 1.12f, 0.62f), new Vector3(0.7f, 0.05f, 0.05f), new Color(0.15f, 0.15f, 0.15f));
        Build.Box("Headlight", b, new Vector3(0, 1.02f, 0.7f), new Vector3(0.16f, 0.14f, 0.08f), new Color(1f, 0.97f, 0.85f));
        Build.Box("Tail light", b, new Vector3(0, 0.75f, -0.9f), new Vector3(0.16f, 0.08f, 0.05f), new Color(0.8f, 0.05f, 0.05f));
        var fw = Build.Cyl("Wheel", b, new Vector3(0, 0.28f, len / 2 - 0.25f), 0.56f, 0.1f, Tyre, false, Quaternion.Euler(0, 0, 90));
        var rw = Build.Cyl("Wheel", b, new Vector3(0, 0.28f, -len / 2 + 0.25f), 0.56f, 0.12f, Tyre, false, Quaternion.Euler(0, 0, 90));
        v.wheels.Add(fw.transform); v.wheels.Add(rw.transform);
        v.twoWheeler = true; v.displayName = bike ? "Motorbike" : "Scooter";
        v.length = len; v.width = 0.7f; v.height = 1.2f;
        v.seatLocal = new Vector3(0, 0.25f, -0.3f);
        v.Configure(160f, new Vector3(0.7f, 1.2f, len), new Vector3(0, 0.65f, 0));
        v.maxSpeed = bike ? 24f : 19f; v.accel = bike ? 9f : 7.5f; v.turnRate = 115f; v.grip = 30f;
    }

    private static void Bus(Vehicle v)
    {
        Transform b = v.body;
        Color paint = new Color(0.2f, 0.45f, 0.8f), white = new Color(0.95f, 0.95f, 0.95f);
        Build.Box("Body", b, new Vector3(0, 1.75f, 0), new Vector3(2.5f, 2.7f, 11f), white, false, null, 0.5f);
        Build.Box("Skirt", b, new Vector3(0, 0.8f, 0), new Vector3(2.52f, 0.8f, 11.02f), paint);
        Build.Box("Window band", b, new Vector3(0, 2.2f, -0.3f), new Vector3(2.54f, 0.9f, 9.8f), Glass, false, null, 0.9f);
        Build.Box("Windscreen", b, new Vector3(0, 2.0f, 5.51f), new Vector3(2.3f, 1.4f, 0.04f), Glass, false, null, 0.9f);
        Build.Box("Route board", b, new Vector3(0, 2.9f, 5.52f), new Vector3(2.0f, 0.35f, 0.04f), new Color(0.05f, 0.05f, 0.05f));
        Build.Label("MASTER CANTEEN - KALPANA", b, new Vector3(0, 2.9f, 5.55f), Quaternion.LookRotation(Vector3.back), Props.TextSize(0.2f), new Color(1f, 0.6f, 0.1f));
        Build.Label("CITY BUS", b, new Vector3(1.28f, 1.2f, 0), Quaternion.LookRotation(Vector3.left), Props.TextSize(0.5f), Color.white);
        Build.Label("CITY BUS", b, new Vector3(-1.28f, 1.2f, 0), Quaternion.LookRotation(Vector3.right), Props.TextSize(0.5f), Color.white);
        Lights(b, 11f, 2.5f, 0.9f);
        foreach (float z in new[] { 3.8f, -3.5f })
        {
            Wheel(v, new Vector3(-1.15f, 0.5f, z), 1.0f, 0.3f);
            Wheel(v, new Vector3(1.15f, 0.5f, z), 1.0f, 0.3f);
        }
        v.displayName = "City bus"; v.length = 11f; v.width = 2.5f; v.height = 3.1f;
        v.seatLocal = new Vector3(0.7f, 1.1f, 4.6f);
        v.Configure(9000f, new Vector3(2.5f, 3f, 11f), new Vector3(0, 1.6f, 0));
        v.maxSpeed = 15f; v.accel = 3f; v.turnRate = 45f;
    }

    private static void Jeep(Vehicle v)
    {
        Transform b = v.body;
        Color white = new Color(0.95f, 0.95f, 0.95f), blue = new Color(0.1f, 0.2f, 0.6f);
        Build.Box("Lower body", b, new Vector3(0, 0.85f, 0), new Vector3(1.75f, 0.9f, 4f), white, false, null, 0.5f);
        Build.Box("Cabin", b, new Vector3(0, 1.6f, -0.35f), new Vector3(1.7f, 0.7f, 2.9f), white, false, null, 0.5f);
        Build.Box("Windows", b, new Vector3(0, 1.62f, -0.35f), new Vector3(1.72f, 0.5f, 2.7f), Glass, false, null, 0.9f);
        Build.Box("Windscreen", b, new Vector3(0, 1.6f, 1.11f), new Vector3(1.5f, 0.55f, 0.04f), Glass, false, null, 0.9f);
        Build.Box("Band", b, new Vector3(0, 1.0f, 0), new Vector3(1.77f, 0.18f, 4.02f), blue);
        Build.Box("Light bar", b, new Vector3(0, 2.0f, 0.2f), new Vector3(1.2f, 0.14f, 0.3f), new Color(0.1f, 0.1f, 0.1f));
        Build.Box("Siren red", b, new Vector3(-0.35f, 2.1f, 0.2f), new Vector3(0.45f, 0.12f, 0.25f), new Color(0.9f, 0.1f, 0.1f));
        Build.Box("Siren blue", b, new Vector3(0.35f, 2.1f, 0.2f), new Vector3(0.45f, 0.12f, 0.25f), new Color(0.1f, 0.3f, 0.95f));
        Build.Label("POLICE", b, new Vector3(0.89f, 1.0f, 0.4f), Quaternion.LookRotation(Vector3.left), Props.TextSize(0.3f), Color.white);
        Build.Label("POLICE", b, new Vector3(-0.89f, 1.0f, 0.4f), Quaternion.LookRotation(Vector3.right), Props.TextSize(0.3f), Color.white);
        Build.Box("Spare wheel", b, new Vector3(0, 1.0f, -2.08f), new Vector3(0.7f, 0.7f, 0.2f), Tyre);
        Lights(b, 4f, 1.75f, 0.95f);
        foreach (float z in new[] { 1.3f, -1.3f })
        {
            Wheel(v, new Vector3(-0.85f, 0.38f, z), 0.76f, 0.26f);
            Wheel(v, new Vector3(0.85f, 0.38f, z), 0.76f, 0.26f);
        }
        v.displayName = "Police jeep"; v.police = true; v.length = 4f; v.width = 1.75f; v.height = 2f;
        v.seatLocal = new Vector3(0.4f, 0.75f, 0.1f);
        v.Configure(1700f, new Vector3(1.75f, 1.8f, 4f), new Vector3(0, 1.0f, 0));
        v.maxSpeed = 23f; v.accel = 8f; v.turnRate = 85f;
    }

    /// <summary>Visible driver: a full seated person on two-wheelers/autos, a head-and-shoulders bust in closed cars.</summary>
    public static void AddDriver(Vehicle v, HumanStyle style)
    {
        if (v.twoWheeler || v.kind == VehicleKind.Auto)
        {
            var rig = HumanoidRig.Create(v.body, style, "Rider");
            rig.transform.localPosition = v.seatLocal;
            rig.Sit();
            rig.transform.localPosition += Vector3.down * 0.1f;
            v.rider = rig;
        }
        else
        {
            Transform bust = new GameObject("Driver").transform; bust.SetParent(v.body, false);
            bust.localPosition = v.seatLocal;
            Build.Prim(PrimitiveType.Cube, "Shoulders", bust, new Vector3(0, 0.4f, 0), new Vector3(0.42f, 0.42f, 0.24f), Clothes.Shirt(style, false));
            Build.Ball("Head", bust, new Vector3(0, 0.75f, 0), new Vector3(0.24f, 0.28f, 0.25f), style.skin);
            Build.Ball("Hair", bust, new Vector3(0, 0.8f, -0.02f), new Vector3(0.26f, 0.2f, 0.26f), style.hair);
            if (style.beard || style.beardStyle == BeardStyle.Full)
                Build.Ball("Beard", bust, new Vector3(0, 0.68f, 0.01f), new Vector3(0.26f, 0.2f, 0.235f), style.hair);
            if (style.police) Build.Cyl("Cap", bust, new Vector3(0, 0.88f, 0), 0.27f, 0.1f, new Color(0.65f, 0.55f, 0.38f));
            v.driverBust = bust;
        }
    }

    public static void RemoveDriver(Vehicle v)
    {
        if (v.rider != null) Build.Kill(v.rider.gameObject);
        if (v.driverBust != null) Build.Kill(v.driverBust.gameObject);
        v.rider = null; v.driverBust = null;
    }
}
