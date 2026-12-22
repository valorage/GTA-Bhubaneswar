using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Layout data for the first playable area: the streets around Master Canteen Square,
/// Bhubaneswar. 1 unit = 1 metre. +Z is north, +X is east.
/// The layout is an approximation of the neighbourhood (Janpath running north-south,
/// the station road heading west to the railway station, Kharavel Nagar / Unit-3 lanes to the east),
/// not a survey-accurate map. Traffic keeps LEFT, as in India.
/// </summary>
public static class CityMap
{
    public const float HalfSize = 250f;

    public struct Road
    {
        public string name; public Vector2 center; public float width; public float length; public bool alongZ;
        public bool main; public bool divided;
        public Rect Rect => alongZ
            ? new Rect(center.x - width / 2, center.y - length / 2, width, length)
            : new Rect(center.x - length / 2, center.y - width / 2, length, width);
    }

    public static readonly Road[] Roads =
    {
        new Road { name = "Janpath", center = new Vector2(0, 0), width = 22, length = 500, alongZ = true, main = true, divided = true },
        new Road { name = "Station Road", center = new Vector2(50, 0), width = 16, length = 400, alongZ = false, main = true },
        new Road { name = "Kharavel Nagar Lane", center = new Vector2(40, 110), width = 8, length = 380, alongZ = false },
        new Road { name = "Unit-3 Back Lane", center = new Vector2(40, -90), width = 8, length = 380, alongZ = false },
        new Road { name = "Unit-3 Market Lane", center = new Vector2(100, 0), width = 8, length = 360, alongZ = true },
        new Road { name = "Station Colony Lane", center = new Vector2(-150, 0), width = 8, length = 220, alongZ = true },
        new Road { name = "East Lane", center = new Vector2(200, 10), width = 8, length = 200, alongZ = true },
    };

    public const float SidewalkWidth = 3f;

    // ---------- Key places ----------
    public static readonly Vector3 Square = new Vector3(0, 0, 0);
    public static readonly Vector3 PlayerSpawn = new Vector3(110f, 0, 71.5f);
    public static readonly Rect HomeRect = new Rect(107.5f, 63.5f, 17, 17);
    public static readonly Vector3 MaaSpot = new Vector3(110.5f, 0, 76f);
    public static readonly Rect ShopRect = new Rect(53, 116, 14, 11);
    public static readonly Vector3 ShopkeeperSpot = new Vector3(60, 0, 117.6f);
    public static readonly Vector3 ShopCounterFront = new Vector3(60, 0, 114.5f);
    public static readonly Rect BusStopRect = new Rect(14, 12, 16, 8);
    public static readonly Vector3 BusStopSpot = new Vector3(22, 0, 14.2f);
    public static readonly Rect ChaiRect = new Rect(14, -24, 14, 12);
    public static readonly Vector3 ChaiwalaSpot = new Vector3(21, 0, -18.6f);
    public static readonly Rect GarageRect = new Rect(148, -114, 24, 18);
    public static readonly Vector3 GarageSpot = new Vector3(160, 0, -97.5f);
    public static readonly Rect StationArea = new Rect(-250, -70, 96, 140);
    public static readonly Vector3 StationFront = new Vector3(-170, 0, 0);
    public static readonly Vector3 PoliceBoothSpot = new Vector3(-166, 0, 28);
    public static readonly Vector3 JaguSpot = new Vector3(-163, 0, -24);
    public static readonly Vector3 ScooterAtHome = new Vector3(109.6f, 0, 67f);
    public static readonly Vector3 ScooterAtBusStop = new Vector3(32f, 0, 11.2f);
    // Mission 4: Mamu arrives by train; a dahibara-aloodum cart on the Station Road shoulder (clear of the +4 m lane).
    public static readonly Vector3 MamuPickupSpot = new Vector3(-165f, 0, 6f);
    public static readonly Vector3 DahibaraCart = new Vector3(-70f, 0, 7.3f);
    public static readonly Vector3 DahibaraCartFront = new Vector3(-70f, 0, 5.6f);

    public static readonly Rect[] Reserved =
    {
        HomeRect, ShopRect, BusStopRect, ChaiRect, GarageRect, StationArea,
        new Rect(-14, -14, 28, 28), // junction itself
    };

    // ---------- Areas (for the HUD) ----------
    public static string AreaName(Vector3 p)
    {
        if (p.x < -146) return "Bhubaneswar Railway Station";
        if (Mathf.Abs(p.x) < 30 && Mathf.Abs(p.z) < 30) return "Master Canteen Square";
        if (Mathf.Abs(p.x) < 16) return p.z > 0 ? "Janpath (towards Ram Mandir)" : "Janpath (towards Rajmahal)";
        if (p.x > 12 && p.z > 30) return "Kharavel Nagar";
        if (p.x > 12 && p.z < -30) return "Unit-3";
        if (p.x > 12) return "Station Road, Unit-3 Market";
        return p.z > 0 ? "Station Colony (North)" : "Station Colony (South)";
    }

