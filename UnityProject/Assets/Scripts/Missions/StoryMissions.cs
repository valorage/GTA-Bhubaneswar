using System.Collections.Generic;
using UnityEngine;

/// <summary>Story characters placed in the world by the bootstrap.</summary>
public static class StoryCast
{
    public static Pedestrian Maa, Rabi, Jagu, Shopkeeper;
}

// =====================================================================
// Mission 1: Khira Packet. Buy milk for Maa. The twist: the family owes
// Bapi Bhai Rs 40, which only he mentions. Maa sends you back if unpaid.
// =====================================================================
public class MilkRunMission : Mission
{
    private enum Stage { Shop, Home, Dues }
    private Stage stage;
    private bool talking;
    private float maaCooldown;

    public override Vector3 StartPoint => CityMap.MaaSpot + new Vector3(-1.4f, 0, -0.6f);
    public override string StartPrompt => "Talk to Maa";
    public override string MarkerHint => "Maa is calling you in the front yard. Talk to her (yellow marker).";

    public override void Begin()
    {
        if (!Game.flags.Contains("dues_paid")) Game.flags.Add("dues_owed");
        talking = true;
        Hud.PlayDialogue(data.intro, () =>
        {
            talking = false;
            Game.AddCash(100, "Maa gave you money for milk");
            stage = Stage.Shop;
            Objective = "Buy a milk packet at Bapi Bhai's store. Walk up to him and press E to talk.";
            Blip = CityMap.ShopCounterFront;
        });
    }

    public override void OnItemBought(string npcId, string itemId)
    {
        if (itemId != "milk" || stage != Stage.Shop) return;
        stage = Stage.Home;
        Objective = "Take the milk home to Maa.";
        Blip = CityMap.MaaSpot;
    }

    public override void Tick()
    {
        if (talking) return;
        if (stage == Stage.Dues && Game.flags.Contains("dues_paid"))
        {
            stage = Stage.Home;
            Objective = "Dues cleared. Go home to Maa.";
            Blip = CityMap.MaaSpot;
        }
        if (Game.HasItem("milk") && stage == Stage.Shop) OnItemBought("bapi_bhai", "milk");

        maaCooldown -= Time.deltaTime;
        if (Player.InVehicle || maaCooldown > 0f) return;
        if (Vector3.Distance(Player.transform.position, CityMap.MaaSpot) > 2.6f) return;

        if (!Game.HasItem("milk"))
        {
            if (stage == Stage.Shop) { Hud.Subtitle("Maa", Extra(1).odiaRoman, Extra(1).english, 4f); maaCooldown = 8f; }
            return;
        }
        if (!Game.flags.Contains("dues_paid"))
        {
            // The trick: Maa knew about the dues all along.
            Hud.Subtitle("Maa", Extra(0).odiaRoman, Extra(0).english, 6f);
            maaCooldown = 10f;
            stage = Stage.Dues;
            Objective = "Maa says the family owes Bapi Bhai Rs 40. Go back and pay him.";
            Blip = CityMap.ShopCounterFront;
            return;
        }
        talking = true;
        Game.TakeItem("milk");
        Hud.PlayDialogue(data.outro, Complete);
    }
}

// =====================================================================
// Mission 2: Chain Snatcher. Chase a snatcher through the lanes on a
// two-wheeler, knock him off, recover the chain, return it.
// =====================================================================
public class ChainSnatcherMission : Mission
{
    private enum Stage { Intro, Chase, Pickup, Return }
    private Stage stage;
    private Vehicle snatcherBike;
    private SnatcherRider rider;
    private Pedestrian sabita;
    private float closeTimer, lostTimer;

    public override Vector3 StartPoint => CityMap.BusStopSpot + new Vector3(0, 0, -1.6f);
    public override string StartPrompt => "Wait for the bus";
    public override string MarkerHint => "Head to the Master Canteen bus stop (yellow marker).";

