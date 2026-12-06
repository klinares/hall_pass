using UnityEngine;

/// <summary>
/// Phase 12.4 (HOMEROOM): one of the four rooms of Home12. The four rooms are the same 12 m square at the same place in the game (HomeGame switches one on at a time),
/// but they are BAKED side by side, 60 m apart on x (their lightmaps cannot share a place). On Awake a room slides to the origin, where the grid, her spawn and every
/// piece are. Baked lightmaps live on the renderers, so moving a static room costs nothing and the light stays on it.
/// </summary>
public sealed class Home12Space : MonoBehaviour
{
    public int index;

    void Awake() { transform.position = Vector3.zero; }
}
