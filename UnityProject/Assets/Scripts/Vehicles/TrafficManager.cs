using System.Collections.Generic;
using UnityEngine;

/// <summary>Fills the lanes with traffic and places parked vehicles.</summary>
public static class TrafficManager
{
    public static readonly List<Vehicle> All = new List<Vehicle>();

    public static void Spawn(Transform parent)
    {
        var rng = new System.Random(77);
        All.Clear();
        foreach (CityMap.Lane lane in CityMap.Lanes)
        {
            int count = lane.smallVehiclesOnly ? Mathf.Max(1, (int)(lane.length / 140f)) : (int)(lane.length / 70f);
            float spacing = lane.length / Mathf.Max(1, count);
            for (int i = 0; i < count; i++)
            {
                float d = i * spacing + (float)rng.NextDouble() * spacing * 0.5f;
                if (lane.stopDistance > 0 && Mathf.Abs(d - lane.stopDistance) < 25f) d += 30f; // keep the junction clear at start
                if (d > lane.length - 5) continue;
                VehicleKind kind = PickKind(rng, lane.smallVehiclesOnly);
                Vehicle v = VehicleFactory.Create(kind, lane.Point(d), Quaternion.LookRotation(lane.dir), rng, parent);
                VehicleFactory.AddDriver(v, HumanStyle.Random(rng));
                var agent = v.gameObject.AddComponent<TrafficAgent>();
                agent.lane = lane; agent.distance = d;
                All.Add(v);
            }
        }

        // Parked vehicles: autos at the station stand, a few cars and bikes along the lanes.
        for (int i = 0; i < 6; i++)
            Park(VehicleKind.Auto, new Vector3(-158f, 0, -38f + i * 3.2f), Quaternion.Euler(0, 90, 0), parent, rng);
        Park(VehicleKind.Taxi, new Vector3(-160f, 0, 34f), Quaternion.Euler(0, 180, 0), parent, rng);
        Park(VehicleKind.Hatchback, new Vector3(-160f, 0, 42f), Quaternion.Euler(0, 180, 0), parent, rng);
        Park(VehicleKind.Motorbike, new Vector3(64f, 0, 114.9f), Quaternion.Euler(0, 200, 0), parent, rng);
        Park(VehicleKind.Hatchback, new Vector3(160f, 0, -103f), Quaternion.Euler(0, 15, 0), parent, rng); // in the garage
        Park(VehicleKind.Motorbike, new Vector3(-12.6f + 25f, 0, -12.3f), Quaternion.Euler(0, 90, 0), parent, rng);
        Park(VehicleKind.Sedan, new Vector3(140f, 0, 9.6f), Quaternion.Euler(0, 270, 0), parent, rng);
    }

    public static Vehicle Park(VehicleKind kind, Vector3 pos, Quaternion rot, Transform parent, System.Random rng)
    {
        Vehicle v = VehicleFactory.Create(kind, pos, rot, rng, parent);
        v.name = "Parked " + kind;
        All.Add(v);
        return v;
    }

    private static VehicleKind PickKind(System.Random rng, bool small)
    {
        double r = rng.NextDouble();
        if (small) return r < 0.45 ? VehicleKind.Scooter : r < 0.8 ? VehicleKind.Motorbike : VehicleKind.Auto;
        if (r < 0.22) return VehicleKind.Scooter;
        if (r < 0.38) return VehicleKind.Motorbike;
        if (r < 0.55) return VehicleKind.Auto;
        if (r < 0.72) return VehicleKind.Hatchback;
        if (r < 0.84) return VehicleKind.Sedan;
        if (r < 0.93) return VehicleKind.Taxi;
        return VehicleKind.Bus;
    }
}
