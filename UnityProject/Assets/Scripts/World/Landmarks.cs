using UnityEngine;

/// <summary>Hand-placed landmarks: railway station, Master Canteen Square, home, shop, garage, chai stall.</summary>
public static class Landmarks
{
    private static float T(float m) => Props.TextSize(m);
    private static readonly Color White = new Color(0.95f, 0.94f, 0.9f);

    public static void BuildStation(Transform parent)
    {
        Transform s = new GameObject("Bhubaneswar Railway Station").transform; s.SetParent(parent, false);
        Color terracotta = new Color(0.72f, 0.36f, 0.26f);
        Material facade = Build.TexMat("facade0", Build.FacadeTexture(0), terracotta);
        Build.TiledBox("Station wing", s, new Vector3(-195, 6, 0), new Vector3(24, 12, 110), facade, 3.6f, 3.2f, true);
        Build.Box("Station roof", s, new Vector3(-195, 12.2f, 0), new Vector3(25, 0.4f, 111), White);
        Build.Box("Trim band", s, new Vector3(-182.9f, 3.4f, 0), new Vector3(0.2f, 0.4f, 110), White);
        Material centre = Build.TexMat("facade0", Build.FacadeTexture(0), new Color(0.95f, 0.88f, 0.75f));
        Build.TiledBox("Central hall", s, new Vector3(-192, 9, 0), new Vector3(26, 18, 28), centre, 3.6f, 3.6f, true);
        for (int i = -1; i <= 1; i += 2)
            Build.Box("Tower", s, new Vector3(-180, 11, i * 12), new Vector3(4, 22, 4), terracotta);
        Build.Box("Sign board", s, new Vector3(-178.8f, 15, 0), new Vector3(0.3f, 2.6f, 20), new Color(0.95f, 0.8f, 0.2f));
        Build.Label("BHUBANESWAR", s, new Vector3(-178.5f, 15.4f, 0), Quaternion.LookRotation(Vector3.left), T(1.5f), new Color(0.1f, 0.1f, 0.12f));
        Build.Label("RAILWAY STATION", s, new Vector3(-178.5f, 14.2f, 0), Quaternion.LookRotation(Vector3.left), T(0.7f), new Color(0.1f, 0.1f, 0.12f));
        // Entrance portico on pillars.
        Build.Box("Portico roof", s, new Vector3(-175, 5.2f, 0), new Vector3(9, 0.5f, 34), White);
        for (int z = -15; z <= 15; z += 6)
            Build.Cyl("Pillar", s, new Vector3(-171.5f, 2.5f, z), 0.7f, 5f, White, true);

        // Forecourt, platform, tracks and a waiting train.
        Material paving = Build.TexMat("paving", Build.PavingTexture(), Color.white);
        Build.Strip("Station forecourt", s, new Vector3(-168.5f, 0, 0), 29, 120, true, paving, 2.5f, 2.5f, 0.06f);
        Build.Box("Platform", s, new Vector3(-211.5f, 0.5f, 0), new Vector3(7, 1, 150), new Color(0.7f, 0.68f, 0.62f), true);
        Build.Box("Platform edge", s, new Vector3(-215.1f, 1.01f, 0), new Vector3(0.3f, 0.02f, 150), new Color(0.95f, 0.85f, 0.2f));
        Build.Box("Platform shed", s, new Vector3(-211.5f, 5f, 0), new Vector3(8, 0.3f, 120), new Color(0.55f, 0.6f, 0.62f));
        for (int z = -55; z <= 55; z += 11)
            Build.Cyl("Shed post", s, new Vector3(-211.5f, 3f, z), 0.3f, 4f, new Color(0.4f, 0.42f, 0.45f));
        Color ballast = new Color(0.42f, 0.38f, 0.34f);
        foreach (float x in new[] { -221f, -231f })
        {
            Build.Box("Ballast", s, new Vector3(x, 0.1f, 0), new Vector3(4, 0.2f, 240), ballast);
            Build.Box("Rail", s, new Vector3(x - 0.8f, 0.3f, 0), new Vector3(0.12f, 0.15f, 240), new Color(0.5f, 0.5f, 0.52f));
            Build.Box("Rail", s, new Vector3(x + 0.8f, 0.3f, 0), new Vector3(0.12f, 0.15f, 240), new Color(0.5f, 0.5f, 0.52f));
        }
        Material coach = Build.TexMat("facade1", Build.FacadeTexture(1), new Color(0.35f, 0.5f, 0.85f));
        for (int i = 0; i < 7; i++)
        {
            float z = -70 + i * 23;
            Build.TiledBox("Coach", s, new Vector3(-221, 2.3f, z), new Vector3(3.2f, 3.6f, 22), coach, 2f, 3.6f, true);
            Build.Box("Coach roof", s, new Vector3(-221, 4.2f, z), new Vector3(3.1f, 0.3f, 22), new Color(0.6f, 0.6f, 0.62f));
        }
        CityBuilder.Register(new Rect(-207, -55, 24, 110), new Color(0.55f, 0.3f, 0.24f));
        CityBuilder.Register(new Rect(-215, -75, 7, 150), new Color(0.6f, 0.6f, 0.55f));
        CityBuilder.Register(new Rect(-233, -120, 14, 240), new Color(0.35f, 0.32f, 0.3f));
        CityBuilder.Register(new Rect(-183, -60, 29, 120), new Color(0.62f, 0.6f, 0.55f), false);

        // Police outpost (GRP booth) at the forecourt.
        Transform booth = new GameObject("Police outpost").transform; booth.SetParent(s, false); booth.localPosition = CityMap.PoliceBoothSpot + new Vector3(-4, 0, 2);
        Build.Box("Booth", booth, new Vector3(0, 1.4f, 0), new Vector3(4, 2.8f, 3.5f), White, true);
        Build.Box("Booth band", booth, new Vector3(0, 2.2f, 0), new Vector3(4.05f, 0.5f, 3.55f), new Color(0.15f, 0.25f, 0.6f));
        Build.Box("Booth roof", booth, new Vector3(0, 2.95f, 0), new Vector3(4.6f, 0.2f, 4.1f), new Color(0.3f, 0.3f, 0.32f));
        Build.Label("POLICE", booth, new Vector3(2.05f, 2.2f, 0), Quaternion.LookRotation(Vector3.left), T(0.4f), Color.white);
        CityBuilder.Register(new Rect(booth.localPosition.x - 2, booth.localPosition.z - 1.75f, 4, 3.5f), new Color(0.2f, 0.3f, 0.7f));
    }