    public static bool OnRoad(Vector2 p, float margin = 0f)
    {
        foreach (Road r in Roads)
        {
            Rect rr = r.Rect;
            if (p.x > rr.xMin - margin && p.x < rr.xMax + margin && p.y > rr.yMin - margin && p.y < rr.yMax + margin) return true;
        }
        return false;
    }

    // ---------- Traffic lanes ----------
    public class Lane
    {
        public string name; public Vector3 start, end, dir; public float length; public float speed;
        public bool smallVehiclesOnly;
        public float stopDistance = -1f;      // distance along the lane of the Master Canteen stop line
        public bool northSouth;               // which signal phase controls it
        public Vector3 Point(float d) => start + dir * d;
    }

    private static List<Lane> lanes;
    public static List<Lane> Lanes
    {
        get
        {
            if (lanes != null) return lanes;
            lanes = new List<Lane>();
            foreach (Road r in Roads)
            {
                float[] offsets = r.width >= 20 ? new[] { 3.6f, 7.4f } : r.width >= 14 ? new[] { 4f } : new[] { 2f };
                foreach (float off in offsets)
                {
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Vector3 a, b;
                        if (r.alongZ)
                        {
                            // Keep left: northbound (+z) drives on the west (-x) half.
                            float x = r.center.x + (sign > 0 ? -off : off);
                            float z0 = r.center.y - r.length / 2 + 2, z1 = r.center.y + r.length / 2 - 2;
                            a = new Vector3(x, 0, sign > 0 ? z0 : z1); b = new Vector3(x, 0, sign > 0 ? z1 : z0);
                        }
                        else
                        {
                            // Eastbound (+x) drives on the north (+z) half.
                            float z = r.center.y + (sign > 0 ? off : -off);
                            float x0 = r.center.x - r.length / 2 + 2, x1 = r.center.x + r.length / 2 - 2;
                            a = new Vector3(sign > 0 ? x0 : x1, 0, z); b = new Vector3(sign > 0 ? x1 : x0, 0, z);
                        }
                        var lane = new Lane
                        {
                            name = r.name + (sign > 0 ? " +" : " -") + off,
                            start = a, end = b, dir = (b - a).normalized, length = Vector3.Distance(a, b),
                            speed = r.main ? 11f : 6.5f, smallVehiclesOnly = !r.main, northSouth = r.alongZ,
                        };
                        if (r.main)
                        {
                            // Stop line 2 m before the junction box (x ±11, z ±8).
                            float half = r.alongZ ? 8f : 11f;
                            float along = Vector3.Dot(Square - a, lane.dir);
                            if (along > 0 && along < lane.length) lane.stopDistance = along - half - 2.5f;
                        }
                        lanes.Add(lane);
                    }
                }
            }
            return lanes;
        }
    }

    // ---------- Pedestrian walkways ----------
    public struct Walkway { public Vector3 a, b; }
    private static List<Walkway> walkways;
    public static List<Walkway> Walkways
    {
        get
        {
            if (walkways != null) return walkways;
            walkways = new List<Walkway>();
            foreach (Road r in Roads)
            {
                float off = r.width / 2 + (r.main ? SidewalkWidth / 2 : 0.9f);
                for (int s = -1; s <= 1; s += 2)
                {
                    if (r.alongZ)
                    {
                        float x = r.center.x + s * off;
                        walkways.Add(new Walkway { a = new Vector3(x, 0, r.center.y - r.length / 2 + 5), b = new Vector3(x, 0, r.center.y + r.length / 2 - 5) });
                    }
                    else
                    {
                        float z = r.center.y + s * off;
                        walkways.Add(new Walkway { a = new Vector3(r.center.x - r.length / 2 + 5, 0, z), b = new Vector3(r.center.x + r.length / 2 - 5, 0, z) });
                    }
                }
            }
            return walkways;
        }
    }

    /// <summary>Snatcher escape route for mission 2: a loop through lanes around the square.</summary>
    public static readonly Vector3[] SnatcherRoute =
    {
        new Vector3(30, 0, 4), new Vector3(98, 0, 4), new Vector3(98, 0, 108), new Vector3(-148, 0, 108),
        new Vector3(-148, 0, -88), new Vector3(98, 0, -88), new Vector3(98, 0, -4), new Vector3(16, 0, -4),
        new Vector3(5, 0, -20), new Vector3(5, 0, -88), new Vector3(198, 0, -88),
        new Vector3(198, 0, 108), new Vector3(102, 0, 108), new Vector3(102, 0, -4), new Vector3(30, 0, -4),
    };
}
