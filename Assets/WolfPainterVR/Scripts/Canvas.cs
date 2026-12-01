using NUnit.Framework.Constraints;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(MeshFilter), typeof(MeshCollider))]
public class Canvas : MonoBehaviour
{
    public GameObject tip;
    public Color color;
    public float width;
    public ComputeShader paintShader;
    public RenderTexture targetTexture;
    public float opacity;
    public float hardness;

    public bool UnBooleen;

    private int kernel;
    private Bounds meshBounds;

    [SerializeField, Min(0f)]
    private float contactTolerance = 0.01f;

    private void Start()
    {
        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        meshBounds = mesh.bounds;
        kernel = paintShader.FindKernel("CSMain");
        paintShader.SetTexture(kernel, "_Result", targetTexture);
    }

    private void Update()
    {
        if (!(IsTipTouchingCanvas(out Vector3 localPosition) && UnBooleen))
        {
            return;
        }

        float u = (localPosition.x - meshBounds.min.x) / meshBounds.size.x;
        float v = (localPosition.z - meshBounds.min.z) / meshBounds.size.z;

        Vector2 pixelPosition = new Vector2(u * (targetTexture.width - 1), v * (targetTexture.height - 1));

        Debug.Log("yay");
        
        paintShader.SetVector("_Position", new Vector4(pixelPosition.x, pixelPosition.y, 0f, 0f));
        paintShader.SetVector("_Color", color);
        paintShader.SetFloat("_Size", width);
        paintShader.SetFloat("_Opacity", opacity);
        paintShader.SetFloat("_Hardness", hardness);
        paintShader.Dispatch(kernel, 32, 32, 1);
    }

    private bool IsTipTouchingCanvas(out Vector3 localPosition)
    {
        localPosition = transform.InverseTransformPoint(tip.transform.position);
        bool isWithinBounds =
            localPosition.x >= meshBounds.min.x &&
            localPosition.x <= meshBounds.max.x &&
            localPosition.z >= meshBounds.min.z &&
            localPosition.z <= meshBounds.max.z;

        Vector3 planePoint = transform.TransformPoint(meshBounds.center);
        Vector3 offset = tip.transform.position - planePoint;
        float distanceFromPlane = Mathf.Abs(Vector3.Dot(offset, transform.forward));
        bool touch = isWithinBounds && distanceFromPlane <= contactTolerance;
        return touch;
    }
}
