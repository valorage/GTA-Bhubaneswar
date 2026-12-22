using UnityEngine;

public enum ClothPattern { Solid, Plaid, Stripes, SmallCheck }
public enum Sleeves { Short, Rolled, Long }
public enum Footwear { Sneakers, Sandals, Formal }
public enum HairStyle { Crop, Quiff, SidePart, Curly, Receding }
public enum BeardStyle { None, Full, Goatee, Stubble }

/// <summary>Look of a generated person.</summary>
public struct HumanStyle
{
    public Color skin, shirt, pants, hair;
    public bool female, police, lungi, cap, moustache;
    public float height; // metres
    public Color? accent; // saree border / dupatta

    // Clothing detail (defaults give a plain short-sleeved shirt, trousers and dark shoes).
    public ClothPattern pattern;
    public Color shirtDark, shirtLight;   // pattern colours (plaid bands / stripes / checks)
    public Sleeves sleeves;
    public bool collar, untucked, jeans, vest;
    public Footwear shoes;
    public Color shoeColor, shoeAccent;
    public bool beard, quiff, watch;      // beard = full beard, quiff = swept-up hair (shortcuts for beardStyle / hairStyle)
    public HairStyle hairStyle;
    public BeardStyle beardStyle;
    public bool glasses;
    public int faceSeed;                  // shapes the face: every person looks different (0 = derived from the rest of the style)
    public float build;                   // 1 = average, ~1.12 = stocky
    public bool pocketsIdle;              // hands in pockets when standing still
    public bool detailed;                 // buttons and placket: story characters and the player only

    private static readonly Color[] Skins = { new Color(0.55f, 0.38f, 0.26f), new Color(0.62f, 0.45f, 0.32f), new Color(0.45f, 0.3f, 0.2f), new Color(0.7f, 0.52f, 0.38f) };
    private static readonly Color[] Shirts =
    {
        new Color(0.9f, 0.9f, 0.88f), new Color(0.2f, 0.35f, 0.7f), new Color(0.75f, 0.2f, 0.2f), new Color(0.3f, 0.55f, 0.35f),
        new Color(0.95f, 0.75f, 0.2f), new Color(0.55f, 0.4f, 0.7f), new Color(0.4f, 0.75f, 0.85f), new Color(0.85f, 0.5f, 0.6f),
        new Color(0.95f, 0.55f, 0.2f), new Color(0.15f, 0.15f, 0.18f), new Color(0.6f, 0.75f, 0.45f), new Color(0.45f, 0.25f, 0.2f),
        new Color(0.2f, 0.55f, 0.6f), new Color(0.98f, 0.92f, 0.75f),
    };
    private static readonly Color[] Pants = { new Color(0.15f, 0.18f, 0.3f), new Color(0.25f, 0.25f, 0.25f), new Color(0.75f, 0.7f, 0.6f), new Color(0.35f, 0.3f, 0.25f) };
    private static readonly Color[] Denims = { new Color(0.22f, 0.38f, 0.64f), new Color(0.14f, 0.22f, 0.4f), new Color(0.3f, 0.32f, 0.36f) };

    // A few fixed palettes so a crowd shares a handful of textures. {base, dark bands, light lines}
    private static readonly Color[][] PlaidPalettes =
    {
        new[] { new Color(0.16f, 0.34f, 0.66f), new Color(0.07f, 0.15f, 0.38f), new Color(0.68f, 0.78f, 0.92f) },  // blue
        new[] { new Color(0.68f, 0.14f, 0.14f), new Color(0.32f, 0.05f, 0.06f), new Color(0.95f, 0.85f, 0.75f) },  // red
        new[] { new Color(0.2f, 0.45f, 0.28f), new Color(0.08f, 0.2f, 0.12f), new Color(0.85f, 0.88f, 0.7f) },     // green
        new[] { new Color(0.55f, 0.4f, 0.26f), new Color(0.28f, 0.18f, 0.1f), new Color(0.92f, 0.85f, 0.7f) },     // brown
        new[] { new Color(0.4f, 0.4f, 0.44f), new Color(0.12f, 0.12f, 0.14f), new Color(0.88f, 0.88f, 0.9f) },     // grey
        new[] { new Color(0.42f, 0.22f, 0.5f), new Color(0.18f, 0.08f, 0.24f), new Color(0.9f, 0.8f, 0.92f) },     // purple
        new[] { new Color(0.85f, 0.62f, 0.2f), new Color(0.45f, 0.25f, 0.08f), new Color(0.98f, 0.95f, 0.8f) },    // mustard
        new[] { new Color(0.15f, 0.45f, 0.5f), new Color(0.05f, 0.2f, 0.24f), new Color(0.85f, 0.95f, 0.95f) },    // teal
    };

