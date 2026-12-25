using UnityEngine;

// The shore of each surf break, built when SurfBreaks wakes (LuminarSurf): the beach behind the waterline (Z ≈ -58), what
// stands on it, and what you see along the coast and out to sea. The sea and the waves take each break's colour.
//   thornwood: a sand beach split by the river's mouth, sandbars, the wood's firs behind
//   saltmere:  the Gull Head and its lighthouse out on the left, the Long Pier, the Strand's beach houses
//   sunfall:   the atoll's ring of white sand and palms, coral heads in the shallows, the lagoon beyond
//   mistral:   tall grassy bluffs along the whole shore, wind-bent trees, a cliff path down
public static class LuminarSurfShores
{
    static Transform root;
    static Material Lit(Color c, float smooth = 0.15f) { var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"); var m = new Material(sh) { color = c }; if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth); return m; }
    static Material Glow(Color c, float k)
    {
        var m = Lit(c); m.EnableKeyword("_EMISSION"); if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * k); return m;
    }
    static GameObject Prim(PrimitiveType k, string n, Vector3 at, Vector3 size, Material m, float yaw = 0f, float pitch = 0f, float roll = 0f)
    {
        var go = GameObject.CreatePrimitive(k); go.name = n; go.transform.SetParent(root, false);
        go.transform.localPosition = at; go.transform.localRotation = Quaternion.Euler(pitch, yaw, roll); go.transform.localScale = size; go.GetComponent<Renderer>().sharedMaterial = m;
        Object.Destroy(go.GetComponent<Collider>()); return go;
    }

    public static void Build(Transform parent, string key, Renderer farSea, Material waveMat, Material lipMat)
    {
        root = new GameObject("The Shore (" + key + ")").transform; root.SetParent(parent, false);
        var rnd = new System.Random(key.GetHashCode());
        float Rv() => (float)rnd.NextDouble();
        Color sea, wave, lip, sand, sky;
        switch (key)
        {
            case "sunfall": sea = new Color(0.10f, 0.56f, 0.64f); wave = new Color(0.12f, 0.62f, 0.66f); lip = new Color(0.40f, 0.84f, 0.82f); sand = new Color(0.96f, 0.93f, 0.82f); sky = new Color(0.62f, 0.84f, 0.98f); break;
            case "mistral": sea = new Color(0.12f, 0.34f, 0.46f); wave = new Color(0.10f, 0.36f, 0.46f); lip = new Color(0.30f, 0.56f, 0.64f); sand = new Color(0.62f, 0.58f, 0.50f); sky = new Color(0.66f, 0.74f, 0.82f); break;
            case "thornwood": sea = new Color(0.16f, 0.44f, 0.50f); wave = new Color(0.16f, 0.46f, 0.50f); lip = new Color(0.36f, 0.64f, 0.64f); sand = new Color(0.82f, 0.74f, 0.56f); sky = new Color(0.70f, 0.82f, 0.92f); break;
            default: sea = new Color(0.16f, 0.46f, 0.58f); wave = new Color(0.10f, 0.42f, 0.50f); lip = new Color(0.30f, 0.66f, 0.70f); sand = new Color(0.86f, 0.78f, 0.58f); sky = new Color(0.70f, 0.84f, 0.96f); break;
        }
        if (farSea != null) farSea.material.color = sea;
        if (waveMat != null) waveMat.color = wave;
        if (lipMat != null) lipMat.color = lip;
        var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = sky; }
        RenderSettings.fogColor = Color.Lerp(sky, Color.white, 0.2f);
        Material sandM = Lit(sand), wet = Lit(sand * 0.78f, 0.5f);
        // the beach: a wet strip at the waterline, then the dry sand rising behind
        Prim(PrimitiveType.Cube, "Wet Sand", new Vector3(0, -0.35f, -60f), new Vector3(1500f, 0.6f, 8f), wet, 0f, -2f);
        Prim(PrimitiveType.Cube, "The Beach", new Vector3(0, 0.6f, -82f), new Vector3(1500f, 2.4f, 40f), sandM, 0f, -5f);