    public static void BuildSquare(Transform parent)
    {
        Transform sq = new GameObject("Master Canteen Square").transform; sq.SetParent(parent, false);
        // Traffic police podium with umbrella in the middle of the junction.
        Build.Cyl("Podium", sq, new Vector3(0, 0.4f, 0), 1.8f, 0.8f, White, true);
        Build.Cyl("Umbrella pole", sq, new Vector3(0, 2.2f, 0), 0.08f, 3f, new Color(0.3f, 0.3f, 0.3f));
        Build.Cyl("Umbrella", sq, new Vector3(0, 3.6f, 0), 2.6f, 0.3f, new Color(0.9f, 0.2f, 0.15f));
        Build.Cyl("Umbrella stripe", sq, new Vector3(0, 3.62f, 0), 1.6f, 0.32f, White);

        // Gantry signs over Janpath on both sides of the square.
        foreach (float z in new[] { 24f, -24f })
        {
            Color green = new Color(0.08f, 0.45f, 0.22f);
            Build.Cyl("Gantry post", sq, new Vector3(-12.6f, 3.5f, z), 0.3f, 7f, new Color(0.6f, 0.6f, 0.62f), true);
            Build.Cyl("Gantry post", sq, new Vector3(12.6f, 3.5f, z), 0.3f, 7f, new Color(0.6f, 0.6f, 0.62f), true);
            Build.Box("Gantry beam", sq, new Vector3(0, 7f, z), new Vector3(25.5f, 0.3f, 0.3f), new Color(0.6f, 0.6f, 0.62f));
            Build.Box("Gantry board", sq, new Vector3(0, 6.2f, z), new Vector3(14, 2.2f, 0.15f), green);
            Vector3 dirToSquare = z > 0 ? Vector3.forward : Vector3.back; // drivers approach from outside
            Quaternion face = Quaternion.LookRotation(-dirToSquare);
            float side = z > 0 ? 0.1f : -0.1f;
            Build.Label("MASTER CANTEEN SQUARE", sq, new Vector3(0, 6.6f, z + side), face, T(0.75f), Color.white);
            // Southbound drivers (north gantry) have the station on their right; northbound on their left.
            Build.Label(z > 0 ? "<  Unit-3, Kharavel Nagar        Railway Station  >" : "<  Railway Station        Unit-3, Kharavel Nagar  >",
                sq, new Vector3(0, 5.7f, z + side), face, T(0.45f), Color.white);
        }

        // Bus stop shelter (NE corner) - used by mission 2.
        Transform bus = new GameObject("Bus stop").transform; bus.SetParent(sq, false); bus.localPosition = CityMap.BusStopSpot;
        Build.Box("Shelter roof", bus, new Vector3(0, 2.7f, 0.6f), new Vector3(8, 0.15f, 2.6f), new Color(0.2f, 0.55f, 0.75f));
        Build.Box("Back panel", bus, new Vector3(0, 1.4f, 1.8f), new Vector3(8, 2.6f, 0.1f), new Color(0.85f, 0.85f, 0.82f), true);
        Build.Box("Bench", bus, new Vector3(0, 0.45f, 1.3f), new Vector3(6, 0.1f, 0.6f), new Color(0.5f, 0.5f, 0.55f), true);
        foreach (float x in new[] { -3.8f, 3.8f })
            Build.Cyl("Post", bus, new Vector3(x, 1.35f, -0.5f), 0.12f, 2.7f, new Color(0.4f, 0.4f, 0.42f), true);
        Build.Label("MASTER CANTEEN BUS STOP", bus, new Vector3(0, 2.3f, 1.74f), Quaternion.identity, T(0.32f), new Color(0.1f, 0.2f, 0.5f));
        CityBuilder.Register(new Rect(CityMap.BusStopSpot.x - 4, CityMap.BusStopSpot.z, 8, 2.2f), new Color(0.2f, 0.55f, 0.75f));
    }