    public static HumanStyle Random(System.Random rng)
    {
        var s = new HumanStyle
        {
            skin = Skins[rng.Next(Skins.Length)], shirt = Shirts[rng.Next(Shirts.Length)], pants = Pants[rng.Next(Pants.Length)],
            hair = new Color(0.06f, 0.05f, 0.05f), female = rng.NextDouble() < 0.45, height = 1.6f + (float)rng.NextDouble() * 0.2f,
            build = 0.95f + (float)rng.NextDouble() * 0.15f, faceSeed = rng.Next(1, int.MaxValue),
        };
        if (s.female)
        {
            s.height -= 0.08f; s.accent = Color.HSVToRGB((float)rng.NextDouble(), 0.8f, 0.8f); s.pants = s.shirt;
            s.shoes = Footwear.Sandals; s.shoeColor = new Color(0.45f, 0.3f, 0.2f); s.watch = rng.NextDouble() < 0.2;
            return s;
        }
        if (rng.NextDouble() < 0.15)
        {
            s.lungi = true; s.pants = new Color(0.9f, 0.9f, 0.85f); s.vest = rng.NextDouble() < 0.4;
            s.shoes = Footwear.Sandals; s.shoeColor = new Color(0.35f, 0.25f, 0.18f);
        }
        else
        {
            double p = rng.NextDouble();
            if (p < 0.35) { var pal = PlaidPalettes[rng.Next(PlaidPalettes.Length)]; s.pattern = ClothPattern.Plaid; s.shirt = pal[0]; s.shirtDark = pal[1]; s.shirtLight = pal[2]; }
            else if (p < 0.5) { s.pattern = ClothPattern.Stripes; s.shirtDark = s.shirt * 0.55f; s.shirtLight = Color.Lerp(s.shirt, Color.white, 0.6f); }
            else if (p < 0.6) { s.pattern = ClothPattern.SmallCheck; s.shirtDark = s.shirt * 0.7f; s.shirtLight = Color.Lerp(s.shirt, Color.white, 0.7f); }
            s.collar = rng.NextDouble() < 0.75;
            double sl = rng.NextDouble();
            s.sleeves = sl < 0.45 ? Sleeves.Short : sl < 0.8 ? Sleeves.Rolled : Sleeves.Long;
            s.untucked = rng.NextDouble() < 0.6;
            s.jeans = rng.NextDouble() < 0.4;
            if (s.jeans) s.pants = Denims[rng.Next(Denims.Length)];
            double f = rng.NextDouble();
            s.shoes = f < 0.4 ? Footwear.Sneakers : f < 0.72 ? Footwear.Sandals : Footwear.Formal;
            s.shoeColor = s.shoes == Footwear.Sneakers ? new Color(0.92f, 0.92f, 0.9f) : s.shoes == Footwear.Sandals ? new Color(0.35f, 0.25f, 0.18f) : new Color(0.1f, 0.08f, 0.07f);
            s.shoeAccent = Color.Lerp(s.shirt, new Color(0.4f, 0.45f, 0.55f), 0.5f);
            s.watch = rng.NextDouble() < 0.3;
            s.hairStyle = (HairStyle)rng.Next(5);
            s.glasses = rng.NextDouble() < 0.15;
        }
        double fh = rng.NextDouble();
        if (fh < 0.2) { s.beardStyle = BeardStyle.Full; s.moustache = true; }
        else if (fh < 0.3) { s.beardStyle = BeardStyle.Goatee; s.moustache = true; }
        else if (fh < 0.42) s.beardStyle = BeardStyle.Stubble;
        else if (fh < 0.72) s.moustache = true;
        if (rng.NextDouble() < 0.12) s.hair = new Color(0.55f, 0.55f, 0.55f); // grey-haired elders
        return s;
    }

    public static HumanStyle Police() => new HumanStyle
    {
        skin = Skins[0], shirt = new Color(0.72f, 0.62f, 0.42f), pants = new Color(0.68f, 0.58f, 0.4f), hair = Color.black,
        police = true, cap = true, moustache = true, height = 1.75f,
        collar = true, sleeves = Sleeves.Short, shoes = Footwear.Formal, shoeColor = new Color(0.08f, 0.06f, 0.05f), build = 1.05f,
    };
}

/// <summary>
/// A person made of jointed primitives with knees, elbows and a procedural gait:
/// stride length follows ground speed (so feet don't skate), the pelvis bobs, sways and
/// twists while the shoulders counter-rotate, arms swing with bent elbows, and walk blends
/// into a run. Also a punch, a jump pose, a seated pose and a knocked-down pose.
/// The root sits at the feet. Far-away people stop animating and hide to save frame time.
/// </summary>
public class HumanoidRig : MonoBehaviour
{
    private const float HipHeight = 0.95f;
    private const float CullDistance = 95f;

    private Transform hips, torso, head;
    private Transform thighL, thighR, kneeL, kneeR, footL, footR;
    private Transform armL, armR, elbowL, elbowR, handL, handR;
    private float idleTime, pocketWeight;
    private float phase, punchTimer, wave, animSpeed, airWeight, breath, lastYaw, turnLean;
    private Renderer[] renderers;
    private bool visible = true;
    private float cullTimer;

    public bool knockedDown;
    public bool waving;
    /// <summary>False while jumping or falling (set by the controller).</summary>
    public bool grounded = true;
    /// <summary>Never hide this rig with distance (the player).</summary>
    public bool neverCull;
    public HumanStyle style;

    private static Transform cameraTransform;

    public static HumanoidRig Create(Transform parent, HumanStyle s, string name = "Person")
    {
        GameObject root = new GameObject(name);
        if (parent != null) root.transform.SetParent(parent, false);
        var rig = root.AddComponent<HumanoidRig>();
        rig.style = s;
        rig.BuildBody(s);
        return rig;
    }

