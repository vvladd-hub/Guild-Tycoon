using UnityEngine;
using UnityEngine.UI;

// Один общий материал UI для кремового основания и дуги от верхней точки.
public sealed class IndicatorMedallion : MaskableGraphic
{
    private float progress;
    private Color32 accent;

    public void SetProgress(float value, Color32 tint)
    {
        if (progress == value && accent.Equals(tint)) return;
        progress = value;
        accent = tint;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var brown = new Color32(68, 34, 17, 255);
        Arc(mesh, 0, 1, 1, brown);
        if (progress >= 0)
        {
            Arc(mesh, .69f, .9f, 1, new Color32(154, 119, 81, 255));
            Arc(mesh, .69f, .9f, progress, accent);
        }
        Arc(mesh, 0, progress < 0 ? .88f : .65f, 1, new Color32(255, 237, 199, 255));
    }

    private void Arc(VertexHelper mesh, float inner, float outer, float fraction, Color32 tint)
    {
        if (fraction <= 0) return;
        int steps = Mathf.CeilToInt(40 * fraction);
        for (int i = 0; i <= steps; i++)
        {
            float angle = 2 * Mathf.PI * fraction * i / steps;
            Vector3 radius = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle)) * (rectTransform.rect.width * .5f);
            int index = mesh.currentVertCount;
            mesh.AddVert(radius * inner, tint, Vector2.zero);
            mesh.AddVert(radius * outer, tint, Vector2.zero);
            if (i == 0) continue;
            mesh.AddTriangle(index - 2, index - 1, index + 1);
            mesh.AddTriangle(index - 2, index + 1, index);
        }
    }
}