    public static void BuildHome(Transform parent)
    {
        Rect r = CityMap.HomeRect;
        Transform h = new GameObject("Subham's home - Behera Nivas").transform; h.SetParent(parent, false);
        Color peach = new Color(0.98f, 0.8f, 0.62f);
        Material walls = Build.TexMat("facade2", Build.FacadeTexture(2), peach);
        Build.TiledBox("House", h, new Vector3(118.5f, 3.2f, 72), new Vector3(11, 6.4f, 14), walls, 3.2f, 3.2f, true);
        Build.Box("House roof", h, new Vector3(118.5f, 6.5f, 72), new Vector3(11.4f, 0.2f, 14.4f), new Color(0.6f, 0.58f, 0.55f));
        Build.Box("Door", h, new Vector3(112.95f, 1.1f, 72), new Vector3(0.1f, 2.2f, 1.3f), new Color(0.45f, 0.28f, 0.15f));
        Build.Box("Steps", h, new Vector3(112.6f, 0.15f, 72), new Vector3(0.8f, 0.3f, 2f), new Color(0.7f, 0.68f, 0.64f));
        Build.Cyl("Tulsi chaura", h, new Vector3(110.2f, 0.5f, 68.6f), 0.8f, 1f, new Color(0.9f, 0.5f, 0.3f), true);
        Build.Ball("Tulsi plant", h, new Vector3(110.2f, 1.2f, 68.6f), new Vector3(0.6f, 0.6f, 0.6f), new Color(0.2f, 0.5f, 0.2f));
        Build.Cyl("Water tank", h, new Vector3(122, 7.4f, 77), 1.3f, 1.6f, new Color(0.08f, 0.08f, 0.09f));
        // Compound wall with a gate gap facing the lane (west).
        Color wall = new Color(0.9f, 0.88f, 0.8f);
        Build.Box("Wall N", h, new Vector3(r.center.x, 0.8f, r.yMax), new Vector3(r.width, 1.6f, 0.25f), wall, true);
        Build.Box("Wall S", h, new Vector3(r.center.x, 0.8f, r.yMin), new Vector3(r.width, 1.6f, 0.25f), wall, true);
        Build.Box("Wall E", h, new Vector3(r.xMax, 0.8f, r.center.y), new Vector3(0.25f, 1.6f, r.height), wall, true);
        Build.Box("Wall W1", h, new Vector3(r.xMin, 0.8f, (r.yMin + 69.5f) / 2), new Vector3(0.25f, 1.6f, 69.5f - r.yMin), wall, true);
        Build.Box("Wall W2", h, new Vector3(r.xMin, 0.8f, (r.yMax + 73.8f) / 2), new Vector3(0.25f, 1.6f, r.yMax - 73.8f), wall, true);
        Build.Box("Gate pillar", h, new Vector3(r.xMin, 1.1f, 69.4f), new Vector3(0.5f, 2.2f, 0.5f), wall * 0.9f, true);
        Build.Box("Gate pillar", h, new Vector3(r.xMin, 1.1f, 73.9f), new Vector3(0.5f, 2.2f, 0.5f), wall * 0.9f, true);
        Build.Label("BEHERA NIVAS", h, new Vector3(r.xMin - 0.14f, 1.3f, 75.6f), Quaternion.LookRotation(Vector3.right), T(0.28f), new Color(0.5f, 0.1f, 0.1f));
        CityBuilder.Register(new Rect(113, 65, 11, 14), new Color(0.95f, 0.55f, 0.35f), false);
    }

