using System.Collections.Generic;
using UnityEngine;

/// <summary>Generates the 3D neighbourhood around Master Canteen from CityMap data.</summary>
public static class CityBuilder
{
    public struct MapRect { public Rect rect; public Color color; }
    public static readonly List<MapRect> MapRects = new List<MapRect>();
    public static readonly List<Renderer> StreetLamps = new List<Renderer>();
    public static Transform Root;

    private static readonly List<Rect> occupied = new List<Rect>();
    private static System.Random rng;

    private static readonly Color[] WallColors =
    {
        new Color(0.95f, 0.88f, 0.62f), new Color(0.93f, 0.76f, 0.72f), new Color(0.78f, 0.88f, 0.74f),
        new Color(0.96f, 0.94f, 0.86f), new Color(0.72f, 0.84f, 0.92f), new Color(0.98f, 0.82f, 0.55f),
        new Color(0.86f, 0.86f, 0.84f), new Color(0.9f, 0.72f, 0.82f), new Color(0.82f, 0.74f, 0.62f),
    };

    private static readonly string[] ShopNames =
    {
        "JAY JAGANNATH MEDICINE", "MAA MANGALA SWEETS", "BISWAL MOBILE POINT", "KALINGA TIFFIN CENTRE",
        "PAHALA RASAGOLA", "UTKAL TAILORS", "OM SAI XEROX", "NEW ODISHA HARDWARE", "SRI LAXMI SAREE HOUSE",
        "KONARK LODGE", "CHHENA PODA CORNER", "MAA TARINI FANCY STORE", "SAMBALPURI HANDLOOM", "PATRA ELECTRICALS",
        "MOHANTY PHARMACY", "BHAGABATI HOTEL", "DAS PHOTO STUDIO", "SAHOO TRAVELS", "MAHAPATRA BOOK STALL",
        "SWAIN CYCLE STORE", "GANESH JUICE CORNER", "ROUT OPTICALS", "MAA SAMALEI JEWELLERS", "NAYAK TEA HOUSE",
    };
    private static int shopNameIndex;

    public static void BuildAll(Transform parent)
    {
        rng = new System.Random(1803); // fixed seed: the same city every run
        occupied.Clear(); MapRects.Clear(); StreetLamps.Clear(); shopNameIndex = 0;
        Root = new GameObject("City").transform;
        Root.SetParent(parent, false);
        Transform statics = new GameObject("Static").transform; statics.SetParent(Root, false);

        BuildGround(statics);
        BuildRoads(statics);
        foreach (Rect r in CityMap.Reserved) occupied.Add(Expand(r, 1f));
        foreach (CityMap.Road r in CityMap.Roads) occupied.Add(Expand(r.Rect, r.main ? CityMap.SidewalkWidth + 1f : 1.2f));

        Landmarks.BuildStation(statics);
        Landmarks.BuildSquare(statics);
        Landmarks.BuildHome(statics);
        Landmarks.BuildShop(statics);
        Landmarks.BuildGarage(statics);
        Landmarks.BuildChaiStall(statics);

        BuildFrontage(statics);
        FillBlocks(statics);
        BuildStreetFurniture(statics);
        BuildBoundary(Root);

        StaticBatchingUtility.Combine(statics.gameObject);
    }

    private static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
    public static Rect Expand(Rect r, float m) => new Rect(r.xMin - m, r.yMin - m, r.width + 2 * m, r.height + 2 * m);

    public static void Register(Rect r, Color mapColor, bool block = true)
    {
        if (block) occupied.Add(r);
        MapRects.Add(new MapRect { rect = r, color = mapColor });
    }

    private static bool Free(Rect r)
    {
        if (Mathf.Abs(r.center.x) > CityMap.HalfSize - 8 || Mathf.Abs(r.center.y) > CityMap.HalfSize - 8) return false;
        foreach (Rect o in occupied) if (o.Overlaps(r)) return false;
        return true;
    }

    private static void BuildGround(Transform parent)
    {
        float s = CityMap.HalfSize * 2 + 60;
        Material grass = Build.TexMat("ground", Build.GroundTexture(), Color.white);
        GameObject g = Build.TiledBox("Ground", parent, new Vector3(0, -0.5f, 0), new Vector3(s, 1f, s), grass, 12, 12, true, false);
        g.isStatic = true;
    }

