using System.Collections.Generic;
using UnityEngine;

// =====================================================================
// Mission 4: Mamu Asuchhanti (Mamu is coming). Maa sends Subham to the
// railway station on the scooty to fetch her brother. On the way home
// Mamu insists on stopping for Dahibara Aloodum at a roadside cart.
// =====================================================================
public class MamuStationMission : Mission
{
    private enum Stage { Intro, ToStation, ToCart, Eating, ToHome, Done }
    private Stage stage;
    private bool talking;
    private Pedestrian mamu;          // Mamu standing on the ground (at the station, or when you get off)
    private HumanoidRig pillion;      // Mamu sitting behind you on a two-wheeler
    private Vehicle carrying;         // vehicle Mamu is riding in
    private Transform cart;
    private float nagCooldown, crashCooldown, lastSpeed;

    private static readonly HumanStyle MamuStyle = new HumanStyle
    {
        skin = new Color(0.56f, 0.4f, 0.28f), pants = new Color(0.32f, 0.32f, 0.34f), hair = new Color(0.22f, 0.21f, 0.2f), height = 1.72f,
        pattern = ClothPattern.SmallCheck, shirt = new Color(0.62f, 0.76f, 0.88f), shirtDark = new Color(0.35f, 0.5f, 0.7f), shirtLight = new Color(0.95f, 0.97f, 1f),
        collar = true, sleeves = Sleeves.Long, moustache = true, glasses = true, watch = true, hairStyle = HairStyle.Receding, build = 1.08f,
        shoes = Footwear.Formal, shoeColor = new Color(0.3f, 0.16f, 0.08f), faceSeed = 61, detailed = true,
    };

    private bool MamuRiding => carrying != null;

    public override Vector3 StartPoint => CityMap.MaaSpot + new Vector3(-1.4f, 0, 0.9f);
    public override string StartPrompt => "Talk to Maa";
    public override string MarkerHint => "Maa wants you at home again (yellow marker).";

    public override void Begin()
    {
        stage = Stage.Intro; talking = true; carrying = null; pillion = null;
        SpawnMamuAt(CityMap.MamuPickupSpot, Quaternion.Euler(0, 90, 0));
        EnsureScooter();
        BuildCart();
        Hud.PlayDialogue(data.intro, () =>
        {
            talking = false;
            stage = Stage.ToStation;
            Objective = "Ride your scooty to Bhubaneswar Railway Station and pick up Mamu.";
            Blip = CityMap.MamuPickupSpot;
        });
    }

    public override void Tick()
    {
        if (talking || stage == Stage.Done) return;
        nagCooldown -= Time.deltaTime;
        crashCooldown -= Time.deltaTime;
        Vehicle pv = Player.vehicle;

        // Got off the vehicle with Mamu on it: he climbs off too and waits.
        if (MamuRiding && pv != carrying) Dismount();

        if (!MamuRiding)
        {
            if (mamu == null) return;
            Blip = mamu.transform.position;
            float d = Vector3.Distance(Player.Position, mamu.transform.position);
            if (stage == Stage.ToStation && d > 12f) { Objective = "Ride your scooty to Bhubaneswar Railway Station and pick up Mamu."; return; }
            if (stage != Stage.ToStation && d > 12f) { Objective = "You left Mamu behind! Go back for him."; return; }
            if (d > 8f) return;

            if (pv != null && CanCarry(pv))
            {
                if (Mathf.Abs(pv.Speed) < 3f) PickUp(pv);
                else Objective = "Slow down next to Mamu.";
            }
            else if (pv != null)
            {
                Objective = "Mamu can't ride on that. Bring a scooty, bike or car.";
            }
            else if (nagCooldown <= 0f)
            {
                Hud.Subtitle("Mamu", Extra(2).odiaRoman, Extra(2).english, 4f);
                nagCooldown = 9f;
                Objective = "Mamu won't walk with all his luggage. Bring the scooty to him.";
            }
            return;
        }

        // Riding with Mamu.
        float speed = Mathf.Abs(carrying.Speed);
        if (lastSpeed - speed > 7f && crashCooldown <= 0f)
        {
            Hud.Subtitle("Mamu", Extra(8).odiaRoman, Extra(8).english, 3f);
            crashCooldown = 8f;
        }
        lastSpeed = speed;

        if (stage == Stage.ToCart)
        {
            Blip = CityMap.DahibaraCartFront;
            Objective = "Mamu wants Dahibara Aloodum. Stop at the cart on Station Road.";
            if (Vector3.Distance(Player.Position, CityMap.DahibaraCartFront) < 7f && speed < 3f) EatAtCart();
        }
        else if (stage == Stage.ToHome)
        {
            Blip = CityMap.MaaSpot;
            Objective = "Take Mamu home to Maa.";
            if (Vector3.Distance(Player.Position, CityMap.MaaSpot) < 11f && speed < 3f) ArriveHome();
        }
    }