    public static void BuildShop(Transform parent)
    {
        Rect r = CityMap.ShopRect;
        Transform s = new GameObject("Bapi Bhai General Store").transform; s.SetParent(parent, false);
        Color wall = new Color(0.98f, 0.92f, 0.6f);
        Build.Box("Back wall", s, new Vector3(r.center.x, 2f, r.yMax - 0.15f), new Vector3(r.width, 4f, 0.3f), wall, true);
        Build.Box("Side wall", s, new Vector3(r.xMin + 0.15f, 2f, r.center.y), new Vector3(0.3f, 4f, r.height), wall, true);
        Build.Box("Side wall", s, new Vector3(r.xMax - 0.15f, 2f, r.center.y), new Vector3(0.3f, 4f, r.height), wall, true);
        Build.Box("Floor", s, new Vector3(r.center.x, 0.1f, r.center.y), new Vector3(r.width, 0.2f, r.height), new Color(0.6f, 0.58f, 0.55f));
        Material upper = Build.TexMat("facade1", Build.FacadeTexture(1), wall);
        Build.TiledBox("Upper floor", s, new Vector3(r.center.x, 5.6f, r.center.y), new Vector3(r.width, 3.2f, r.height), upper, 3.2f, 3.2f, true);
        Build.Box("Roof", s, new Vector3(r.center.x, 7.3f, r.center.y), new Vector3(r.width + 0.3f, 0.2f, r.height + 0.3f), new Color(0.6f, 0.58f, 0.55f));
        Build.Box("Slab", s, new Vector3(r.center.x, 4.0f, r.center.y), new Vector3(r.width, 0.2f, r.height), new Color(0.75f, 0.72f, 0.66f));
        // Counter that keeps customers on the road side.
        Build.Box("Counter", s, new Vector3(r.center.x, 0.45f, 116.6f), new Vector3(r.width - 0.6f, 0.9f, 0.9f), new Color(0.55f, 0.35f, 0.2f), true);
        Build.Box("Counter top", s, new Vector3(r.center.x, 0.92f, 116.6f), new Vector3(r.width - 0.5f, 0.05f, 1.0f), new Color(0.85f, 0.85f, 0.82f));
        Build.Box("Milk crate", s, new Vector3(56, 1.15f, 116.5f), new Vector3(0.9f, 0.4f, 0.6f), new Color(0.15f, 0.35f, 0.8f));
        for (int i = 0; i < 6; i++)
            Build.Box("Milk packet", s, new Vector3(55.7f + (i % 3) * 0.28f, 1.42f, 116.35f + (i / 3) * 0.28f), new Vector3(0.2f, 0.14f, 0.2f), White);
        // Shelves stocked with colourful goods, hanging snack packets.
        for (int shelf = 0; shelf < 4; shelf++)
        {
            Build.Box("Shelf", s, new Vector3(r.center.x, 0.9f + shelf * 0.75f, r.yMax - 0.6f), new Vector3(r.width - 1, 0.06f, 0.7f), new Color(0.5f, 0.35f, 0.2f));
            for (int k = 0; k < 18; k++)
            {
                Color c = Color.HSVToRGB((k * 0.137f + shelf * 0.21f) % 1f, 0.7f, 0.85f);
                Build.Box("Goods", s, new Vector3(r.xMin + 1f + k * 0.68f, 1.12f + shelf * 0.75f, r.yMax - 0.6f), new Vector3(0.45f, 0.38f, 0.35f), c);
            }
        }
        for (int k = 0; k < 14; k++)
            Build.Box("Snack packet", s, new Vector3(r.xMin + 1.2f + k * 0.85f, 3.2f, 116.2f), new Vector3(0.35f, 0.5f, 0.05f), Color.HSVToRGB((k * 0.29f) % 1f, 0.8f, 0.9f));
        Build.Box("Signboard", s, new Vector3(r.center.x, 4.6f, r.yMin - 0.1f), new Vector3(r.width, 1.1f, 0.15f), new Color(0.75f, 0.1f, 0.1f));
        Build.Label("BAPI BHAI GENERAL STORE", s, new Vector3(r.center.x, 4.78f, r.yMin - 0.2f), Quaternion.identity, T(0.5f), Color.white);
        Build.Label("Dairy  -  Grocery  -  Cold Drinks", s, new Vector3(r.center.x, 4.28f, r.yMin - 0.2f), Quaternion.identity, T(0.26f), new Color(1f, 0.95f, 0.6f));
        CityBuilder.Register(r, new Color(0.9f, 0.25f, 0.2f), false);
    }