    private void BuildBody(HumanStyle s)
    {
        float k = s.height / 1.75f;
        float b = s.build > 0.5f ? s.build : 1f;  // width multiplier for stockier people
        Transform model = new GameObject("Model").transform; model.SetParent(transform, false); model.localScale = Vector3.one * k;
        hips = new GameObject("Hips").transform; hips.SetParent(model, false); hips.localPosition = new Vector3(0, HipHeight, 0);

        Material shirtM = Clothes.Shirt(s, false), sleeveM = Clothes.Shirt(s, true), pantsM = Clothes.Pants(s);
        Color shirtEdge = s.pattern == ClothPattern.Solid ? s.shirt * 0.85f : s.shirtDark;

        Part("Pelvis", hips, new Vector3(0, -0.02f, 0), new Vector3(0.38f * b, 0.16f, 0.22f * b), pantsM);
        Leg(hips, -0.1f * b, s, pantsM, out thighL, out kneeL, out footL);
        Leg(hips, 0.1f * b, s, pantsM, out thighR, out kneeR, out footR);
        if (s.female)
        {
            // Saree / long skirt over the legs, with a coloured border. Slightly flared.
            Build.Cyl("Saree", hips, new Vector3(0, -0.45f, 0), 0.5f, 0.92f, s.shirt);
            Build.Cyl("Saree hem", hips, new Vector3(0, -0.8f, 0), 0.56f, 0.22f, s.shirt);
            Build.Cyl("Saree border", hips, new Vector3(0, -0.9f, 0), 0.58f, 0.06f, s.accent ?? Color.red);
        }
        else if (s.lungi)
        {
            Build.Cyl("Lungi", hips, new Vector3(0, -0.4f, 0), 0.44f * b, 0.8f, s.pants);
            Build.Cyl("Lungi fold", hips, new Vector3(0, 0.0f, 0), 0.45f * b, 0.06f, s.pants * 0.9f);
        }

        torso = new GameObject("Torso").transform; torso.SetParent(hips, false); torso.localPosition = new Vector3(0, 0.05f, 0);
        Material topM = s.vest ? Build.Mat(new Color(0.95f, 0.95f, 0.93f)) : shirtM;
        Part("Waist", torso, new Vector3(0, 0.12f, 0), new Vector3(0.37f * b, 0.26f, 0.22f * b), topM);
        Part("Chest", torso, new Vector3(0, 0.42f, 0), new Vector3(0.44f * b, 0.36f, 0.25f * b), topM);
        Part("Shoulders", torso, new Vector3(0, 0.58f, 0), new Vector3(0.5f * b, 0.1f, 0.23f * b), topM);
        if (!s.female && !s.lungi && s.untucked && !s.police)
            Part("Shirt hem", torso, new Vector3(0, -0.04f, 0), new Vector3(0.4f * b, 0.14f, 0.245f * b), shirtM);
        if (s.collar && !s.vest)
        {
            // Two collar points around the neck and an open V at the front.
            Build.Box("Collar", torso, new Vector3(-0.06f, 0.65f, 0.085f * b), new Vector3(0.11f, 0.05f, 0.07f), s.pattern == ClothPattern.Solid ? s.shirt : s.shirtLight * 0.9f, false, Quaternion.Euler(-20, 25, -25));
            Build.Box("Collar", torso, new Vector3(0.06f, 0.65f, 0.085f * b), new Vector3(0.11f, 0.05f, 0.07f), s.pattern == ClothPattern.Solid ? s.shirt : s.shirtLight * 0.9f, false, Quaternion.Euler(-20, -25, 25));
            Build.Box("Collar band", torso, new Vector3(0, 0.655f, -0.03f), new Vector3(0.2f, 0.06f, 0.14f), shirtEdge);
            Build.Box("Neck V", torso, new Vector3(0, 0.6f, 0.124f * b), new Vector3(0.08f, 0.08f, 0.01f), s.skin, false, Quaternion.Euler(0, 0, 45));
        }
        if (s.detailed && s.collar && !s.vest)
        {
            Build.Box("Placket", torso, new Vector3(0, 0.3f, 0.126f * b), new Vector3(0.035f, 0.52f, 0.01f), shirtEdge);
            for (int i = 0; i < 5; i++)
                Build.Box("Button", torso, new Vector3(0, 0.52f - i * 0.12f, 0.132f * b), new Vector3(0.018f, 0.018f, 0.01f), new Color(0.1f, 0.14f, 0.25f));
            Build.Box("Pocket", torso, new Vector3(-0.11f * b, 0.46f, 0.127f * b), new Vector3(0.09f, 0.1f, 0.01f), shirtEdge);
        }
        if (s.female && s.accent.HasValue)
            Build.Box("Pallu", torso, new Vector3(0.08f, 0.35f, 0.01f), new Vector3(0.2f, 0.64f, 0.27f), s.accent.Value, false, Quaternion.Euler(0, 0, 25));
        if (s.police || (!s.untucked && !s.lungi && !s.female))
            Build.Box("Belt", torso, new Vector3(0, 0.0f, 0), new Vector3(0.38f * b, 0.06f, 0.23f * b), s.police ? new Color(0.35f, 0.2f, 0.1f) : new Color(0.12f, 0.1f, 0.09f));

        Arm(torso, -0.27f * b, s, s.vest ? null : sleeveM, false, out armL, out elbowL, out handL);
        Arm(torso, 0.27f * b, s, s.vest ? null : sleeveM, true, out armR, out elbowR, out handR);

        head = new GameObject("Head").transform; head.SetParent(torso, false); head.localPosition = new Vector3(0, 0.8f, 0);
        BuildFace(s, b);

        renderers = GetComponentsInChildren<Renderer>();
        // Small details don't need to cast shadows: saves a draw call each in the shadow pass.
        foreach (Renderer r in renderers)
        {
            string n = r.gameObject.name;
            if (n == "Eye" || n == "Nose" || n == "Bindi" || n == "Ear" || n == "Brow" || n == "Moustache" || n == "Hand" || n == "Lips"
                || n == "Cap peak" || n == "Jaw" || n == "Bun" || n == "Neck" || n == "Foot" || n == "Sole" || n == "Shoe stripe" || n == "Saree border"
                || n == "Button" || n == "Placket" || n == "Pocket" || n == "Collar" || n == "Collar band" || n == "Neck V" || n == "Cuff" || n == "Watch"
                || n == "Watch face" || n == "Quiff" || n == "Beard chin" || n == "Laces" || n == "Eye white" || n == "Glasses" || n == "Curl")
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        lastYaw = transform.eulerAngles.y;
    }

    // ---------- Face ----------
    private void BuildFace(HumanStyle s, float b)
    {
        // Every proportion comes from the face seed, so two people with the same clothes still look different.
        int seed = s.faceSeed != 0 ? s.faceSeed
            : (int)(s.height * 1000f) * 31 + (int)(s.skin.r * 997f) * 17 + (int)(s.shirt.g * 991f) * 13 + (int)(s.pants.b * 983f);
        var r = new System.Random(seed);
        float F(float a, float c) => a + (float)r.NextDouble() * (c - a);

        float fw = 0.23f * Mathf.Lerp(1f, b, 0.6f) * F(0.92f, 1.08f);   // face width
        float fh = 0.28f * F(0.94f, 1.07f);                             // face height
        float eyeGap = F(0.044f, 0.056f), eyeSize = F(0.03f, 0.04f), eyeY = F(0.01f, 0.03f);
        float noseW = F(0.03f, 0.046f), noseL = F(0.045f, 0.068f), noseD = F(0.03f, 0.046f);
        float browTilt = F(-9f, 7f), earK = F(0.85f, 1.15f), jawW = F(0.15f, 0.2f);
        HairStyle hair = s.quiff ? HairStyle.Quiff : s.hairStyle;
        BeardStyle beard = s.beard ? BeardStyle.Full : s.beardStyle;

        Build.Cyl("Neck", torso, new Vector3(0, 0.67f, 0), 0.11f * b, 0.12f, s.skin);
        Build.Ball("Face", head, Vector3.zero, new Vector3(fw, fh, 0.25f), s.skin);
        Build.Ball("Ear", head, new Vector3(-fw / 2, 0, 0), new Vector3(0.04f, 0.07f, 0.05f) * earK, s.skin);
        Build.Ball("Ear", head, new Vector3(fw / 2, 0, 0), new Vector3(0.04f, 0.07f, 0.05f) * earK, s.skin);

        // Hair.
        float top = fh * 0.18f;
        switch (hair)
        {
            case HairStyle.Receding:
                Build.Ball("Hair", head, new Vector3(0, top - 0.01f, -0.05f), new Vector3(fw + 0.02f, 0.2f, 0.22f), s.hair);
                break;
            case HairStyle.Curly:
                Build.Ball("Hair", head, new Vector3(0, top + 0.01f, -0.02f), new Vector3(fw + 0.05f, 0.25f, 0.28f), s.hair);
                for (int i = 0; i < 4; i++)
                    Build.Ball("Curl", head, new Vector3(F(-0.07f, 0.07f), top + 0.1f, F(-0.06f, 0.06f)), Vector3.one * 0.09f, s.hair);
                break;
            default:
                Build.Ball("Hair", head, new Vector3(0, top, -0.02f), new Vector3(fw + 0.02f, 0.22f, 0.26f), s.hair);
                if (hair == HairStyle.Quiff)
                    Build.Box("Quiff", head, new Vector3(0, top + 0.075f, 0.04f), new Vector3(fw * 0.75f, 0.06f, 0.15f), s.hair, false, Quaternion.Euler(-14, 0, 0));
                else if (hair == HairStyle.SidePart)
                    Build.Box("Quiff", head, new Vector3(fw * 0.12f, top + 0.06f, 0.03f), new Vector3(fw * 0.7f, 0.04f, 0.16f), s.hair, false, Quaternion.Euler(-8, 0, -10));
                break;
        }
        if (s.female) Build.Ball("Bun", head, new Vector3(0, 0.02f, -0.15f), new Vector3(0.13f, 0.13f, 0.13f), s.hair);

        // Eyes, brows, nose, mouth.
        float z = 0.112f;
        Build.Ball("Eye white", head, new Vector3(-eyeGap, eyeY, z - 0.004f), new Vector3(eyeSize * 1.5f, eyeSize, 0.02f), new Color(0.95f, 0.94f, 0.9f));
        Build.Ball("Eye white", head, new Vector3(eyeGap, eyeY, z - 0.004f), new Vector3(eyeSize * 1.5f, eyeSize, 0.02f), new Color(0.95f, 0.94f, 0.9f));
        Build.Ball("Eye", head, new Vector3(-eyeGap, eyeY, z + 0.004f), Vector3.one * eyeSize * 0.75f, new Color(0.12f, 0.08f, 0.06f));
        Build.Ball("Eye", head, new Vector3(eyeGap, eyeY, z + 0.004f), Vector3.one * eyeSize * 0.75f, new Color(0.12f, 0.08f, 0.06f));
        float brow = beard == BeardStyle.Full ? 0.022f : F(0.012f, 0.02f);
        Build.Box("Brow", head, new Vector3(-eyeGap, eyeY + 0.038f, 0.108f), new Vector3(0.06f, brow, 0.02f), s.hair, false, Quaternion.Euler(0, 0, -browTilt));
        Build.Box("Brow", head, new Vector3(eyeGap, eyeY + 0.038f, 0.108f), new Vector3(0.06f, brow, 0.02f), s.hair, false, Quaternion.Euler(0, 0, browTilt));
        Build.Box("Nose", head, new Vector3(0, -0.02f, 0.122f), new Vector3(noseW, noseL, noseD), s.skin * 0.92f);
        float lipW = F(0.045f, 0.06f);
        if (beard != BeardStyle.Full) Build.Box("Lips", head, new Vector3(0, -0.07f, 0.124f), new Vector3(lipW, 0.015f, 0.012f), s.skin * 0.72f);

        switch (beard)
        {
            case BeardStyle.Full:
                // Full, trimmed beard along the jaw and chin, mouth left visible.
                Build.Ball("Beard", head, new Vector3(0, -0.065f, 0.005f), new Vector3(fw + 0.03f, 0.2f, 0.235f), s.hair);
                Build.Ball("Beard chin", head, new Vector3(0, -0.125f, 0.05f), new Vector3(0.15f, 0.1f, 0.12f), s.hair);
                Build.Box("Lips", head, new Vector3(0, -0.072f, 0.131f), new Vector3(lipW, 0.015f, 0.012f), s.skin * 0.72f);
                break;
            case BeardStyle.Goatee:
                Build.Ball("Jaw", head, new Vector3(0, -0.07f, 0.02f), new Vector3(jawW, 0.14f, 0.19f), s.skin);
                Build.Ball("Beard chin", head, new Vector3(0, -0.12f, 0.07f), new Vector3(0.08f, 0.08f, 0.08f), s.hair);
                break;
            case BeardStyle.Stubble:
                Build.Ball("Jaw", head, new Vector3(0, -0.07f, 0.02f), new Vector3(jawW + 0.01f, 0.145f, 0.195f), Color.Lerp(s.skin, s.hair, 0.4f));
                break;
            default:
                Build.Ball("Jaw", head, new Vector3(0, -0.07f, 0.02f), new Vector3(jawW, 0.14f, 0.19f), s.skin);
                break;
        }
        if (s.moustache) Build.Box("Moustache", head, new Vector3(0, -0.054f, 0.132f), new Vector3(0.075f, 0.017f, 0.02f), s.hair);
        if (s.female) Build.Ball("Bindi", head, new Vector3(0, 0.07f, 0.118f), Vector3.one * 0.02f, Color.red);
        if (s.glasses)
        {
            // Frames only (no see-through lenses).
            Color frame = new Color(0.08f, 0.08f, 0.09f);
            foreach (float sx in new[] { -eyeGap, eyeGap })
            {
                Build.Box("Glasses", head, new Vector3(sx, eyeY + 0.022f, 0.124f), new Vector3(0.055f, 0.008f, 0.008f), frame);
                Build.Box("Glasses", head, new Vector3(sx, eyeY - 0.022f, 0.124f), new Vector3(0.055f, 0.008f, 0.008f), frame);
                Build.Box("Glasses", head, new Vector3(sx - 0.028f, eyeY, 0.124f), new Vector3(0.008f, 0.05f, 0.008f), frame);
                Build.Box("Glasses", head, new Vector3(sx + 0.028f, eyeY, 0.124f), new Vector3(0.008f, 0.05f, 0.008f), frame);
            }
            Build.Box("Glasses", head, new Vector3(-fw / 2 + 0.01f, eyeY + 0.01f, 0.06f), new Vector3(0.008f, 0.008f, 0.12f), frame);
            Build.Box("Glasses", head, new Vector3(fw / 2 - 0.01f, eyeY + 0.01f, 0.06f), new Vector3(0.008f, 0.008f, 0.12f), frame);
        }
        if (s.cap)
        {
            Build.Cyl("Cap", head, new Vector3(0, 0.12f, 0), 0.27f, 0.1f, s.police ? new Color(0.65f, 0.55f, 0.38f) : s.shirt);
            Build.Box("Cap peak", head, new Vector3(0, 0.08f, 0.13f), new Vector3(0.2f, 0.02f, 0.1f), new Color(0.1f, 0.1f, 0.1f));
        }
    }

    private static GameObject Part(string name, Transform parent, Vector3 pos, Vector3 size, Material m)
        => Build.Prim(PrimitiveType.Cube, name, parent, pos, size, m);

    private static void Leg(Transform hips, float x, HumanStyle s, Material pantsM, out Transform thigh, out Transform knee, out Transform foot)
    {
        thigh = new GameObject("Thigh").transform; thigh.SetParent(hips, false); thigh.localPosition = new Vector3(x, -0.02f, 0);
        Part("Thigh", thigh, new Vector3(0, -0.23f, 0), new Vector3(0.165f, 0.48f, 0.185f), pantsM);
        knee = new GameObject("Knee").transform; knee.SetParent(thigh, false); knee.localPosition = new Vector3(0, -0.46f, 0);
        bool bareAnkle = s.lungi || s.female || s.shoes == Footwear.Sandals;
        Part("Shin", knee, new Vector3(0, bareAnkle ? -0.16f : -0.19f, 0), new Vector3(0.14f, bareAnkle ? 0.33f : 0.39f, 0.15f), pantsM);
        if (bareAnkle) Build.Box("Ankle", knee, new Vector3(0, -0.37f, 0), new Vector3(0.11f, 0.1f, 0.12f), s.skin);
        foot = new GameObject("Ankle joint").transform; foot.SetParent(knee, false); foot.localPosition = new Vector3(0, -0.43f, 0);

        Color shoe = s.shoeColor.a > 0f ? s.shoeColor : new Color(0.15f, 0.1f, 0.08f);
        switch (s.shoes)
        {
            case Footwear.Sneakers:
                Build.Box("Foot", foot, new Vector3(0, -0.005f, 0.05f), new Vector3(0.13f, 0.085f, 0.28f), shoe);
                Build.Box("Sole", foot, new Vector3(0, -0.05f, 0.05f), new Vector3(0.135f, 0.025f, 0.29f), new Color(0.82f, 0.82f, 0.8f));
                Build.Box("Shoe stripe", foot, new Vector3(x < 0 ? -0.067f : 0.067f, -0.01f, 0.03f), new Vector3(0.01f, 0.035f, 0.13f), s.shoeAccent.a > 0f ? s.shoeAccent : new Color(0.45f, 0.5f, 0.6f), false, Quaternion.Euler(-15, 0, 0));
                Build.Box("Laces", foot, new Vector3(0, 0.04f, 0.1f), new Vector3(0.06f, 0.01f, 0.1f), new Color(0.95f, 0.95f, 0.95f));
                break;
            case Footwear.Sandals:
                Build.Box("Foot", foot, new Vector3(0, -0.02f, 0.05f), new Vector3(0.11f, 0.05f, 0.25f), s.skin);
                Build.Box("Sole", foot, new Vector3(0, -0.053f, 0.05f), new Vector3(0.12f, 0.02f, 0.27f), shoe);
                break;
            default:
                Build.Box("Foot", foot, new Vector3(0, -0.03f, 0.05f), new Vector3(0.12f, 0.07f, 0.26f), shoe, false, null, 0.55f);
                break;
        }
    }

    private static void Arm(Transform torso, float x, HumanStyle s, Material sleeveM, bool right, out Transform shoulder, out Transform elbow, out Transform hand)
    {
        shoulder = new GameObject("Shoulder").transform; shoulder.SetParent(torso, false); shoulder.localPosition = new Vector3(x, 0.58f, 0);
        float w = s.build > 0.5f ? Mathf.Lerp(1f, s.build, 0.7f) : 1f;
        Sleeves sl = s.female ? Sleeves.Short : s.sleeves;
        if (sleeveM == null)
        {
            // Sleeveless vest: bare arms.
            Build.Box("Upper arm", shoulder, new Vector3(0, -0.15f, 0), new Vector3(0.105f * w, 0.3f, 0.11f * w), s.skin);
        }
        else if (sl == Sleeves.Short)
        {
            Part("Sleeve", shoulder, new Vector3(0, -0.09f, 0), new Vector3(0.135f * w, 0.2f, 0.145f * w), sleeveM);
            Build.Box("Upper arm", shoulder, new Vector3(0, -0.23f, 0), new Vector3(0.1f * w, 0.14f, 0.11f * w), s.skin);
        }
        else Part("Sleeve", shoulder, new Vector3(0, -0.15f, 0), new Vector3(0.13f * w, 0.31f, 0.14f * w), sleeveM);

        elbow = new GameObject("Elbow").transform; elbow.SetParent(shoulder, false); elbow.localPosition = new Vector3(0, -0.3f, 0);
        if (sl == Sleeves.Long && sleeveM != null)
        {
            Part("Forearm", elbow, new Vector3(0, -0.12f, 0), new Vector3(0.11f * w, 0.25f, 0.115f * w), sleeveM);
            Build.Box("Wrist", elbow, new Vector3(0, -0.255f, 0), new Vector3(0.085f, 0.04f, 0.09f), s.skin);
        }
        else
        {
            Build.Box("Forearm", elbow, new Vector3(0, -0.13f, 0), new Vector3(0.095f * w, 0.27f, 0.1f * w), s.skin);
            // Rolled sleeves: a thick cuff of folded cloth just below the elbow.
            if (sl == Sleeves.Rolled && sleeveM != null)
                Part("Cuff", elbow, new Vector3(0, -0.04f, 0), new Vector3(0.125f * w, 0.08f, 0.13f * w), sleeveM);
        }
        hand = Build.Ball("Hand", elbow, new Vector3(0, -0.3f, 0.01f), new Vector3(0.09f, 0.11f, 0.07f), s.skin).transform;
        if (s.watch && !right)
        {
            Build.Box("Watch", elbow, new Vector3(0, -0.235f, 0), new Vector3(0.105f * w, 0.04f, 0.11f * w), new Color(0.06f, 0.06f, 0.07f));
            Build.Box("Watch face", elbow, new Vector3(0, -0.235f, 0.055f * w), new Vector3(0.05f, 0.045f, 0.012f), new Color(0.12f, 0.13f, 0.16f), false, null, 0.9f);
        }
    }

    private void Update()
    {
        if (neverCull || renderers == null) return;
        cullTimer -= Time.deltaTime;
        if (cullTimer > 0f) return;
        cullTimer = 0.3f + Random.value * 0.2f;
        if (cameraTransform == null) { Camera c = Camera.main; if (c == null) return; cameraTransform = c.transform; }
        bool show = (transform.position - cameraTransform.position).sqrMagnitude < CullDistance * CullDistance;
        if (show == visible) return;
        visible = show;
        foreach (Renderer r in renderers) if (r != null) r.enabled = show;
    }

    private static float Smooth01(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    /// <summary>Drive the gait. speed = ground speed in m/s.</summary>
    public void Animate(float speed)
    {
        if (knockedDown || !visible) return;
        float dt = Time.deltaTime;
        animSpeed = Mathf.Lerp(animSpeed, speed, 1f - Mathf.Exp(-10f * dt));
        float sp0 = animSpeed;
        float move = Smooth01(sp0 / 0.8f);               // 0 standing .. 1 walking
        float run = Smooth01((sp0 - 2.3f) / 2.8f);       // 0 walk .. 1 run (jogging in between)
        airWeight = Mathf.MoveTowards(airWeight, grounded ? 0f : 1f, dt * 6f);

        // One full cycle = two steps. Longer strides when running.
        float cycle = Mathf.Lerp(1.45f, 2.9f, run) + sp0 * 0.05f;
        phase = Mathf.Repeat(phase + sp0 * dt / cycle * Mathf.PI * 2f, Mathf.PI * 2f);
        breath += dt * 1.7f;

        float sp = Mathf.Sin(phase), cp = Mathf.Cos(phase);

        // Lean into turns.
        float yaw = transform.eulerAngles.y;
        float yawRate = dt > 0f ? Mathf.DeltaAngle(lastYaw, yaw) / dt : 0f;
        lastYaw = yaw;
        turnLean = Mathf.Lerp(turnLean, Mathf.Clamp(-yawRate * 0.03f * move, -9f, 9f), 1f - Mathf.Exp(-6f * dt));

        // ---- Legs ----
        float thighAmp = Mathf.Lerp(24f, 46f, run) * move;
        float kneeSwing = Mathf.Lerp(38f, 95f, run) * move;
        float kneeStance = Mathf.Lerp(5f, 16f, run) * move;
        float reach = -6f * run;
        LegPose(thighL, kneeL, footL, -thighAmp * sp + reach, 4f + kneeSwing * Mathf.Pow(Mathf.Max(0f, cp), 1.4f) + kneeStance * Mathf.Max(0f, sp));
        LegPose(thighR, kneeR, footR, thighAmp * sp + reach, 4f + kneeSwing * Mathf.Pow(Mathf.Max(0f, -cp), 1.4f) + kneeStance * Mathf.Max(0f, -sp));

        // ---- Pelvis ----
        float c2 = Mathf.Cos(2f * phase);
        float bobWave = Mathf.Lerp(c2, -c2, run) * 0.5f + 0.5f;
        float bob = Mathf.Lerp(0.022f, 0.055f, run) * move * bobWave;
        float crouch = 0.045f * run + 0.012f * move;
        float sway = 0.022f * move * (1f - run) * sp;
        hips.localPosition = new Vector3(sway, HipHeight - crouch + bob - 0.02f * move, 0);
        float pelvisYaw = Mathf.Lerp(6f, 9f, run) * move * sp;
        float pelvisRoll = 3f * move * (1f - 0.5f * run) * sp;
        hips.localRotation = Quaternion.Euler(0, pelvisYaw, pelvisRoll);

        // ---- Torso: lean forward, counter-rotate the shoulders, breathe when idle ----
        float idle = 1f - move;
        float torsoPitch = Mathf.Lerp(3f, 13f, run) * move + Mathf.Sin(breath) * 1.2f * idle;
        float torsoYaw = -pelvisYaw * 1.8f;
        float punch = 0f;
        if (punchTimer > 0f)
        {
            punchTimer -= dt;
            punch = Mathf.Sin(Mathf.Clamp01(1f - punchTimer / 0.28f) * Mathf.PI);
            torsoYaw -= 18f * punch;
        }
        torso.localRotation = Quaternion.Euler(torsoPitch, torsoYaw, -pelvisRoll * 0.7f + turnLean);
        // Head stays level and looks where the body is going.
        head.localRotation = Quaternion.Euler(-torsoPitch * 0.6f, -(pelvisYaw + torsoYaw) * 0.85f, -turnLean * 0.6f);

        // ---- Arms: opposite to the legs, elbows bent more when running ----
        float armAmp = Mathf.Lerp(16f, 42f, run) * move;
        float elbowBase = Mathf.Lerp(12f, 88f, run) * move + 7f * idle;
        float armOut = Mathf.Lerp(4f, 9f, run) + Mathf.Sin(breath) * 0.8f * idle;
        float aL = armAmp * sp + 2f * idle, aR = -armAmp * sp + 2f * idle;
        float eL = elbowBase + 14f * move * Mathf.Max(0f, -sp);
        float eR = elbowBase + 14f * move * Mathf.Max(0f, sp);

        if (punch > 0f)
        {
            aR = Mathf.Lerp(aR, -86f, punch);
            eR = Mathf.Lerp(eR, 6f, punch);
        }
        armR.localRotation = Quaternion.Euler(aR, 0, armOut);
        elbowR.localRotation = Quaternion.Euler(-eR, 0, 0);

        if (waving)
        {
            wave += dt * 8f;
            armL.localRotation = Quaternion.Euler(0, 0, -150f + Mathf.Sin(wave) * 20f);
            elbowL.localRotation = Quaternion.Euler(-20f, 0, 0);
        }
        else
        {
            armL.localRotation = Quaternion.Euler(aL, 0, -armOut);
            elbowL.localRotation = Quaternion.Euler(-eL, 0, 0);
        }

        // ---- Standing around: hands in the pockets (player) ----
        if (style.pocketsIdle && handL != null)
        {
            idleTime = move < 0.05f && grounded && punch <= 0f ? idleTime + dt : 0f;
            pocketWeight = Mathf.MoveTowards(pocketWeight, idleTime > 1.2f ? 1f : 0f, dt * (idleTime > 1.2f ? 2.5f : 6f));
            if (pocketWeight > 0.001f)
            {
                float pw = Smooth01(pocketWeight);
                if (!waving)
                {
                    armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(12f, 0, -15f), pw);
                    elbowL.localRotation = Quaternion.Slerp(elbowL.localRotation, Quaternion.Euler(-40f, 0, 0), pw);
                }
                armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(12f, 0, 15f), pw);
                elbowR.localRotation = Quaternion.Slerp(elbowR.localRotation, Quaternion.Euler(-40f, 0, 0), pw);
                // Hands slip into the pockets.
                Vector3 hs = new Vector3(0.09f, 0.11f, 0.07f) * Mathf.Lerp(1f, 0.3f, pw);
                handL.localScale = hs; handR.localScale = hs;
                // Weight on one leg, a slight hip shift.
                thighR.localRotation = Quaternion.Slerp(thighR.localRotation, Quaternion.Euler(-4f, 0, 4f), pw);
                hips.localRotation = Quaternion.Slerp(hips.localRotation, Quaternion.Euler(0, 0, 2.5f), pw);
            }
            else if (handL.localScale.x < 0.089f) { handL.localScale = new Vector3(0.09f, 0.11f, 0.07f); handR.localScale = handL.localScale; }
        }

        // ---- In the air: tuck the legs, lift the arms ----
        if (airWeight > 0.001f)
        {
            float a = airWeight;
            thighL.localRotation = Quaternion.Slerp(thighL.localRotation, Quaternion.Euler(-38f, 0, 0), a);
            kneeL.localRotation = Quaternion.Slerp(kneeL.localRotation, Quaternion.Euler(70f, 0, 0), a);
            thighR.localRotation = Quaternion.Slerp(thighR.localRotation, Quaternion.Euler(-8f, 0, 0), a);
            kneeR.localRotation = Quaternion.Slerp(kneeR.localRotation, Quaternion.Euler(35f, 0, 0), a);
            if (!waving) armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(-25f, 0, -28f), a);
            if (punch <= 0f) armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(-25f, 0, 28f), a);
        }
    }

    private static void LegPose(Transform thigh, Transform knee, Transform foot, float thighAngle, float kneeAngle)
    {
        thigh.localRotation = Quaternion.Euler(thighAngle, 0, 0);
        knee.localRotation = Quaternion.Euler(kneeAngle, 0, 0);
        // Keep the sole roughly parallel to the ground.
        foot.localRotation = Quaternion.Euler(-(thighAngle + kneeAngle) * 0.8f, 0, 0);
    }

    public void Punch() => punchTimer = 0.28f;

    /// <summary>Seated pose for riding two-wheelers / driving.</summary>
    public void Sit()
    {
        hips.localPosition = new Vector3(0, HipHeight, 0);
        hips.localRotation = Quaternion.identity;
        LegPose(thighL, kneeL, footL, -78f, 80f);
        LegPose(thighR, kneeR, footR, -78f, 80f);
        torso.localRotation = Quaternion.Euler(8f, 0, 0);
        head.localRotation = Quaternion.Euler(-6f, 0, 0);
        armL.localRotation = Quaternion.Euler(-52f, 0, -6f);
        armR.localRotation = Quaternion.Euler(-52f, 0, 6f);
        elbowL.localRotation = Quaternion.Euler(-28f, 0, 0);
        elbowR.localRotation = Quaternion.Euler(-28f, 0, 0);
    }

    /// <summary>Seated pose for a pillion passenger: hands resting on the thighs.</summary>
    public void SitPillion()
    {
        Sit();
        torso.localRotation = Quaternion.Euler(2f, 0, 0);
        armL.localRotation = Quaternion.Euler(-30f, 0, -10f);
        armR.localRotation = Quaternion.Euler(-30f, 0, 10f);
        elbowL.localRotation = Quaternion.Euler(-45f, 0, 0);
        elbowR.localRotation = Quaternion.Euler(-45f, 0, 0);
    }

    public void KnockDown(Vector3 hitDirection)
    {
        if (knockedDown) return;
        knockedDown = true;
        Vector3 flat = Vector3.ProjectOnPlane(hitDirection, Vector3.up).normalized;
        if (flat.sqrMagnitude < 0.01f) flat = -transform.forward;
        transform.rotation = Quaternion.LookRotation(-flat) * Quaternion.Euler(-90, 0, 0);
        transform.position += Vector3.up * 0.15f;
        // Sprawled limbs instead of a stiff plank.
        LegPose(thighL, kneeL, footL, -12f, 25f);
        LegPose(thighR, kneeR, footR, 8f, 10f);
        armL.localRotation = Quaternion.Euler(-20f, 0, -70f);
        armR.localRotation = Quaternion.Euler(10f, 0, 75f);
        elbowL.localRotation = Quaternion.Euler(-30f, 0, 0);
        elbowR.localRotation = Quaternion.Euler(-15f, 0, 0);
        head.localRotation = Quaternion.Euler(0, 25f, 0);
    }

    public void GetUp()
    {
        if (!knockedDown) return;
        knockedDown = false;
        Vector3 fwd = Vector3.ProjectOnPlane(transform.up, Vector3.up);
        transform.rotation = Quaternion.LookRotation(fwd.sqrMagnitude > 0.01f ? fwd : Vector3.forward);
        Vector3 p = transform.position; p.y = 0f; transform.position = p;
        lastYaw = transform.eulerAngles.y;
    }
}