    public override void Begin()
    {
        stage = Stage.Intro;
        var rng = new System.Random();
        var style = HumanStyle.Random(rng); style.female = true; style.height = 1.58f; style.shirt = new Color(0.75f, 0.15f, 0.4f); style.pants = style.shirt; style.accent = new Color(0.95f, 0.75f, 0.2f);
        sabita = Track(Pedestrian.Spawn(null, style, CityMap.BusStopSpot + new Vector3(-2.5f, 0, -0.6f), Quaternion.Euler(0, 90, 0), true, "Sabita Apa"));
        sabita.important = true;

        snatcherBike = Track(VehicleFactory.Create(VehicleKind.Motorbike, CityMap.SnatcherRoute[0], Quaternion.Euler(0, 90, 0), rng));
        var crook = new HumanStyle { skin = new Color(0.5f, 0.35f, 0.25f), shirt = new Color(0.1f, 0.1f, 0.1f), pants = new Color(0.2f, 0.2f, 0.25f), hair = Color.black, cap = true, height = 1.7f };
        VehicleFactory.AddDriver(snatcherBike, crook);
        rider = snatcherBike.gameObject.AddComponent<SnatcherRider>();
        rider.route = CityMap.SnatcherRoute;
        snatcherBike.gameObject.AddComponent<MissionTarget>().onHit = Caught;
        snatcherBike.name = "Chain snatcher";

        // A scooter with the key in it, right by the bus stop.
        if (Physics.OverlapSphere(CityMap.ScooterAtBusStop + Vector3.up, 1.2f).Length == 0)
            Track(TrafficManager.Park(VehicleKind.Scooter, CityMap.ScooterAtBusStop, Quaternion.Euler(0, 90, 0), null, rng));

        Hud.PlayDialogue(data.intro, () =>
        {
            stage = Stage.Chase;
            rider.running = true;
            Objective = "Chase the chain snatcher! Grab a two-wheeler (F) and ram him or ride alongside.";
            TimeLeft = 150f;
            Hud.Toast("Tip: the scooter by the bus stop has its key in it.", new Color(1f, 0.9f, 0.5f), 6f);
        });
    }

    public override void Tick()
    {
        if (stage == Stage.Chase && snatcherBike != null)
        {
            Blip = snatcherBike.transform.position;
            float d = Vector3.Distance(Player.Position, snatcherBike.transform.position);
            closeTimer = Player.InVehicle && d < 3.4f ? closeTimer + Time.deltaTime : 0f;
            if (closeTimer > 0.8f) { Caught(); return; }
            lostTimer = d > 170f ? lostTimer + Time.deltaTime : 0f;
            if (lostTimer > 5f) Fail("The snatcher got away.");
            else if (d > 120f) Objective = "He's getting away! Close the gap!";
            else Objective = "Chase the chain snatcher! Ram him or ride alongside him.";
        }
    }

    private void Caught()
    {
        if (stage != Stage.Chase) return;
        stage = Stage.Pickup;
        TimeLeft = null;
        rider.running = false;
        Vector3 at = snatcherBike.transform.position;
        // Bike goes down, rider sprawls on the road.
        var style = snatcherBike.rider != null ? snatcherBike.rider.style : HumanStyle.Random(new System.Random());
        VehicleFactory.RemoveDriver(snatcherBike);
        Object.Destroy(snatcherBike.GetComponent<MissionTarget>());
        snatcherBike.body.localRotation = Quaternion.Euler(0, 0, 80);
        var thief = Track(Pedestrian.Spawn(null, style, at + snatcherBike.transform.right * 1.5f, Quaternion.identity, true, "Snatcher"));
        thief.important = true;
        thief.rig.KnockDown(snatcherBike.transform.forward);
        Hud.Subtitle("Snatcher", Extra(0).odiaRoman, Extra(0).english, 3f);
        SoundFx.Punch(at);
        Hud.Shake(0.5f);

        Vector3 chainPos = at - snatcherBike.transform.right * 1.2f; chainPos.y = 0;
        var beacon = Track(Beacon.Create(chainPos, new Color(1f, 0.85f, 0.2f), 0.6f));
        Build.Prim(PrimitiveType.Cylinder, "Gold chain", beacon.transform, new Vector3(0, 0.08f, 0), new Vector3(0.35f, 0.02f, 0.35f), Build.Mat(new Color(1f, 0.8f, 0.2f), 0.9f, 1f));
        var pick = beacon.gameObject.AddComponent<Interactable>();
        pick.prompt = "Pick up the gold chain"; pick.radius = 2.2f;
        pick.onInteract = () =>
        {
            Object.Destroy(beacon.gameObject);
            Game.AddItem("gold_chain");
            SoundFx.UiPickup();
            stage = Stage.Return;
            Objective = "Return the chain to Sabita Apa at the Master Canteen bus stop.";
            Blip = sabita.transform.position;
            var give = sabita.gameObject.AddComponent<Interactable>();
            give.prompt = "Give the chain back to Sabita Apa"; give.radius = 2.8f;
            give.onInteract = () =>
            {
                if (stage != Stage.Return) return;
                Object.Destroy(give);
                Game.TakeItem("gold_chain");
                Hud.PlayDialogue(data.outro, Complete);
            };
        };
        Objective = "Got him! Grab the chain he dropped.";
        Blip = chainPos;
    }
}

// =====================================================================
// Mission 3: Jagu Bhai's Parcel. Timed delivery while a police checkpoint
// guards Master Canteen Square; a moral choice at the end.
// =====================================================================
public class JaguParcelMission : Mission
{
    private enum Stage { Intro, Deliver, Decide, ToPolice }
    private Stage stage;
    private bool searched;
    private Interactable handover;

    public override Vector3 StartPoint => CityMap.JaguSpot + new Vector3(1.6f, 0, 0.4f);
    public override string StartPrompt => "Talk to Jagu Bhai";
    public override string MarkerHint => "Someone at the railway station forecourt is looking for a delivery boy (yellow marker).";

