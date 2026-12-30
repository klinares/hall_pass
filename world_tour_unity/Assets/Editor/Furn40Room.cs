// FURN40: the fixed furniture of her room (Home12Builder): the writing desk and its stool, and the mats at the doors. Same groups and materials as before,
// so no batch is added. NotebookDesk_Spot, DoorOut and the doors are placed by Home12Builder, unchanged.
using UnityEngine;
using S = Furn40Shapes;

public static partial class Home12Builder
{
    static void Desk40(Kit k)
    {
        Pen40 Q(Material m) => new Pen40(k.R(m, "WritingDesk"));
        var wood = Q(M.deskWood);
        wood.Slab(V(0, 0.76f, 0), 1.42f, 0.062f, 0.72f, 0.15f, 0.025f, 5);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) wood.Leg(V(sx * 0.65f, 0f, sz * 0.29f), V(sx * 0.6f, 0.74f, sz * 0.25f), 0.024f, 0.05f);
        wood.Panel(V(0, 0.62f, 0.27f), 1.2f, 0.22f, 0.035f, 0.03f, 0.09f, 0.012f, 4);
        wood.Slab(V(0.36f, 0.645f, -0.04f), 0.52f, 0.17f, 0.55f, 0.05f, 0.022f, 3);
        wood.Panel(V(0.36f, 0.645f, -0.322f), 0.45f, 0.115f, 0.028f, 0.035f, 0.035f, 0.011f, 3);
        Q(M.brass).Ball(V(0.36f, 0.648f, -0.35f), V(0.055f, 0.055f, 0.045f), 10);
        Q(M.F(0)).Slab(V(0, 0.8f, -0.05f), 0.74f, 0.03f, 0.5f, 0.04f, 0.012f, 3);
        var paper = Q(M.paper);
        paper.Slab(V(-0.17f, 0.822f, -0.05f), 0.33f, 0.022f, 0.44f, 0.025f, 0.009f, 2, 0, 6f);
        paper.Slab(V(0.17f, 0.822f, -0.05f), 0.33f, 0.022f, 0.44f, 0.025f, 0.009f, 2, 0, -6f);
        Q(M.F(5)).Turned(V(-0.55f, 0.79f, 0.2f), new[] { new Vector2(0, 0), new Vector2(0.038f, 0), new Vector2(0.055f, 0.03f), new Vector2(0.048f, 0.1f), new Vector2(0.056f, 0.112f), new Vector2(0.04f, 0.11f), new Vector2(0, 0.09f) }, 14);
        for (int i = 0; i < 3; i++)
            Q(i == 0 ? M.bloomPink : i == 1 ? M.bloomYellow : M.bloomBlue).Tube(0.009f, 0.009f, 6, V(-0.55f + (i - 1) * 0.012f, 0.88f, 0.2f), V(-0.55f + (i - 1) * 0.045f, 0.99f, 0.2f));
        // the stool: a round cushion on turned legs
        var at = Matrix4x4.TRS(V(0, 0, -0.75f), Quaternion.identity, new Vector3(0.93f, 0.86f, 0.93f));
        S.Stool(Q(M.deskWood).In(at), Q(M.F(3)).In(at));
    }

    static void StreetMat40(Kit k)
    {
        S.Mat(new Pen40(k.R(M.rubber, "DoorOut")), new Pen40(k.R(M.coir, "DoorOut")), Vector3.zero, 3.0f, 1.5f, 0.036f, 0.15f);
    }

    /// <summary>The mat before a room door (name is the door's group; into = the direction into the room along x).</summary>
    static void DoorMat40(Kit k, string name, float into)
    {
        var at = V(0.8f * into, 0, 0);
        S.Mat(new Pen40(k.R(M.F(5), name)), new Pen40(k.R(M.paintWhite, name)), at, 1.0f, 1.6f, 0.04f, 0.15f);
    }
}

public static partial class Home12Builder
{
    /// <summary>Thin picture-frame mouldings above the chair rail: between the windows of the back wall and either side of the room doors. Flat (2 cm), in the
    /// trim each wall already has, so nothing she hangs or stands is in the way and no draw is added.</summary>
    static void Mouldings40(Kit k, Material trim, float[] windows, bool back)
    {
        void Frame(string g, Vector3 c, bool side, float w, float h)
        {
            var r = k.R(trim, g, true);
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 up = new Vector3(0, s * (h - 0.05f) * 0.5f, 0), across = side ? new Vector3(0, 0, s * (w - 0.05f) * 0.5f) : new Vector3(s * (w - 0.05f) * 0.5f, 0, 0);
                Box(r, c + up, side ? new Vector3(0.03f, 0.05f, w) : new Vector3(w, 0.05f, 0.03f), 0.01f);
                Box(r, c + across, side ? new Vector3(0.03f, h - 0.1f, 0.05f) : new Vector3(0.05f, h - 0.1f, 0.03f), 0.01f);
            }
        }
        if (back)
        {
            // the free stretches of the back wall: from each corner to the nearest curtain and between curtains
            float left = -5.75f;
            var list = new System.Collections.Generic.List<float>(windows); list.Sort(); list.Add(float.MaxValue);
            foreach (float wx in list)
            {
                float right = wx == float.MaxValue ? 5.75f : wx - 1.65f;
                if (right - left > 0.7f) Frame("WallB", new Vector3((left + right) * 0.5f, 2.3f, 5.985f), false, right - left - 0.2f, 1.9f);
                left = wx + 1.65f;
            }
        }
        foreach (int side in new[] { -1, 1 })
            foreach (var (z, w) in new[] { (-4.55f, 1.9f), (-2.45f, 1.9f), (2.45f, 1.9f), (4.55f, 1.9f) })
                Frame(side < 0 ? "WallW" : "WallE", new Vector3(side * 5.985f, 2.3f, z), true, w, 1.9f);
    }
}