/// <summary>Procedural cloth textures (plaid, stripes, checks, denim), cached per palette.</summary>
public static class Clothes
{
    private static string Key(Color c) => ColorUtility.ToHtmlStringRGB(c);

    /// <summary>Shirt material. Sleeves use fewer repeats because their faces are much narrower than the chest.</summary>
    public static Material Shirt(HumanStyle s, bool sleeve)
    {
        if (s.pattern == ClothPattern.Solid || s.female) return Build.Mat(s.shirt);
        Color a = s.shirt, d = s.shirtDark, l = s.shirtLight;
        int repeats = sleeve ? 1 : 3;
        string key = "cloth_" + s.pattern + repeats + Key(a) + Key(d) + Key(l);
        Texture2D tex;
        switch (s.pattern)
        {
            case ClothPattern.Plaid:
                tex = Build.Texture(key, 96, (x, y) => Plaid(x, y, 96 / repeats, a, d, l));
                break;
            case ClothPattern.Stripes:
                tex = Build.Texture(key, 64, (x, y) =>
                {
                    int u = (x * repeats * 6 / 64) % 2;
                    return u == 0 ? a : ((x * repeats * 24 / 64) % 4 == 0 ? l : d);
                });
                break;
            default:
                tex = Build.Texture(key, 64, (x, y) =>
                {
                    int cx = (x * repeats * 8 / 64) % 2, cy = (y * repeats * 8 / 64) % 2;
                    return cx == cy ? (cx == 0 ? l : d) : a;
                });
                break;
        }
        return Build.TexMat(key, tex, Color.white, 0.05f);
    }

