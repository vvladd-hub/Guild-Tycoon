using UnityEngine;
using UnityEngine.Rendering;

// Световой слой над полом. Исходные рендереры и материалы комнаты не меняются.
[DisallowMultipleComponent]
public sealed class RoomSelectionHighlight : MonoBehaviour
{
    [SerializeField] private Material fillMaterial;
    [SerializeField] private Material edgeMaterial;
    [SerializeField, Min(0f)] private float floorOffset = 0.035f;
    [SerializeField, Min(0.01f)] private float edgeWidth = 0.10f;

    private GameObject visual;
    private Mesh mesh;

    public RoomUpgradeData SelectedRoom { get; private set; }

    public void Show(RoomUpgradeData room)
    {
        if (room == null || !room.TryGetComponent<Collider>(out var roomCollider) ||
            fillMaterial == null || edgeMaterial == null)
        {
            Hide();
            return;
        }

        if (visual == null)
        {
            visual = new GameObject("RoomSelectionFloor");
            mesh = new Mesh { name = "RoomSelectionFloor" };
            visual.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = visual.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { fillMaterial, edgeMaterial };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
        }

        Bounds bounds = roomCollider.bounds;
        visual.transform.position = new Vector3(bounds.center.x, bounds.min.y + floorOffset, bounds.center.z);

        float x = Mathf.Max(0.08f, bounds.extents.x - 0.035f);
        float z = Mathf.Max(0.08f, bounds.extents.z - 0.035f);
        float inset = Mathf.Min(edgeWidth, Mathf.Min(x, z) * 0.5f);
        float ix = x - inset;
        float iz = z - inset;
        mesh.Clear();
        mesh.vertices = new[]
        {
            new Vector3(-x,0,-z), new Vector3(-x,0,z), new Vector3(x,0,z), new Vector3(x,0,-z),
            new Vector3(-ix,0,-iz), new Vector3(-ix,0,iz), new Vector3(ix,0,iz), new Vector3(ix,0,-iz)
        };
        mesh.subMeshCount = 2;
        mesh.SetTriangles(new[] { 4, 5, 6, 4, 6, 7 }, 0);
        mesh.SetTriangles(new[] { 0,1,5,0,5,4, 1,2,6,1,6,5, 2,3,7,2,7,6, 3,0,4,3,4,7 }, 1);
        mesh.RecalculateBounds();
        SelectedRoom = room;
        visual.SetActive(true);
    }

    public void Hide()
    {
        SelectedRoom = null;
        if (visual != null)
            visual.SetActive(false);
    }

    private void OnDisable() => Hide();

    private void OnDestroy()
    {
        if (visual != null) Destroy(visual);
        if (mesh != null) Destroy(mesh);
    }
}

