using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Menu 6, Hellgate's pieces (simple art): the fallen kings' statues along the causeway, and the pilgrims' ossuary inside the
// Great Gate, its door stopped with a round stone and an iron ring (the way down). Braziers with "violet" burn violet.
public static partial class LuminarSceneBuilder
{
    static void Statue(Transform parent, VBuilding b, Vector3 c, Terrain terrain)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, -1, 0.0f);
        Material stone = Matte("Statue Stone", new Color(0.42f, 0.40f, 0.44f));
        f.Put("Plinth", new Vector3(0, 0.9f, 0), new Vector3(b.w, 1.8f, b.d), tStoneDark);
        f.Put("King", new Vector3(0, 4.2f, 0), new Vector3(1.2f, 4.8f, 0.9f), stone);
        f.Put("King's Head", new Vector3(0, 7.0f, 0), new Vector3(0.8f, 0.8f, 0.8f), stone, default, false);
        f.Put("Crown", new Vector3(0, 7.5f, 0), new Vector3(0.9f, 0.3f, 0.9f), stone, default, false);
        f.Put("Sword", new Vector3(0.75f, 3.4f, 0.3f), new Vector3(0.15f, 3.2f, 0.12f), stone, new Vector3(0, 0, -6), false);
        f.Put("Broken Arm", new Vector3(-0.9f, 0.3f + 1.8f, 0.9f), new Vector3(0.4f, 0.4f, 1.6f), stone, new Vector3(0, 40, 80), false);
    }

    static void Ossuary(Transform parent, VBuilding b, Vector3 c, Terrain terrain, int wallLayer, List<LuminarUsePoint> points)
    {
        Frame f = MakeFrame(parent, b.name, c, b.yaw, b.w, b.d, terrain, wallLayer, 0.2f);
        float W = b.w, D = b.d, H = 5f;
        f.Put("Ossuary", new Vector3(0, H / 2, 0), new Vector3(W, H, D), aSoot ?? tStoneDark, default, true, true);
        f.Put("Ossuary Roof", new Vector3(0, H + 0.4f, 0), new Vector3(W + 0.6f, 0.8f, D + 0.6f), tStoneDark);
        f.Put("Door Recess", new Vector3(0, 1.4f, D / 2 + 0.02f), new Vector3(2.4f, 2.8f, 0.04f), tDark ?? vGlass, default, false);
        var stone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stone.name = "Round Stone"; stone.transform.SetParent(f.root, false);
        stone.transform.localPosition = new Vector3(0, 1.45f, D / 2 + 0.35f); stone.transform.localRotation = Quaternion.Euler(90, 0, 0);
        stone.transform.localScale = new Vector3(2.9f, 0.3f, 2.9f);
        stone.GetComponent<Renderer>().sharedMaterial = tStone;
        f.Put("Iron Ring", new Vector3(0.6f, 1.5f, D / 2 + 0.68f), new Vector3(0.36f, 0.36f, 0.06f), vIron, default, false);
        var u = new GameObject("The Round Stone").AddComponent<LuminarUsePoint>();
        u.transform.SetParent(f.root, false); u.transform.localPosition = new Vector3(0, 0, D / 2 + 1.8f);
        u.action = LuminarUsePoint.ActionKind.Talk; u.label = b.name; u.verb = "Look at"; u.speaker = b.name; u.reach = 2.6f;
        u.lines = b.lines != null && b.lines.Length > 0 ? b.lines : new[] { "The ossuary door is stopped with a round stone." };
        points.Add(u);
        var place = f.root.gameObject.AddComponent<LuminarPlace>(); place.placeName = b.name; place.radius = 8f;
    }
}