    public static void BuildGarage(Transform parent)
    {
        Rect r = CityMap.GarageRect;
        Transform g = new GameObject("Rabi Motor Works").transform; g.SetParent(parent, false);
        Color tin = new Color(0.55f, 0.58f, 0.6f);
        Build.Box("Floor", g, new Vector3(r.center.x, 0.05f, r.center.y), new Vector3(r.width, 0.1f, r.height), new Color(0.3f, 0.29f, 0.27f));
        Build.Box("Back wall", g, new Vector3(r.center.x, 2.2f, r.yMin + 0.15f), new Vector3(r.width, 4.4f, 0.3f), new Color(0.75f, 0.72f, 0.65f), true);
        Build.Box("Side wall", g, new Vector3(r.xMin + 0.15f, 2.2f, r.center.y), new Vector3(0.3f, 4.4f, r.height), new Color(0.75f, 0.72f, 0.65f), true);
        Build.Box("Side wall", g, new Vector3(r.xMax - 0.15f, 2.2f, r.center.y), new Vector3(0.3f, 4.4f, r.height), new Color(0.75f, 0.72f, 0.65f), true);
        Build.Box("Tin roof", g, new Vector3(r.center.x, 4.6f, r.center.y), new Vector3(r.width + 0.6f, 0.12f, r.height + 1f), tin, false, Quaternion.Euler(4, 0, 0));
        for (int i = 0; i < 5; i++)
            Build.Cyl("Tyre", g, new Vector3(r.xMin + 1.5f, 0.15f + i * 0.28f, r.yMin + 2f), 1.1f, 0.26f, new Color(0.08f, 0.08f, 0.08f), i == 0);
        Build.Box("Work bench", g, new Vector3(r.xMax - 2.5f, 0.5f, r.yMin + 1.4f), new Vector3(3.5f, 1f, 1.2f), new Color(0.4f, 0.3f, 0.2f), true);
        Build.Box("Oil drum", g, new Vector3(r.xMax - 1.2f, 0.6f, r.yMax - 2f), new Vector3(0.8f, 1.2f, 0.8f), new Color(0.15f, 0.35f, 0.6f), true);
        Build.Box("Signboard", g, new Vector3(r.center.x, 5.4f, r.yMax + 0.2f), new Vector3(14, 1.2f, 0.15f), new Color(0.1f, 0.1f, 0.1f));
        Build.Label("RABI MOTOR WORKS", g, new Vector3(r.center.x, 5.4f, r.yMax + 0.3f), Quaternion.LookRotation(Vector3.back), T(0.6f), new Color(1f, 0.8f, 0.1f));
        CityBuilder.Register(r, new Color(0.25f, 0.25f, 0.28f), false);
    }

