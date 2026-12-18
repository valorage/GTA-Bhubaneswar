using UnityEngine;

/// <summary>Look of a generated person.</summary>
public struct HumanStyle
{
    public Color skin, shirt, pants, hair;
    public bool female, police, lungi, cap;
    public float height; // metres
    public Color? accent; // saree border / dupatta

    private static readonly Color[] Skins = { new Color(0.55f, 0.38f, 0.26f), new Color(0.62f, 0.45f, 0.32f), new Color(0.45f, 0.3f, 0.2f), new Color(0.7f, 0.52f, 0.38f) };
    private static readonly Color[] Shirts = { new Color(0.9f, 0.9f, 0.88f), new Color(0.2f, 0.35f, 0.7f), new Color(0.75f, 0.2f, 0.2f), new Color(0.3f, 0.55f, 0.35f), new Color(0.95f, 0.75f, 0.2f), new Color(0.55f, 0.4f, 0.7f), new Color(0.4f, 0.75f, 0.85f), new Color(0.85f, 0.5f, 0.6f) };
    private static readonly Color[] Pants = { new Color(0.15f, 0.18f, 0.3f), new Color(0.25f, 0.25f, 0.25f), new Color(0.75f, 0.7f, 0.6f), new Color(0.35f, 0.3f, 0.25f) };

    public static HumanStyle Random(System.Random rng)
    {
        var s = new HumanStyle
        {
            skin = Skins[rng.Next(Skins.Length)], shirt = Shirts[rng.Next(Shirts.Length)], pants = Pants[rng.Next(Pants.Length)],
            hair = new Color(0.06f, 0.05f, 0.05f), female = rng.NextDouble() < 0.45, height = 1.6f + (float)rng.NextDouble() * 0.2f,
        };
        if (s.female) { s.height -= 0.08f; s.accent = Color.HSVToRGB((float)rng.NextDouble(), 0.8f, 0.8f); s.pants = s.shirt; }
        else if (rng.NextDouble() < 0.15) { s.lungi = true; s.pants = new Color(0.9f, 0.9f, 0.85f); }
        return s;
    }

    public static HumanStyle Police() => new HumanStyle
    {
        skin = Skins[0], shirt = new Color(0.72f, 0.62f, 0.42f), pants = new Color(0.68f, 0.58f, 0.4f), hair = Color.black,
        police = true, cap = true, height = 1.75f,
    };
}

/// <summary>
/// A person made of jointed primitives (hips, legs, torso, arms, head) with a procedural
/// walk cycle, a punch and a knocked-down pose. The root sits at the feet.
/// </summary>
public class HumanoidRig : MonoBehaviour
{
    private Transform hips, legL, legR, armL, armR, torso, head;
    private float phase, punchTimer, wave;
    public bool knockedDown;
    public bool waving;
    public HumanStyle style;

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
        Transform model = new GameObject("Model").transform; model.SetParent(transform, false); model.localScale = Vector3.one * k;
        hips = new GameObject("Hips").transform; hips.SetParent(model, false); hips.localPosition = new Vector3(0, 0.95f, 0);

        legL = Limb(hips, new Vector3(-0.11f, 0, 0), new Vector3(0.15f, 0.92f, 0.17f), s.pants, s.skin, true);
        legR = Limb(hips, new Vector3(0.11f, 0, 0), new Vector3(0.15f, 0.92f, 0.17f), s.pants, s.skin, true);
        if (s.female)
        {
            // Saree / long skirt over the legs, with a coloured border.
            Build.Cyl("Saree", hips, new Vector3(0, -0.45f, 0), 0.5f, 0.92f, s.shirt);
            Build.Cyl("Saree border", hips, new Vector3(0, -0.88f, 0), 0.52f, 0.08f, s.accent ?? Color.red);
        }
        else if (s.lungi)
        {
            Build.Cyl("Lungi", hips, new Vector3(0, -0.4f, 0), 0.44f, 0.8f, s.pants);
        }

        torso = new GameObject("Torso").transform; torso.SetParent(hips, false);
        Build.Box("Chest", torso, new Vector3(0, 0.32f, 0), new Vector3(0.44f, 0.62f, 0.24f), s.shirt);
        if (s.female && s.accent.HasValue)
            Build.Box("Pallu", torso, new Vector3(0.08f, 0.35f, 0.01f), new Vector3(0.2f, 0.64f, 0.26f), s.accent.Value, false, Quaternion.Euler(0, 0, 25));
        if (s.police) Build.Box("Belt", torso, new Vector3(0, 0.03f, 0), new Vector3(0.46f, 0.07f, 0.26f), new Color(0.35f, 0.2f, 0.1f));

        armL = Limb(torso, new Vector3(-0.29f, 0.6f, 0), new Vector3(0.11f, 0.66f, 0.12f), s.shirt, s.skin, false);
        armR = Limb(torso, new Vector3(0.29f, 0.6f, 0), new Vector3(0.11f, 0.66f, 0.12f), s.shirt, s.skin, false);