    // ---------- Mamu on and off the vehicle ----------
    private static bool CanCarry(Vehicle v) => v != null && v.kind != VehicleKind.Bus;

    private void PickUp(Vehicle v)
    {
        bool first = stage == Stage.ToStation;
        Board(v);
        if (!first) { Hud.Toast("Mamu is back on.", new Color(0.8f, 1f, 0.8f), 2.5f); return; }
        talking = true;
        Hud.PlayDialogue(new List<DialogueLine> { Extra(0), Extra(1) }, () =>
        {
            talking = false;
            stage = Stage.ToCart;
            Hud.Toast("Find the Dahibara Aloodum cart on Station Road, on your way home.", new Color(1f, 0.9f, 0.5f), 6f);
        });
    }

    private void Board(Vehicle v)
    {
        if (mamu != null) { Object.Destroy(mamu.gameObject); mamu = null; }
        carrying = v;
        lastSpeed = Mathf.Abs(v.Speed);
        if (v.twoWheeler)
        {
            // Sits behind the rider, suitcase wedged against his leg on the footboard.
            pillion = Track(HumanoidRig.Create(v.body, MamuStyle, "Mamu (pillion)"));
            pillion.transform.localPosition = v.seatLocal + new Vector3(0, 0.0f, -0.42f);
            pillion.SitPillion();
            Build.Box("Suitcase", pillion.transform, new Vector3(0.34f, 0.62f, 0.12f), new Vector3(0.14f, 0.4f, 0.34f), new Color(0.35f, 0.2f, 0.12f));
        }
    }

    private void Dismount()
    {
        Vehicle v = carrying;
        carrying = null;
        if (pillion != null) { Object.Destroy(pillion.gameObject); pillion = null; }
        Vector3 at = v != null ? v.transform.position - v.transform.right * (v.width / 2 + 0.8f) : Player.transform.position + Vector3.left;
        at.y = 0f;
        Quaternion face = v != null ? Quaternion.LookRotation(Vector3.ProjectOnPlane(v.transform.forward, Vector3.up)) : Quaternion.identity;
        SpawnMamuAt(at, face);
        if (stage == Stage.ToCart || stage == Stage.ToHome)
        {
            Hud.Subtitle("Mamu", Extra(3).odiaRoman, Extra(3).english, 3.5f);
            nagCooldown = 6f;
        }
    }

    private void SpawnMamuAt(Vector3 pos, Quaternion rot)
    {
        mamu = Track(Pedestrian.Spawn(null, MamuStyle, pos, rot, true, "Mamu"));
        mamu.important = true;
        Build.Box("Suitcase", mamu.transform, new Vector3(0.45f, 0.3f, 0.05f), new Vector3(0.45f, 0.55f, 0.2f), new Color(0.35f, 0.2f, 0.12f), true);
        Build.Box("Handle", mamu.transform, new Vector3(0.45f, 0.62f, 0.05f), new Vector3(0.18f, 0.06f, 0.04f), new Color(0.1f, 0.1f, 0.1f));
        Build.Box("Jhola bag", mamu.transform, new Vector3(-0.3f, 0.85f, 0.02f), new Vector3(0.1f, 0.38f, 0.3f), new Color(0.85f, 0.75f, 0.45f));
    }