    /// <summary>Tartan: wide dark bands, a medium mixed band and thin light lines, crossed in both directions.</summary>
    private static Color Plaid(int x, int y, int tile, Color baseC, Color dark, Color light)
    {
        float Band(int p)
        {
            float t = (p % tile) / (float)tile;
            if (t < 0.32f) return 1f;                 // wide dark band
            if (t > 0.46f && t < 0.54f) return 0.5f;  // narrow medium band
            return 0f;
        }
        bool Line(int p) { float t = (p % tile) / (float)tile; return (t > 0.72f && t < 0.76f) || (t > 0.14f && t < 0.17f); }
        float bx = Band(x), by = Band(y);
        Color c = Color.Lerp(baseC, dark, (bx + by) * 0.5f);
        if (Line(x) || Line(y)) c = Color.Lerp(c, light, (Line(x) && Line(y)) ? 0.85f : 0.55f);
        // Woven twill texture.
        float weave = ((x + y) % 3 == 0 ? 0.94f : 1f) * (0.96f + Build.Noise(x, y, 7) * 0.06f);
        return new Color(c.r * weave, c.g * weave, c.b * weave, 1f);
    }

    public static Material Pants(HumanStyle s)
    {
        if (!s.jeans) return Build.Mat(s.pants);
        Color c = s.pants;
        string key = "denim_" + Key(c);
        Texture2D tex = Build.Texture(key, 64, (x, y) =>
        {
            // Diagonal twill lines, speckle and a faded centre panel.
            float twill = ((x + y * 2) % 4 < 2) ? 0.92f : 1.04f;
            float speck = 0.92f + Build.Noise(x, y, 11) * 0.16f;
            float fade = 1f + 0.18f * Mathf.Exp(-Mathf.Pow((x - 32f) / 14f, 2f)) * Mathf.Exp(-Mathf.Pow((y - 36f) / 22f, 2f));
            float k = twill * speck * fade;
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k * 1.02f), 1f);
        });
        return Build.TexMat(key, tex, Color.white, 0.05f);
    }
}