    public static void BuildChaiStall(Transform parent)
    {
        Transform c = new GameObject("Chai stall").transform; c.SetParent(parent, false); c.localPosition = new Vector3(21, 0, -17.2f);
        Color wood = new Color(0.55f, 0.35f, 0.2f);
        Build.Box("Stall counter", c, new Vector3(0, 0.55f, 0), new Vector3(4, 1.1f, 0.8f), wood, true);
        Build.Box("Tin roof", c, new Vector3(0, 2.6f, -0.8f), new Vector3(5, 0.08f, 3.4f), new Color(0.55f, 0.58f, 0.6f), false, Quaternion.Euler(-8, 0, 0));
        foreach (float x in new[] { -2.3f, 2.3f })
            Build.Box("Post", c, new Vector3(x, 1.3f, -0.1f), new Vector3(0.1f, 2.6f, 0.1f), wood * 0.8f);
        Build.Box("Stove", c, new Vector3(-1.2f, 1.25f, 0), new Vector3(0.5f, 0.3f, 0.5f), new Color(0.2f, 0.2f, 0.2f));
        Build.Cyl("Kettle", c, new Vector3(-1.2f, 1.55f, 0), 0.35f, 0.4f, new Color(0.75f, 0.72f, 0.68f));
        for (int i = 0; i < 3; i++)
            Build.Cyl("Glass jar", c, new Vector3(0.4f + i * 0.5f, 1.3f, 0.1f), 0.3f, 0.4f, new Color(0.9f, 0.75f, 0.4f));
        Build.Box("Bench", c, new Vector3(0, 0.4f, 2.8f), new Vector3(3, 0.1f, 0.5f), wood, true);
        Build.Box("Name board", c, new Vector3(0, 2.15f, 0.42f), new Vector3(3.6f, 0.5f, 0.05f), new Color(0.95f, 0.85f, 0.25f));
        Build.Label("MAMA CHA DOKANA", c, new Vector3(0, 2.15f, 0.46f), Quaternion.LookRotation(Vector3.back), T(0.3f), new Color(0.6f, 0.1f, 0.1f));
        CityBuilder.Register(new Rect(19, -18.5f, 4, 2.5f), new Color(0.8f, 0.5f, 0.2f), false);
    }
}