        switch (key)
        {
            case "thornwood":
            {
                Material river = Lit(new Color(0.22f, 0.40f, 0.40f), 0.6f), fir = Lit(new Color(0.16f, 0.32f, 0.18f)), bark = Lit(new Color(0.34f, 0.24f, 0.14f)), drift = Lit(new Color(0.66f, 0.60f, 0.52f));
                Prim(PrimitiveType.Cube, "The River's Mouth", new Vector3(-24f, 0.95f, -84f), new Vector3(16f, 0.2f, 44f), river, 8f);
                for (int i = 0; i < 4; i++) Prim(PrimitiveType.Sphere, "Sandbar", new Vector3(-30f + i * 22f + Rv() * 6f, -0.9f, -40f + Rv() * 10f), new Vector3(18f, 1.4f, 6f), wet, Rv() * 30f);
                for (int i = 0; i < 200; i++)
                {
                    float x = -370f + Rv() * 740f; if (Mathf.Abs(x + 24f) < 12f) continue;
                    float z = -104f - Rv() * 40f, s = 0.8f + Rv() * 0.8f;
                    Prim(PrimitiveType.Cylinder, "Fir", new Vector3(x, 2f + 1.2f * s, z), new Vector3(0.5f, 1.2f, 0.5f) * s, bark);
                    Prim(PrimitiveType.Capsule, "Fir Boughs", new Vector3(x, 2f + 4.6f * s, z), new Vector3(3.0f, 4.2f, 3.0f) * s, fir);
                }
                for (int i = 0; i < 6; i++) Prim(PrimitiveType.Cylinder, "Driftwood", new Vector3(-60f + Rv() * 120f, 0.5f, -72f - Rv() * 8f), new Vector3(0.35f, 2.2f, 0.35f), drift, Rv() * 180f, 0f, 90f);
                break;
            }
            case "sunfall":
            {
                Material palm = Lit(new Color(0.56f, 0.44f, 0.30f)), frond = Lit(new Color(0.24f, 0.56f, 0.26f)), coral = Lit(new Color(0.86f, 0.52f, 0.46f)), coral2 = Lit(new Color(0.74f, 0.66f, 0.42f)), lagoon = Lit(new Color(0.32f, 0.80f, 0.80f), 0.7f);
                Prim(PrimitiveType.Cube, "The Lagoon", new Vector3(0, 0.3f, -140f), new Vector3(1500f, 0.2f, 60f), lagoon);
                for (int i = 0; i < 125; i++)
                {
                    float x = -480f + Rv() * 630f, z = -78f - Rv() * 22f, h = 5f + Rv() * 4f, lean = (Rv() - 0.5f) * 30f;
                    var trunk = Prim(PrimitiveType.Cylinder, "Palm", new Vector3(x, 1.4f + h * 0.5f, z), new Vector3(0.4f, h * 0.5f, 0.4f), palm, 0f, lean * 0.3f, lean);
                    Vector3 top = trunk.transform.localPosition + trunk.transform.localRotation * Vector3.up * h * 0.5f;
                    for (int f = 0; f < 6; f++) Prim(PrimitiveType.Cube, "Frond", top + Quaternion.Euler(0, f * 60f, 0) * new Vector3(0, 0, 1.4f), new Vector3(0.6f, 0.08f, 3.0f), frond, f * 60f, 18f);
                }
                for (int i = 0; i < 62; i++) Prim(PrimitiveType.Sphere, "Coral Head", new Vector3(-420f + Rv() * 540f, -1.2f + Rv() * 0.5f, -66f + Rv() * 8f), new Vector3(2f + Rv() * 3f, 1f + Rv(), 2f + Rv() * 3f), Rv() < 0.5f ? coral : coral2);
                break;
            }
            case "mistral":
            {
                Material rock = Lit(new Color(0.46f, 0.44f, 0.42f)), turf = Lit(new Color(0.42f, 0.56f, 0.32f)), bark = Lit(new Color(0.32f, 0.24f, 0.18f)), leaf = Lit(new Color(0.30f, 0.44f, 0.24f));
                for (int i = 0; i < 34; i++)
                {
                    float x = -230f + i * 26f + Rv() * 8f, h = 28f + Rv() * 18f;
                    Prim(PrimitiveType.Cube, "Bluff", new Vector3(x, h * 0.5f - 2f, -104f - Rv() * 6f), new Vector3(28f + Rv() * 8f, h, 24f), rock, (Rv() - 0.5f) * 12f);
                    Prim(PrimitiveType.Cube, "Bluff Turf", new Vector3(x, h - 1.6f, -104f), new Vector3(30f, 1.2f, 26f), turf, (Rv() - 0.5f) * 12f);
                    if (Rv() < 0.6f) { Prim(PrimitiveType.Cylinder, "Wind-bent Tree", new Vector3(x + 4f, h + 1.8f, -98f), new Vector3(0.5f, 2f, 0.5f), bark, 0f, 0f, 24f); Prim(PrimitiveType.Sphere, "Crown", new Vector3(x + 6.5f, h + 4.2f, -98f), new Vector3(6f, 2.4f, 3.5f), leaf); }
                }
                for (int i = 0; i < 12; i++) Prim(PrimitiveType.Cube, "Cliff Path", new Vector3(30f + i * 1.6f, 1.2f + i * 2.4f, -92f - i * 0.6f), new Vector3(2.4f, 0.4f, 3f), rock, 20f);
                for (int i = 0; i < 32; i++) Prim(PrimitiveType.Sphere, "Boulder", new Vector3(-200f + Rv() * 760f, 0.3f, -66f - Rv() * 10f), Vector3.one * (1.5f + Rv() * 3f), rock);
                break;
            }
            default:   // saltmere
            {
                Material rock = Lit(new Color(0.42f, 0.40f, 0.38f)), grass = Lit(new Color(0.40f, 0.56f, 0.30f)), white = Lit(new Color(0.94f, 0.93f, 0.90f)), red = Lit(new Color(0.70f, 0.16f, 0.14f)),
                         lamp = Glow(new Color(1f, 0.86f, 0.52f), 1.6f), wood = Lit(new Color(0.46f, 0.34f, 0.22f)), plank = Lit(new Color(0.62f, 0.50f, 0.36f)), wall = Lit(new Color(0.90f, 0.86f, 0.76f)), roof = Lit(new Color(0.36f, 0.48f, 0.62f));
                // the Gull Head: a ridge of rock off to the left, running out to sea, the lighthouse on its end
                for (int i = 0; i < 10; i++)
                {
                    float u = i / 9f, h = 7f + 10f * Mathf.Sin(u * Mathf.PI * 0.8f + 0.3f) + Rv() * 3f;
                    Vector3 at = new Vector3(-118f + u * 22f, h * 0.5f - 1f, -70f + u * 150f);
                    Prim(PrimitiveType.Cube, "Gull Head Rock", at, new Vector3(16f + Rv() * 6f, h, 18f + Rv() * 6f), rock, Rv() * 30f, Rv() * 8f - 4f, Rv() * 8f - 4f);
                    Prim(PrimitiveType.Cube, "Gull Head Turf", new Vector3(at.x, h - 1.0f, at.z), new Vector3(14f, 0.6f, 16f), grass, Rv() * 30f);
                }
                Vector3 lh = new Vector3(-96f, 14f, 84f);
                for (int b = 0; b < 5; b++) Prim(PrimitiveType.Cylinder, "Lighthouse", lh + new Vector3(0, 1.4f + b * 2.8f, 0), new Vector3(3.2f - b * 0.22f, 1.4f, 3.2f - b * 0.22f), b % 2 == 0 ? white : red);
                Prim(PrimitiveType.Cylinder, "Lantern", lh + new Vector3(0, 15.4f, 0), new Vector3(1.6f, 0.8f, 1.6f), lamp);
                Prim(PrimitiveType.Sphere, "Lighthouse Cap", lh + new Vector3(0, 16.4f, 0), new Vector3(1.8f, 1.0f, 1.8f), red);
                // the Long Pier on the left, stopping short of the waves (the long rights run a good 300 m the other way)
                for (int i = 0; i < 10; i++) for (int s = -1; s <= 1; s += 2) Prim(PrimitiveType.Cylinder, "Pier Post", new Vector3(-62f + s * 1.8f, 1.0f, -80f + i * 5f), new Vector3(0.35f, 2.4f, 0.35f), wood);
                Prim(PrimitiveType.Cube, "Pier Deck", new Vector3(-62f, 3.4f, -57f), new Vector3(4f, 0.3f, 50f), plank);
                for (int i = 0; i < 32; i++)
                {
                    float x = -70f + i * 18f + Rv() * 4f, z = -92f - Rv() * 4f;
                    Prim(PrimitiveType.Cube, "Beach House", new Vector3(x, 3.4f, z), new Vector3(7f, 4.4f, 6f), wall);
                    Prim(PrimitiveType.Cube, "Beach House Roof", new Vector3(x, 6.4f, z), new Vector3(5f, 5f, 6.4f), roof, 0f, 0f, 45f);
                }
                break;
            }
        }
    }
}