    public override void Begin()
    {
        stage = Stage.Intro; searched = false;
        Hud.PlayDialogue(data.intro, () =>
        {
            stage = Stage.Deliver;
            Game.AddItem("parcel");
            TimeLeft = 180f;
            Objective = "Deliver the parcel to Rabi Motor Works in Unit-3 (Unit-3 Back Lane).";
            Blip = CityMap.GarageSpot;
            Hud.Toast("Word on the street: police have a checkpoint at Master Canteen Square today.", new Color(1f, 0.9f, 0.5f), 8f);
            BuildCheckpoint();
        });
        handover = Track(new GameObject("Rabi handover")).AddComponent<Interactable>();
        handover.transform.position = CityMap.GarageSpot;
        handover.prompt = "Hand over the parcel to Rabi"; handover.radius = 3f;
        handover.available = () => stage == Stage.Deliver;
        handover.onInteract = Deliver;
    }

    private void BuildCheckpoint()
    {
        var root = Track(new GameObject("Checkpoint")).transform;
        Props.Barricade(root, new Vector3(17f, 0, 6.6f), 90f);
        Props.Barricade(root, new Vector3(17f, 0, -6.6f), 90f);
        Props.Barricade(root, new Vector3(-17f, 0, 6.6f), 90f);
        Props.Barricade(root, new Vector3(-17f, 0, -6.6f), 90f);
        Props.Barricade(root, new Vector3(9.9f, 0, 16f), 0f);
        Props.Barricade(root, new Vector3(-9.9f, 0, -16f), 0f);
        Vector3[] guards = { new Vector3(17.5f, 0, 9.6f), new Vector3(-17.5f, 0, -9.6f), new Vector3(12.4f, 0, 17f), new Vector3(-12.4f, 0, -17f) };
        foreach (Vector3 g in guards)
        {
            var o = PoliceOfficer.Create(root, g);
            o.guard = true;
            o.transform.rotation = Quaternion.LookRotation(-g);
        }
    }

    public override void Tick()
    {
        if (stage == Stage.Deliver && !searched && Vector3.Distance(Player.Position, CityMap.Square) < 21f)
        {
            searched = true;
            Hud.Subtitle("Constable", Extra(3).odiaRoman, Extra(3).english, 4f);
            WantedSystem.Instance?.ReportCrime(2, "Police checkpoint! They want to search your parcel.");
            Objective = "Lose the police, then deliver the parcel to Rabi Motor Works.";
        }
        if (stage == Stage.Deliver && Vector3.Distance(Player.Position, CityMap.GarageSpot) < 6f && (WantedSystem.Instance?.Stars ?? 0) > 0)
            Objective = "Rabi won't take it with police on your tail. Lose them first!";
    }

    private void Deliver()
    {
        if ((WantedSystem.Instance?.Stars ?? 0) > 0)
        {
            Hud.Subtitle("Rabi", Extra(0).odiaRoman, Extra(0).english, 4f);
            return;
        }
        stage = Stage.Decide;
        TimeLeft = null;
        Hud.PlayDialogue(data.outro, () => Hud.Choose("The parcel is full of stolen phones. What do you do?", new[]
        {
            "Hand it to Rabi and take Jagu Bhai's Rs 500.",
            "Take the phones to the police outpost at the railway station.",
        }, OnChoice));
    }

    private void OnChoice(int option)
    {
        if (option == 0)
        {
            Game.TakeItem("parcel");
            Game.flags.Add("sided_with_jagu");
            Hud.PlayDialogue(new List<DialogueLine> { Extra(2) }, () =>
            {
                Hud.Toast("Jagu Bhai's crew now trusts you...", new Color(1f, 0.6f, 0.4f), 6f);
                Complete();
            });
            return;
        }
        stage = Stage.ToPolice;
        Objective = "Take the stolen phones to the police outpost at the railway station.";
        Blip = CityMap.PoliceBoothSpot;
        var inspector = Track(Pedestrian.Spawn(null, HumanStyle.Police(), CityMap.PoliceBoothSpot + new Vector3(1.5f, 0, -1f), Quaternion.Euler(0, 90, 0), true, "Inspector"));
        inspector.important = true;
        var give = inspector.gameObject.AddComponent<Interactable>();
        give.prompt = "Hand the stolen phones to the Inspector"; give.radius = 2.8f;
        give.available = () => stage == Stage.ToPolice;
        give.onInteract = () =>
        {
            stage = Stage.Intro;
            Game.TakeItem("parcel");
            Game.flags.Add("reported_jagu");
            RewardOverride = 200;
            Hud.PlayDialogue(new List<DialogueLine> { Extra(1) }, () =>
            {
                Hud.Toast("Jagu Bhai will not forget this...", new Color(1f, 0.6f, 0.4f), 6f);
                Complete();
            });
        };
    }
}
