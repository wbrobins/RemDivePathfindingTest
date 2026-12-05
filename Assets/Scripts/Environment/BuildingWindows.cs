using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(Renderer))]
public class BuildingWindows : MonoBehaviour
{
    public Vector2 cellSize = new Vector2(3f, 3.5f);     //world units per window cell
    public Vector2 edgeMargin = new Vector2(1.5f, 1.5f); //blank wall at each edge, world units
    public bool autoSeed = true;
    public int seed = 0;

    void OnEnable() { Apply(); }
    void OnValidate() { Apply(); }

    void Apply()
    {
        var r = GetComponent<Renderer>();
        var block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);

        Vector3 s = transform.lossyScale;
        float width = (s.x + s.z) * 0.5f;
        float height = s.y;

        float cols = Mathf.Max(1, Mathf.Round((width - 2f * edgeMargin.x) / cellSize.x));
        float rows = Mathf.Max(1, Mathf.Round((height - 2f * edgeMargin.y) / cellSize.y));

        float usedSeed = autoSeed
            ? Mathf.Abs(Mathf.RoundToInt(transform.localPosition.x * 73f + transform.localPosition.z * 179f)) % 1000
            : seed;

        block.SetVector("_Grid", new Vector2(cols, rows));
        block.SetVector("_EdgeMargin", new Vector2(edgeMargin.x / width, edgeMargin.y / height));
        block.SetFloat("_Seed", usedSeed);

        r.SetPropertyBlock(block);
    }
}