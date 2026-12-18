using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Small toolkit for building the city from code: cached materials, primitives without
/// stray colliders, boxes with world-scaled UVs (so window and road textures tile per metre),
/// procedural textures and 3D text labels.
/// </summary>
public static class Build
{
    private static Material template;
    private static readonly Dictionary<long, Material> colorCache = new Dictionary<long, Material>();
    private static readonly Dictionary<string, Material> texCache = new Dictionary<string, Material>();
    private static Font font;

    public static Font Font
    {
        get
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    private static Material emissiveTemplate;

    // The city is built at runtime, so no scene asset references the Standard shader. In a
    // WebGL build Unity then strips it and every material renders magenta. Loading these
    // Standard materials from Resources forces the shader (and its emission variant) into the build.
    private static Material Template
    {
        get
        {
            if (template == null) template = LoadTemplate("Materials/CityBase");
            return template;
        }
    }

    private static Material EmissiveTemplate
    {
        get
        {
            if (emissiveTemplate == null) emissiveTemplate = LoadTemplate("Materials/CityEmissive");
            return emissiveTemplate;
        }
    }

    private static Material LoadTemplate(string path)
    {
        Material asset = Resources.Load<Material>(path);
        if (asset != null && asset.shader != null && asset.shader.isSupported) return new Material(asset);

        Debug.LogWarning("Build: missing " + path + " in Resources; falling back to the primitive material.");
        GameObject probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Material m = new Material(probe.GetComponent<Renderer>().sharedMaterial);
        Kill(probe);
        return m;
    }

    public static void Kill(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Object.Destroy(obj); else Object.DestroyImmediate(obj);
    }

    public static Material Mat(Color c, float smoothness = 0.15f, float emission = 0f)
    {
        Color32 k = c;
        long key = ((long)k.r << 32) | ((long)k.g << 24) | ((long)k.b << 16) | ((long)k.a << 8)
                   | (long)(smoothness * 20) | ((long)(emission * 10) << 40);
        if (colorCache.TryGetValue(key, out Material m) && m != null) return m;
        m = new Material(emission > 0f ? EmissiveTemplate : Template) { color = c, name = "Mat_" + ColorUtility.ToHtmlStringRGB(c), enableInstancing = true };
        m.SetFloat("_Glossiness", smoothness);
        if (emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emission);
        }
        colorCache[key] = m;
        return m;
    }

    public static Material TexMat(string key, Texture2D tex, Color tint, float smoothness = 0.1f)
    {
        string full = key + ColorUtility.ToHtmlStringRGBA(tint);
        if (texCache.TryGetValue(full, out Material m) && m != null) return m;
        m = new Material(Template) { mainTexture = tex, color = tint, name = "Tex_" + full, enableInstancing = true };
        m.SetFloat("_Glossiness", smoothness);
        texCache[full] = m;
        return m;
    }