        head = new GameObject("Head").transform; head.SetParent(torso, false); head.localPosition = new Vector3(0, 0.78f, 0);
        Build.Cyl("Neck", torso, new Vector3(0, 0.66f, 0), 0.11f, 0.12f, s.skin);
        Build.Ball("Face", head, Vector3.zero, new Vector3(0.24f, 0.28f, 0.25f), s.skin);
        Build.Ball("Hair", head, new Vector3(0, 0.05f, -0.02f), new Vector3(0.26f, 0.22f, 0.26f), s.hair);
        if (s.female) Build.Ball("Bun", head, new Vector3(0, 0.02f, -0.15f), new Vector3(0.13f, 0.13f, 0.13f), s.hair);
        Build.Ball("Eye", head, new Vector3(-0.05f, 0.02f, 0.115f), Vector3.one * 0.035f, Color.black);
        Build.Ball("Eye", head, new Vector3(0.05f, 0.02f, 0.115f), Vector3.one * 0.035f, Color.black);
        Build.Box("Nose", head, new Vector3(0, -0.02f, 0.125f), new Vector3(0.03f, 0.05f, 0.03f), s.skin * 0.92f);
        if (s.female) Build.Ball("Bindi", head, new Vector3(0, 0.07f, 0.118f), Vector3.one * 0.02f, Color.red);
        if (s.cap)
        {
            Build.Cyl("Cap", head, new Vector3(0, 0.12f, 0), 0.27f, 0.1f, s.police ? new Color(0.65f, 0.55f, 0.38f) : s.shirt);
            Build.Box("Cap peak", head, new Vector3(0, 0.08f, 0.13f), new Vector3(0.2f, 0.02f, 0.1f), new Color(0.1f, 0.1f, 0.1f));
        }
    }

    private static Transform Limb(Transform parent, Vector3 pivot, Vector3 size, Color cloth, Color skin, bool leg)
    {
        Transform p = new GameObject(leg ? "Leg" : "Arm").transform; p.SetParent(parent, false); p.localPosition = pivot;
        float clothLen = leg ? size.y * 0.92f : size.y * 0.45f;
        Build.Box("Cloth", p, new Vector3(0, -clothLen / 2, 0), new Vector3(size.x, clothLen, size.z), cloth);
        Build.Box("Skin", p, new Vector3(0, -(clothLen + (size.y - clothLen) / 2), 0), new Vector3(size.x * 0.85f, size.y - clothLen, size.z * 0.85f), skin);
        if (leg) Build.Box("Foot", p, new Vector3(0, -size.y + 0.03f, 0.05f), new Vector3(size.x, 0.07f, 0.26f), new Color(0.15f, 0.1f, 0.08f));
        return p;
    }

    /// <summary>Drive the walk cycle. speed in m/s.</summary>
    public void Animate(float speed)
    {
        if (knockedDown) return;
        float amp = Mathf.Clamp01(speed / 6f) * 42f;
        phase += Time.deltaTime * (2.5f + speed * 1.6f);
        float s = Mathf.Sin(phase);
        legL.localRotation = Quaternion.Euler(s * amp, 0, 0);
        legR.localRotation = Quaternion.Euler(-s * amp, 0, 0);
        float bob = speed > 0.2f ? Mathf.Abs(Mathf.Cos(phase)) * 0.04f * Mathf.Clamp01(speed / 4f) : 0f;
        hips.localPosition = new Vector3(0, 0.95f + bob, 0);
        torso.localRotation = Quaternion.Euler(Mathf.Clamp01(speed / 8f) * 10f, 0, 0);

        if (punchTimer > 0f)
        {
            punchTimer -= Time.deltaTime;
            armR.localRotation = Quaternion.Euler(-85f, 0, 0);
        }
        else armR.localRotation = Quaternion.Euler(-s * amp * 0.8f, 0, 0);

        if (waving)
        {
            wave += Time.deltaTime * 8f;
            armL.localRotation = Quaternion.Euler(0, 0, -150f + Mathf.Sin(wave) * 20f);
        }
        else armL.localRotation = Quaternion.Euler(s * amp * 0.8f, 0, 0);
    }

    public void Punch() => punchTimer = 0.25f;

    /// <summary>Seated pose for riding two-wheelers / driving.</summary>
    public void Sit()
    {
        legL.localRotation = Quaternion.Euler(-80, 0, 0);
        legR.localRotation = Quaternion.Euler(-80, 0, 0);
        armL.localRotation = Quaternion.Euler(-60, 0, 0);
        armR.localRotation = Quaternion.Euler(-60, 0, 0);
        hips.localPosition = new Vector3(0, 0.95f, 0);
    }

    public void KnockDown(Vector3 hitDirection)
    {
        if (knockedDown) return;
        knockedDown = true;
        Vector3 flat = Vector3.ProjectOnPlane(hitDirection, Vector3.up).normalized;
        if (flat.sqrMagnitude < 0.01f) flat = -transform.forward;
        transform.rotation = Quaternion.LookRotation(-flat) * Quaternion.Euler(-90, 0, 0);
        transform.position += Vector3.up * 0.15f;
    }

    public void GetUp()
    {
        if (!knockedDown) return;
        knockedDown = false;
        Vector3 fwd = Vector3.ProjectOnPlane(transform.up, Vector3.up);
        transform.rotation = Quaternion.LookRotation(fwd.sqrMagnitude > 0.01f ? fwd : Vector3.forward);
        Vector3 p = transform.position; p.y = 0f; transform.position = p;
    }
}