    private static void BuildRoads(Transform parent)
    {
        Material mainRoad = Build.TexMat("roadDash", Build.RoadTexture(true, false), Color.white);
        Material lane = Build.TexMat("roadPlain", Build.RoadTexture(false, false), new Color(0.95f, 0.93f, 0.9f));
        Material paving = Build.TexMat("paving", Build.PavingTexture(), Color.white);
        Material curb = Build.Mat(new Color(0.75f, 0.72f, 0.66f));
        int order = 0;
        foreach (CityMap.Road r in CityMap.Roads)
        {
            Vector3 c = new Vector3(r.center.x, 0, r.center.y);
            float y = 0.02f + 0.004f * order++;
            if (r.divided)
            {
                float half = (r.width - 2f) / 2f;
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 cc = c + (r.alongZ ? Vector3.right : Vector3.forward) * s * (1f + half / 2f);
                    Build.Strip(r.name + " carriageway", parent, cc, half, r.length, r.alongZ, mainRoad, half, 9f, y);
                }
                // Central median with plants, broken at the junctions.
                foreach (var seg in Segments(r, new[] { -14f, 14f, 100f, 120f, -100f, -80f }))
                {
                    Vector3 mc = r.alongZ ? new Vector3(r.center.x, 0.12f, seg.x) : new Vector3(seg.x, 0.12f, r.center.y);
                    Vector3 ms = r.alongZ ? new Vector3(2f, 0.24f, seg.y) : new Vector3(seg.y, 0.24f, 2f);
                    Build.Box("Median", parent, mc, ms, new Color(0.62f, 0.6f, 0.55f));
                    Build.Box("Median plants", parent, mc + Vector3.up * 0.2f, new Vector3(ms.x * 0.7f, 0.25f, ms.z * 0.98f), new Color(0.2f, 0.45f, 0.18f));
                }
            }
            else
            {
                Build.Strip(r.name, parent, c, r.width, r.length, r.alongZ, r.main ? mainRoad : lane, r.main ? r.width : r.width, r.main ? 9f : 12f, y);
            }
            Register(r.Rect, r.main ? new Color(0.42f, 0.42f, 0.44f) : new Color(0.5f, 0.48f, 0.45f), false);

            if (!r.main) continue;
            foreach (int s in new[] { -1, 1 })
            {
                float off = r.width / 2 + CityMap.SidewalkWidth / 2;
                Vector3 sc = c + (r.alongZ ? Vector3.right : Vector3.forward) * s * off;
                Build.Strip(r.name + " footpath", parent, sc, CityMap.SidewalkWidth, r.length, r.alongZ, paving, 2f, 2f, 0.09f, 0.1f);
                Vector3 kc = c + (r.alongZ ? Vector3.right : Vector3.forward) * s * (r.width / 2 + 0.1f);
                Vector3 ks = r.alongZ ? new Vector3(0.2f, 0.16f, r.length) : new Vector3(r.length, 0.16f, 0.2f);
                Build.Prim(PrimitiveType.Cube, "Kerb", parent, kc + Vector3.up * 0.06f, ks, curb);
            }
        }
        // Zebra crossings around Master Canteen Square.
        Material zebra = Build.TexMat("zebra", Build.ZebraTexture(), Color.white);
        Build.Strip("Zebra N", parent, new Vector3(0, 0, 11), 22, 4, false, zebra, 2, 4, 0.05f);
        Build.Strip("Zebra S", parent, new Vector3(0, 0, -11), 22, 4, false, zebra, 2, 4, 0.05f);
        Build.Strip("Zebra E", parent, new Vector3(14, 0, 0), 16, 4, true, zebra, 2, 4, 0.05f);
        Build.Strip("Zebra W", parent, new Vector3(-14, 0, 0), 16, 4, true, zebra, 2, 4, 0.05f);
    }

    /// <summary>Splits a road into median segments, leaving gaps around the given along-road ranges.</summary>
    private static List<Vector2> Segments(CityMap.Road r, float[] gaps)
    {
        var result = new List<Vector2>();
        float start = (r.alongZ ? r.center.y : r.center.x) - r.length / 2;
        float end = start + r.length;
        var cuts = new List<Vector2>();
        for (int i = 0; i < gaps.Length; i += 2) cuts.Add(new Vector2(gaps[i], gaps[i + 1]));
        cuts.Sort((a, b) => a.x.CompareTo(b.x));
        float cur = start;
        foreach (Vector2 cut in cuts)
        {
            if (cut.x > cur) result.Add(new Vector2((cur + cut.x) / 2, cut.x - cur));
            cur = Mathf.Max(cur, cut.y);
        }
        if (end > cur) result.Add(new Vector2((cur + end) / 2, end - cur));
        return result;
    }

    // ---------- Buildings ----------
    private static void BuildFrontage(Transform parent)
    {
        foreach (CityMap.Road r in CityMap.Roads)
        {
            foreach (int side in new[] { -1, 1 })
            {
                float setback = r.width / 2 + (r.main ? CityMap.SidewalkWidth + 1.2f : 1.5f);
                float along = -r.length / 2 + 4;
                while (along < r.length / 2 - 4)
                {
                    float w = R(9f, 16f), d = R(11f, 18f);
                    float centerAlong = along + w / 2;
                    float centerAcross = side * (setback + d / 2);
                    Vector2 c = r.alongZ
                        ? new Vector2(r.center.x + centerAcross, r.center.y + centerAlong)
                        : new Vector2(r.center.x + centerAlong, r.center.y + centerAcross);
                    Vector2 size = r.alongZ ? new Vector2(d, w) : new Vector2(w, d);
                    Rect rect = new Rect(c - size / 2, size);
                    if (Free(rect))
                    {
                        // Face the road: the front is the side pointing back towards it.
                        Vector3 front = r.alongZ ? new Vector3(-side, 0, 0) : new Vector3(0, 0, -side);
                        int floors = PickFloors(r.main ? 2 : 1, r.main ? 6 : 4);
                        bool shop = r.main ? rng.NextDouble() < 0.8 : rng.NextDouble() < 0.3;
                        Building(parent, rect, floors, front, shop);
                    }
                    along += w + R(0.4f, 2.5f);
                }
            }
        }
    }

    private static void FillBlocks(Transform parent)
    {
        const float cell = 17f;
        for (float x = -CityMap.HalfSize + 10; x < CityMap.HalfSize - 10; x += cell)
        {
            for (float z = -CityMap.HalfSize + 10; z < CityMap.HalfSize - 10; z += cell)
            {
                double roll = rng.NextDouble();
                if (roll < 0.62)
                {
                    float w = R(8f, 13f), d = R(8f, 13f);
                    Rect rect = new Rect(x + R(0, cell - w), z + R(0, cell - d), w, d);
                    if (!Free(rect)) continue;
                    Vector3 front = NearestRoadDirection(rect.center);
                    Building(parent, rect, PickFloors(1, 4), front, false);
                }
                else if (roll < 0.85)
                {
                    Vector2 p = new Vector2(x + R(2, cell - 2), z + R(2, cell - 2));
                    Rect rect = new Rect(p.x - 2, p.y - 2, 4, 4);
                    if (!Free(rect)) continue;
                    occupied.Add(rect);
                    Props.Tree(parent, new Vector3(p.x, 0, p.y), rng);
                }
            }
        }
    }

    private static Vector3 NearestRoadDirection(Vector2 p)
    {
        float best = float.MaxValue; Vector3 dir = Vector3.back;
        foreach (CityMap.Road r in CityMap.Roads)
        {
            Rect rr = r.Rect;
            Vector2 q = new Vector2(Mathf.Clamp(p.x, rr.xMin, rr.xMax), Mathf.Clamp(p.y, rr.yMin, rr.yMax));
            float dist = Vector2.Distance(p, q);
            if (dist < best)
            {
                best = dist;
                Vector2 d = q - p;
                dir = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector3(Mathf.Sign(d.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(d.y));
            }
        }
        return dir;
    }

    private static int PickFloors(int min, int max)
    {
        // Bhubaneswar is mostly 2-4 storeys; taller blocks are rarer.
        double t = rng.NextDouble();
        return Mathf.Clamp(min + (int)(t * t * (max - min + 1)), min, max);
    }

    public static void Building(Transform parent, Rect rect, int floors, Vector3 front, bool shop, Color? wallOverride = null, string signText = null)
    {
        const float floorH = 3.2f;
        float height = floors * floorH;
        Color wall = wallOverride ?? WallColors[rng.Next(WallColors.Length)];
        int style = rng.Next(3);
        Material facade = Build.TexMat("facade" + style, Build.FacadeTexture(style), wall);
        Vector3 c = new Vector3(rect.center.x, 0, rect.center.y);
        Transform b = new GameObject("Building").transform;
        b.SetParent(parent, false); b.localPosition = c;
        Vector3 size = new Vector3(rect.width, height, rect.height);

        if (shop)
        {
            // Ground floor as an open-fronted shop with a shutter and a painted signboard.
            Build.TiledBox("Upper floors", b, new Vector3(0, floorH + (height - floorH) / 2, 0), new Vector3(size.x, height - floorH, size.z), facade, floorH, floorH, false);
            Build.Box("Shop floor", b, new Vector3(0, floorH / 2, 0), new Vector3(size.x - 0.2f, floorH, size.z - 0.2f), wall * 0.85f);
            bool alongX = Mathf.Abs(front.z) > 0.5f;
            float faceW = alongX ? size.x : size.z;
            float faceOffset = (alongX ? size.z : size.x) / 2;
            Quaternion faceRot = Quaternion.LookRotation(-front);
            Material shutter = Build.TexMat("shutter", Build.ShutterTexture(), Color.white);
            Build.TiledBox("Shutter", b, front * (faceOffset + 0.03f) + Vector3.up * 1.4f, new Vector3(faceW * 0.85f, 2.8f, 0.06f), shutter, 2f, 2f, false, true, faceRot);
            Color signColor = Color.HSVToRGB((float)rng.NextDouble(), 0.75f, 0.75f);
            Build.Box("Signboard", b, front * (faceOffset + 0.12f) + Vector3.up * (floorH + 0.55f), new Vector3(faceW * 0.95f, 1.0f, 0.12f), signColor, false, faceRot);
            string name = signText ?? ShopNames[shopNameIndex++ % ShopNames.Length];
            float textHeight = Mathf.Min(0.55f, faceW * 0.85f / (name.Length * 0.62f));
            float charSize = textHeight * 10f / 64f; // TextMesh line height ~= fontSize * characterSize / 10
            Build.Label(name, b, front * (faceOffset + 0.2f) + Vector3.up * (floorH + 0.55f), faceRot, charSize, Color.white);
            // Sunshade over the shop.
            Build.Box("Awning", b, front * (faceOffset + 0.8f) + Vector3.up * (floorH - 0.1f), new Vector3(faceW, 0.08f, 1.6f), new Color(0.25f, 0.45f, 0.6f), false, faceRot);
            b.gameObject.AddComponent<BoxCollider>().center = new Vector3(0, height / 2, 0);
            b.GetComponent<BoxCollider>().size = size;
        }
        else
        {
            Build.TiledBox("Walls", b, new Vector3(0, height / 2, 0), size, facade, floorH, floorH, true);
        }

        // Roof: slab, parapet, the classic black water tank and sometimes a staircase room.
        Color roof = new Color(0.62f, 0.6f, 0.56f);
        Build.Box("Roof slab", b, new Vector3(0, height + 0.1f, 0), new Vector3(size.x + 0.3f, 0.2f, size.z + 0.3f), roof);
        Build.Box("Parapet N", b, new Vector3(0, height + 0.6f, size.z / 2), new Vector3(size.x + 0.3f, 0.8f, 0.2f), wall * 0.9f);
        Build.Box("Parapet S", b, new Vector3(0, height + 0.6f, -size.z / 2), new Vector3(size.x + 0.3f, 0.8f, 0.2f), wall * 0.9f);
        Build.Box("Parapet E", b, new Vector3(size.x / 2, height + 0.6f, 0), new Vector3(0.2f, 0.8f, size.z), wall * 0.9f);
        Build.Box("Parapet W", b, new Vector3(-size.x / 2, height + 0.6f, 0), new Vector3(0.2f, 0.8f, size.z), wall * 0.9f);
        Vector3 corner = new Vector3(size.x / 2 - 1.5f, height + 0.2f, size.z / 2 - 1.5f);
        if (rng.NextDouble() < 0.5) corner.x = -corner.x;
        Build.Box("Tank stand", b, corner + Vector3.up * 0.4f, new Vector3(1.6f, 0.8f, 1.6f), roof * 0.9f);
        Build.Cyl("Water tank", b, corner + Vector3.up * 1.6f, 1.3f, 1.6f, new Color(0.08f, 0.08f, 0.09f));
        if (rng.NextDouble() < 0.5)
            Build.Box("Stair room", b, new Vector3(-corner.x * 0.6f, height + 1.4f, -corner.z * 0.6f), new Vector3(3f, 2.6f, 3.2f), wall);

        Register(rect, Color.Lerp(wall, new Color(0.3f, 0.3f, 0.3f), 0.55f));
    }

    // ---------- Street furniture ----------
    private static void BuildStreetFurniture(Transform parent)
    {
        foreach (CityMap.Road r in CityMap.Roads)
        {
            if (r.main)
            {
                for (float a = -r.length / 2 + 8; a < r.length / 2 - 8; a += 16)
                {
                    foreach (int s in new[] { -1, 1 })
                    {
                        float across = s * (r.width / 2 + CityMap.SidewalkWidth - 0.5f);
                        Vector3 p = r.alongZ ? new Vector3(r.center.x + across, 0, r.center.y + a) : new Vector3(r.center.x + a, 0, r.center.y + across);
                        if (Mathf.Abs(p.x) < 16 && Mathf.Abs(p.z) < 16) continue;
                        if (Near(p, 2.5f)) continue;
                        if (((int)(a / 16)) % 2 == 0) Props.StreetLamp(parent, p, r.alongZ ? new Vector3(-s, 0, 0) : new Vector3(0, 0, -s));
                        else Props.Tree(parent, p, rng, 0.8f);
                    }
                }
            }
            else
            {
                // Electric poles with sagging wires on one side of every lane.
                Vector3 prev = Vector3.zero; bool hasPrev = false;
                for (float a = -r.length / 2 + 6; a < r.length / 2 - 6; a += 24)
                {
                    float across = r.width / 2 + 0.6f;
                    Vector3 p = r.alongZ ? new Vector3(r.center.x + across, 0, r.center.y + a) : new Vector3(r.center.x + a, 0, r.center.y + across);
                    if (CityMap.OnRoad(new Vector2(p.x, p.z), 0.3f) || Near(p, 1.2f)) { hasPrev = false; continue; }
                    Props.ElectricPole(parent, p, hasPrev ? prev : (Vector3?)null);
                    prev = p; hasPrev = true;
                }
            }
        }
        // A few cows resting by the roadside - very much part of the scenery.
        Props.Cow(parent, new Vector3(108, 0, 30), 30f);
        Props.Cow(parent, new Vector3(-120, 0, 104.5f), 100f);
        Props.Cow(parent, new Vector3(150, 0, -85.2f), 260f);
        Props.Cow(parent, new Vector3(-6.5f, 0, 60f), 10f);
    }

    private static bool Near(Vector3 p, float r)
    {
        Rect probe = new Rect(p.x - r, p.z - r, 2 * r, 2 * r);
        foreach (Rect o in occupied)
        {
            // Roads are in the occupied list too; only treat real objects as blockers here.
            if (o.width > 60 || o.height > 60) continue;
            if (o.Overlaps(probe)) return true;
        }
        return false;
    }

    private static void BuildBoundary(Transform parent)
    {
        float h = CityMap.HalfSize + 4;
        foreach (Vector3 d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
        {
            GameObject wall = new GameObject("World edge");
            wall.transform.SetParent(parent, false);
            wall.transform.position = d * h + Vector3.up * 10;
            var col = wall.AddComponent<BoxCollider>();
            col.size = Mathf.Abs(d.x) > 0 ? new Vector3(1, 20, h * 2) : new Vector3(h * 2, 20, 1);
        }
    }
}