    private void EnsureScooter()
    {
        GameObject own = GameObject.Find("Subham's scooter");
        if (own != null && Vector3.Distance(own.transform.position, CityMap.ScooterAtHome) < 30f) return;
        if (Physics.OverlapSphere(CityMap.ScooterAtHome + Vector3.up, 1.2f, ~0, QueryTriggerInteraction.Ignore).Length > 0) return;
        Vehicle v = Track(TrafficManager.Park(VehicleKind.Scooter, CityMap.ScooterAtHome, Quaternion.identity, null, new System.Random(3)));
        v.name = "Subham's scooter";
    }

    // ---------- The Dahibara Aloodum cart ----------
    private void BuildCart()
    {
        cart = Track(new GameObject("Dahibara Aloodum cart")).transform;
        cart.position = CityMap.DahibaraCart;
        cart.rotation = Quaternion.identity; // serving side (local -z) faces the road
        Color wood = new Color(0.62f, 0.38f, 0.2f), steel = new Color(0.82f, 0.82f, 0.85f), blue = new Color(0.15f, 0.4f, 0.75f);

        Build.Box("Cart body", cart, new Vector3(0, 0.75f, 0), new Vector3(2.2f, 0.5f, 0.9f), blue, true);
        Build.Box("Cart top", cart, new Vector3(0, 1.02f, 0), new Vector3(2.3f, 0.05f, 1.0f), wood);
        foreach (float x in new[] { -0.75f, 0.75f })
            foreach (float z in new[] { -0.5f, 0.5f })
                Build.Cyl("Cart wheel", cart, new Vector3(x, 0.3f, z), 0.6f, 0.08f, new Color(0.1f, 0.1f, 0.1f), false, Quaternion.Euler(90, 0, 0));
        Build.Box("Handle bar", cart, new Vector3(1.4f, 0.9f, 0), new Vector3(0.7f, 0.05f, 0.7f), wood * 0.8f);

        // Big steel handis: dahi water, dahibara, aloodum, ghuguni.
        float[] xs = { -0.8f, -0.25f, 0.3f, 0.82f };
        Color[] tops = { new Color(0.95f, 0.95f, 0.9f), new Color(0.92f, 0.86f, 0.7f), new Color(0.6f, 0.36f, 0.15f), new Color(0.85f, 0.62f, 0.25f) };
        for (int i = 0; i < xs.Length; i++)
        {
            Build.Cyl("Handi", cart, new Vector3(xs[i], 1.2f, 0.12f), 0.42f, 0.32f, steel);
            Build.Cyl("Food", cart, new Vector3(xs[i], 1.37f, 0.12f), 0.38f, 0.02f, tops[i]);
        }
        Build.Box("Sev tray", cart, new Vector3(0, 1.08f, -0.32f), new Vector3(0.9f, 0.06f, 0.25f), new Color(0.95f, 0.75f, 0.25f));
        // Umbrella on a pole.
        Build.Cyl("Umbrella pole", cart, new Vector3(-1f, 1.6f, 0.3f), 0.05f, 2.2f, new Color(0.3f, 0.3f, 0.3f));
        Build.Cyl("Umbrella", cart, new Vector3(-0.6f, 2.72f, 0.1f), 2.6f, 0.08f, new Color(0.85f, 0.2f, 0.15f));
        Build.Cyl("Umbrella band", cart, new Vector3(-0.6f, 2.66f, 0.1f), 2.62f, 0.05f, new Color(0.98f, 0.85f, 0.2f));
        Build.Box("Name board", cart, new Vector3(0, 0.75f, -0.46f), new Vector3(2.0f, 0.4f, 0.02f), new Color(0.98f, 0.85f, 0.2f));
        Build.Label("DAHIBARA ALOODUM", cart, new Vector3(0, 0.8f, -0.48f), Quaternion.LookRotation(Vector3.forward), Props.TextSize(0.22f), new Color(0.7f, 0.1f, 0.1f));
        Build.Label("Rs 20 / plate", cart, new Vector3(0, 0.63f, -0.48f), Quaternion.LookRotation(Vector3.forward), Props.TextSize(0.12f), new Color(0.1f, 0.1f, 0.1f));

        var vendorStyle = new HumanStyle
        {
            skin = new Color(0.47f, 0.33f, 0.22f), shirt = new Color(0.95f, 0.95f, 0.92f), pants = new Color(0.9f, 0.88f, 0.8f),
            hair = new Color(0.12f, 0.12f, 0.12f), lungi = true, moustache = true, height = 1.66f,
            vest = true, beardStyle = BeardStyle.Stubble, shoes = Footwear.Sandals, shoeColor = new Color(0.3f, 0.22f, 0.15f), faceSeed = 71,
        };
        Vector3 vendorPos = CityMap.DahibaraCart + new Vector3(0.2f, 0, 1.05f);
        var vendor = Track(Pedestrian.Spawn(null, vendorStyle, vendorPos, Quaternion.Euler(0, 180, 0), true, "Dahibara wala"));
        vendor.important = true;
    }

