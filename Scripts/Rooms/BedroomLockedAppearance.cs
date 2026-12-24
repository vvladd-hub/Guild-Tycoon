using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class BedroomLockedAppearance : MonoBehaviour
{
    [SerializeField] private BedroomRoom bedroom;
    [SerializeField] private Renderer[] surfaces;
    private readonly Dictionary<Renderer, MaterialPropertyBlock[]> original = new Dictionary<Renderer, MaterialPropertyBlock[]>();

    private void OnEnable()
    {
        if (bedroom != null) bedroom.PurchaseChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (bedroom != null) bedroom.PurchaseChanged -= Refresh;
        Restore();
    }

    private void Refresh()
    {
        Restore();
        if (bedroom == null || bedroom.IsPurchased || surfaces == null) return;
        foreach (Renderer surface in surfaces)
        {
            if (surface == null) continue;
            Material[] materials = surface.sharedMaterials;
            var blocks = new MaterialPropertyBlock[materials.Length];
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null || !materials[i].HasProperty("_BaseColor")) continue;
                var previous = new MaterialPropertyBlock();
                surface.GetPropertyBlock(previous, i);
                blocks[i] = previous;
                var dark = new MaterialPropertyBlock();
                surface.GetPropertyBlock(dark, i);
                Color color = previous.HasColor("_BaseColor") ? previous.GetColor("_BaseColor") : materials[i].GetColor("_BaseColor");
                color.r *= 0.32f; color.g *= 0.32f; color.b *= 0.32f;
                dark.SetColor("_BaseColor", color);
                surface.SetPropertyBlock(dark, i);
            }
            original[surface] = blocks;
        }
    }

    private void Restore()
    {
        foreach (var entry in original)
            if (entry.Key != null)
                for (int i = 0; i < entry.Value.Length; i++)
                    if (entry.Value[i] != null) entry.Key.SetPropertyBlock(entry.Value[i], i);
        original.Clear();
    }
}
