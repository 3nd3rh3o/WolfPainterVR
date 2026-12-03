using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(BoxCollider))]
public class CanvasScript : MonoBehaviour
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
    private int kernel = 0;
    [SerializeField] public ComputeShader paintShader;

    [Header("Texture")]
    [SerializeField] public RenderTexture targetTexture;

    [SerializeField] private BoxCollider collider;

    private RenderTexture textureAsset;
    private RenderTexture runtimeTexture;
    private Renderer canvasRenderer;
    private Material originalMaterial;
    private Material runtimeMaterial;

    private void Start()
    {
        if (tip == null)
        {
            Debug.LogError("Pen tip is missing.");
            enabled = false;
            return;
        }
        canvasRenderer = GetComponent<Renderer>();
        if (targetTexture == null || paintShader == null || canvasRenderer == null ||
            canvasRenderer.sharedMaterial == null)
        {
            Debug.LogError("Canvas requires a texture, a compute shader and a renderer material.", this);
            enabled = false;
            return;
        }

        collider = GetComponent<BoxCollider>();
        kernel = paintShader.FindKernel("CSMain");

        // The asset is a template. Painting owns a GPU resource for this canvas only.
        textureAsset = targetTexture;
        runtimeTexture = new RenderTexture(textureAsset)
        {
            name = textureAsset.name + " (Runtime)",
            enableRandomWrite = true
        };
        if (!runtimeTexture.Create())
        {
            Debug.LogError("Could not create the canvas render texture.", this);
            enabled = false;
            return;
        }
        targetTexture = runtimeTexture;

        originalMaterial = canvasRenderer.sharedMaterial;
        runtimeMaterial = new Material(originalMaterial) { name = originalMaterial.name + " (Runtime)" };
        if (runtimeMaterial.HasProperty("_BaseMap"))
            runtimeMaterial.SetTexture("_BaseMap", targetTexture);
        if (runtimeMaterial.HasProperty("_MainTex"))
            runtimeMaterial.SetTexture("_MainTex", targetTexture);
        canvasRenderer.sharedMaterial = runtimeMaterial;

        ResetCanvas();
    }

    private void Update()
    {
        if (!(isDrawing && TryGetTouchPixelPosition(out Vector2 pixelPosition)))
        {
            return;
        }
        paintShader.SetTexture(kernel, "_Result", targetTexture);
        paintShader.SetVector("_Position", new Vector4(pixelPosition.x, pixelPosition.y, 0f, 0f));
        paintShader.SetVector("_Color", color);
        paintShader.SetFloat("_Size", width);
        paintShader.SetFloat("_Opacity", opacity);
        paintShader.SetFloat("_Hardness", hardness);
        paintShader.Dispatch(kernel, targetTexture.width / 8, targetTexture.height / 8, 1);
    }

    private bool TryGetTouchPixelPosition(out Vector2 pixelPosition)
    {
        // if tip is inside the box, project it on the plane

        if (collider.bounds.Contains(tip.transform.position))
        {
            Vector3 localPosition = transform.InverseTransformPoint(tip.transform.position);
            // Unity's Plane maps local (+5, 0, +5) to UV (0, 0).
            Vector2 uv = new Vector2(0.5f - localPosition.x / 10.0f, 0.5f - localPosition.z / 10.0f);
            pixelPosition = new Vector2(uv.x * targetTexture.width, uv.y * targetTexture.height);
            return true;
        }

        pixelPosition = default;
        return false;
    }
    // fill the texture with white color
    private void ResetCanvas()
    {
        var previous = RenderTexture.active;
        try
        {
            RenderTexture.active = targetTexture;
            GL.Clear(true, true, Color.white);
        }
        finally
        {
            RenderTexture.active = previous;
        }
    }

    private void OnDestroy()
    {
        if (canvasRenderer != null && canvasRenderer.sharedMaterial == runtimeMaterial)
            canvasRenderer.sharedMaterial = originalMaterial;
        if (targetTexture == runtimeTexture)
            targetTexture = textureAsset;
        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);
        if (runtimeTexture != null)
        {
            runtimeTexture.Release();
            Destroy(runtimeTexture);
        }
    }
}