    public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale,
        Material mat, bool collider = false, Quaternion? localRot = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot ?? Quaternion.identity;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Kill(go.GetComponent<Collider>());
        return go;
    }

    public static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Color c,
        bool collider = false, Quaternion? rot = null, float smooth = 0.15f)
        => Prim(PrimitiveType.Cube, name, parent, localPos, size, Mat(c, smooth), collider, rot);

    public static GameObject Cyl(string name, Transform parent, Vector3 localPos, float diameter, float height, Color c,
        bool collider = false, Quaternion? rot = null)
        => Prim(PrimitiveType.Cylinder, name, parent, localPos, new Vector3(diameter, height / 2f, diameter), Mat(c), collider, rot);

    public static GameObject Ball(string name, Transform parent, Vector3 localPos, Vector3 size, Color c)
        => Prim(PrimitiveType.Sphere, name, parent, localPos, size, Mat(c), false);

    /// <summary>
    /// A box whose UVs are in world units divided by tile size, so a texture repeats every
    /// tileX metres horizontally and tileY metres vertically on every face.
    /// Top and bottom faces get uvTop (default: plain corner of the texture).
    /// </summary>
    public static GameObject TiledBox(string name, Transform parent, Vector3 center, Vector3 size, Material mat,
        float tileX, float tileY, bool collider = true, bool plainTop = true, Quaternion? rot = null)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = center;
        go.transform.localRotation = rot ?? Quaternion.identity;
        Mesh mesh = TiledBoxMesh(size, tileX, tileY, plainTop);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (collider) go.AddComponent<BoxCollider>().size = size;
        return go;
    }

    private static Mesh TiledBoxMesh(Vector3 s, float tx, float ty, bool plainTop)
    {
        Vector3 h = s * 0.5f;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        void Face(Vector3 o, Vector3 right, Vector3 up, Vector3 normal, float w, float hgt, bool plain)
        {
            int i = v.Count;
            v.Add(o); v.Add(o + right * w); v.Add(o + right * w + up * hgt); v.Add(o + up * hgt);
            for (int k = 0; k < 4; k++) n.Add(normal);
            if (plain) { uv.Add(new Vector2(0.01f, 0.01f)); uv.Add(new Vector2(0.02f, 0.01f)); uv.Add(new Vector2(0.02f, 0.02f)); uv.Add(new Vector2(0.01f, 0.02f)); }
            else { uv.Add(Vector2.zero); uv.Add(new Vector2(w / tx, 0)); uv.Add(new Vector2(w / tx, hgt / ty)); uv.Add(new Vector2(0, hgt / ty)); }
            t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2);
        }
        Face(new Vector3(-h.x, -h.y, -h.z), Vector3.right, Vector3.up, Vector3.back, s.x, s.y, false);      // south (-z)
        Face(new Vector3(h.x, -h.y, h.z), Vector3.left, Vector3.up, Vector3.forward, s.x, s.y, false);      // north (+z)
        Face(new Vector3(h.x, -h.y, -h.z), Vector3.forward, Vector3.up, Vector3.right, s.z, s.y, false);    // east (+x)
        Face(new Vector3(-h.x, -h.y, h.z), Vector3.back, Vector3.up, Vector3.left, s.z, s.y, false);        // west (-x)
        Face(new Vector3(-h.x, h.y, -h.z), Vector3.right, Vector3.forward, Vector3.up, s.x, s.z, plainTop); // top
        Face(new Vector3(-h.x, -h.y, h.z), Vector3.right, Vector3.back, Vector3.down, s.x, s.z, true);      // bottom
        var mesh = new Mesh { name = "TiledBox" };
        mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>Flat textured strip (roads, footpaths) lying on the ground, UV tiled in metres.</summary>
    public static GameObject Strip(string name, Transform parent, Vector3 center, float width, float length, bool alongZ,
        Material mat, float tileW, float tileL, float y = 0.02f, float thickness = 0.04f)
    {
        Vector3 size = alongZ ? new Vector3(width, thickness, length) : new Vector3(length, thickness, width);
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(center.x, y, center.z);
        var mesh = new Mesh { name = "Strip" };
        Vector3 h = size * 0.5f;
        // Only the top face matters; UV u runs across the road, v along it.
        Vector3[] verts = { new Vector3(-h.x, h.y, -h.z), new Vector3(h.x, h.y, -h.z), new Vector3(h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z) };
        Vector2[] uvs = alongZ
            ? new[] { new Vector2(0, 0), new Vector2(width / tileW, 0), new Vector2(width / tileW, length / tileL), new Vector2(0, length / tileL) }
            : new[] { new Vector2(0, 0), new Vector2(0, length / tileL), new Vector2(width / tileW, length / tileL), new Vector2(width / tileW, 0) };
        mesh.vertices = verts; mesh.uv = uvs; mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    public static TextMesh Label(string text, Transform parent, Vector3 localPos, Quaternion localRot, float charSize, Color color,
        TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold)
    {
        GameObject go = new GameObject("Label " + text);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = text; tm.font = Font; tm.fontSize = 64; tm.characterSize = charSize;
        tm.anchor = anchor; tm.alignment = TextAlignment.Center; tm.color = color; tm.fontStyle = style;
        go.GetComponent<MeshRenderer>().sharedMaterial = TextMaterial;
        return tm;
    }

    private static Material textMaterial;
    /// <summary>Font material with depth testing, so signs don't show through buildings.</summary>
    private static Material TextMaterial
    {
        get
        {
            if (textMaterial != null) return textMaterial;
            Shader s = Shader.Find("MasterCanteen/Text3D");
            if (s == null) return Font.material;
            textMaterial = new Material(s) { mainTexture = Font.material.mainTexture, name = "Text3D" };
            Font.textureRebuilt += f => { if (f == font && textMaterial != null) textMaterial.mainTexture = f.material.mainTexture; };
            return textMaterial;
        }
    }

    // ---------- Procedural textures ----------
    private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

    public static Texture2D Texture(string key, int size, System.Func<int, int, Color> pixel)
    {
        if (textures.TryGetValue(key, out Texture2D t) && t != null) return t;
        t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = key, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
        var px = new Color[size * size];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) px[y * size + x] = pixel(x, y);
        t.SetPixels(px); t.Apply(true);
        textures[key] = t;
        return t;
    }

    public static float Noise(int x, int y, int seed = 0)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 982451653;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
    }

    /// <summary>Wall texture with one window per tile. style 0 = plain, 1 = barred window, 2 = balcony with railing.</summary>
    public static Texture2D FacadeTexture(int style)
    {
        return Texture("facade" + style, 64, (x, y) =>
        {
            float grime = 0.9f + Noise(x, y, style) * 0.1f - (y < 4 ? 0.1f : 0f);
            Color wall = new Color(grime, grime, grime);
            if (y >= 60 || y < 2) return wall * 0.8f; // slab line between floors
            bool win = x >= 18 && x < 46 && y >= 16 && y < 50;
            if (style == 2) win = x >= 10 && x < 54 && y >= 8 && y < 54;
            if (!win)
            {
                if ((x == 17 || x == 46) && y >= 14 && y < 52 && style != 2) return wall * 0.7f;
                if (y >= 50 && y < 53 && x >= 15 && x < 49 && style != 2) return wall * 0.75f; // sunshade
                return wall;
            }
            Color glass = Color.Lerp(new Color(0.22f, 0.28f, 0.33f), new Color(0.45f, 0.55f, 0.6f), (y % 34) / 34f);
            if (style == 1 && x % 6 == 0) return new Color(0.15f, 0.15f, 0.15f);
            if (style == 2)
            {
                if (y < 22 && (y == 21 || y == 20 || x % 5 == 0)) return new Color(0.2f, 0.2f, 0.22f); // railing
                if (y < 22) return wall * 0.55f;
                if (x == 31 || x == 32) return new Color(0.35f, 0.25f, 0.18f);
                return Color.Lerp(new Color(0.3f, 0.22f, 0.15f), glass, 0.4f); // doorway
            }
            if (x == 31 || x == 32 || y == 33) return new Color(0.85f, 0.85f, 0.85f); // window frame
            return glass;
        });
    }

    public static Texture2D ShutterTexture() => Texture("shutter", 32, (x, y) =>
    {
        float v = (y % 4 == 0) ? 0.55f : 0.78f + Noise(x, y, 7) * 0.05f;
        return new Color(v, v, v * 1.02f);
    });

    /// <summary>Asphalt with an optional dashed centre line (u = across, v = along).</summary>
    public static Texture2D RoadTexture(bool dashed, bool edgeLines) => Texture("road" + dashed + edgeLines, 128, (x, y) =>
    {
        float n = Noise(x, y, 3) * 0.08f + Noise(x / 4, y / 4, 4) * 0.06f;
        Color c = new Color(0.20f + n, 0.20f + n, 0.21f + n);
        if (dashed && x >= 62 && x < 66 && y < 64) return new Color(0.92f, 0.92f, 0.88f);
        if (edgeLines && (x < 3 || x >= 125)) return new Color(0.85f, 0.75f, 0.3f);
        return c;
    });

    public static Texture2D GroundTexture() => Texture("ground", 128, (x, y) =>
    {
        float n = Noise(x, y, 11);
        float m = Noise(x / 8, y / 8, 12);
        Color grass = Color.Lerp(new Color(0.33f, 0.42f, 0.2f), new Color(0.45f, 0.42f, 0.28f), m);
        return grass * (0.88f + n * 0.18f);
    });

    public static Texture2D PavingTexture() => Texture("paving", 64, (x, y) =>
    {
        bool joint = x % 16 == 0 || y % 16 == 0;
        float n = Noise(x, y, 21) * 0.08f;
        return joint ? new Color(0.45f, 0.43f, 0.4f) : new Color(0.68f + n, 0.64f + n, 0.58f + n);
    });

    public static Texture2D ZebraTexture() => Texture("zebra", 32, (x, y) =>
        (x / 8) % 2 == 0 ? new Color(0.92f, 0.92f, 0.9f) : new Color(0.22f, 0.22f, 0.23f));
}