    private void EatAtCart()
    {
        stage = Stage.Eating;
        talking = true;
        Hud.PlayDialogue(new List<DialogueLine> { Extra(4), Extra(5) }, () =>
        {
            bool paid = Game.TrySpend(40);
            if (paid)
            {
                Game.flags.Add("treated_mamu");
                Hud.Toast("-Rs 40  Two plates of Dahibara Aloodum", new Color(1f, 0.8f, 0.5f), 4f);
            }
            else Hud.Toast("Not enough cash, so Mamu pays for the plates.", new Color(1f, 0.9f, 0.6f), 4f);
            ServePlates();
            SoundFx.UiPickup();
            Hud.PlayDialogue(new List<DialogueLine> { Extra(6), Extra(7) }, () =>
            {
                talking = false;
                stage = Stage.ToHome;
            });
        });
    }

    private void ServePlates()
    {
        // Two leaf donas on the cart: dahibara swimming in dahi, aloodum and ghuguni on top, sev sprinkled.
        foreach (float x in new[] { -0.35f, 0.35f })
        {
            GameObject dona = Build.Cyl("Leaf dona", cart, new Vector3(x, 1.09f, -0.3f), 0.3f, 0.08f, new Color(0.35f, 0.5f, 0.2f));
            Build.Cyl("Dahi", dona.transform, new Vector3(0, 0.6f, 0), 0.85f, 0.25f, new Color(0.96f, 0.95f, 0.9f));
            Build.Ball("Bara", cart, new Vector3(x - 0.05f, 1.15f, -0.3f), new Vector3(0.1f, 0.05f, 0.1f), new Color(0.88f, 0.75f, 0.5f));
            Build.Ball("Aloodum", cart, new Vector3(x + 0.06f, 1.16f, -0.28f), new Vector3(0.07f, 0.06f, 0.07f), new Color(0.6f, 0.32f, 0.12f));
            Build.Ball("Sev", cart, new Vector3(x, 1.17f, -0.32f), new Vector3(0.12f, 0.02f, 0.1f), new Color(0.95f, 0.75f, 0.25f));
        }
    }

    // ---------- Home ----------
    private void ArriveHome()
    {
        stage = Stage.Done;
        talking = true;
        Vehicle v = carrying;
        carrying = null;
        if (pillion != null) { Object.Destroy(pillion.gameObject); pillion = null; }
        // Mamu stays at home with Maa for the rest of the session (not tracked, so not cleaned up).
        var stay = Pedestrian.Spawn(null, MamuStyle, CityMap.MaaSpot + new Vector3(0.6f, 0, -1.2f), Quaternion.Euler(0, -90, 0), true, "Mamu");
        stay.important = true;
        Game.flags.Add("mamu_visited");

        var lines = new List<DialogueLine>();
        if (data.outro.Count > 0) lines.Add(data.outro[0]);
        lines.Add(Game.flags.Contains("treated_mamu") ? Extra(9) : Extra(10));
        for (int i = 1; i < data.outro.Count; i++) lines.Add(data.outro[i]);
        Hud.PlayDialogue(lines, Complete);
    }
}
