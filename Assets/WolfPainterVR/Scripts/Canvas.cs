using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshCollider))]
public class Canvas : MonoBehaviour
{
    [Header("Pen")]
    [SerializeField] public GameObject tip;

    [Header("Drawing settings")]
    [SerializeField] public Color color = Color.blue;
    [SerializeField, Min(1)] public int width = 1;
    [SerializeField, Range(0f, 1f)] public float opacity = 1f;
    [SerializeField, Range(0f, 1f)] public float hardness = 1f;
    [SerializeField, Min(0.01f)] private float contactTolerance = 0.01f;

    [Header("Drawing state")]
    [SerializeField] public bool isDrawing;

    [Header("Compute shader")]
    [SerializeField] private int kernel;
    [SerializeField] public ComputeShader paintShader;

    [Header("Texture")]
    [SerializeField] public RenderTexture targetTexture;

    [Header("Collider")]
    [SerializeField] private MeshCollider meshCollider;

    private void Start()
    {
        if (tip == null)
        {
            Debug.LogError("Pen tip is missing.");
            enabled = false;
        }
        meshCollider = GetComponent<MeshCollider>();
        kernel = paintShader.FindKernel("CSMain");
        paintShader.SetTexture(kernel, "_Result", targetTexture);
    }

    private void Update()
    {
        if (!(isDrawing && TryGetTouchPixelPosition(out Vector2 pixelPosition)))
        {
            return;
        }

        paintShader.SetVector("_Position", new Vector4(pixelPosition.x, pixelPosition.y, 0f, 0f));
        paintShader.SetVector("_Color", color);
        paintShader.SetFloat("_Size", width);
        paintShader.SetFloat("_Opacity", opacity);
        paintShader.SetFloat("_Hardness", hardness);
        paintShader.Dispatch(kernel, 32, 32, 1);
    }

    private bool TryGetTouchPixelPosition(out Vector2 pixelPosition)
    {
        Ray ray = new Ray(tip.transform.position + transform.up * contactTolerance, -transform.up);
        if (!meshCollider.Raycast(ray, out RaycastHit hit, contactTolerance * 2))
        {
            pixelPosition = default;
            return false;
        }

        pixelPosition = new Vector2(
            hit.textureCoord.x * (targetTexture.width - 1),
            hit.textureCoord.y * (targetTexture.height - 1));
        return true;
    }
}
