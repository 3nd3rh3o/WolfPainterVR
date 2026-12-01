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

    [SerializeField]
    private XRGrabInteractable penInteractable;

    private int kernel;
    private Bounds meshBounds;
    private bool interactPressed;

    [SerializeField, Min(0f)]
    private float contactTolerance = 0.01f;

    private void Awake()
    {
        if (penInteractable == null && tip != null)
        {
            penInteractable = tip.GetComponentInParent<XRGrabInteractable>();
        }

        if (penInteractable == null)
        {
            Debug.LogError("Canvas requires the pencil tip to be on or below an XRGrabInteractable.", this);
        }
    }

    private void Start()
    {
        Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
        meshBounds = mesh.bounds;
        kernel = paintShader.FindKernel("CSMain");
        paintShader.SetTexture(kernel, "_Result", targetTexture);
    }

    private void OnEnable()
    {
        if (penInteractable == null)
        {
            return;
        }

        penInteractable.activated.AddListener(OnPenActivated);
        penInteractable.deactivated.AddListener(OnPenDeactivated);
        penInteractable.selectExited.AddListener(OnPenSelectExited);
    }

    private void OnDisable()
    {
        if (penInteractable != null)
        {
            penInteractable.activated.RemoveListener(OnPenActivated);
            penInteractable.deactivated.RemoveListener(OnPenDeactivated);
            penInteractable.selectExited.RemoveListener(OnPenSelectExited);
        }

        interactPressed = false;
    }

    private void Update()
    {
        if (!IsTipTouchingCanvas(out Vector3 localPosition) || penInteractable == null || !penInteractable.isSelected || !interactPressed)
        {
            return;
        }

        float u = (localPosition.x - meshBounds.min.x) / meshBounds.size.x;
        float v = (localPosition.z - meshBounds.min.z) / meshBounds.size.z;
        if (u < 0f || u > 1f || v < 0f || v > 1f)
        {
            return;
        }

        Vector2 pixelPosition = new Vector2(u * (targetTexture.width - 1), v * (targetTexture.height - 1));
        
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
        float distanceFromPlane = Mathf.Abs(Vector3.Dot(offset, transform.up));
        bool touch = isWithinBounds && distanceFromPlane <= contactTolerance;
        Debug.Log(distanceFromPlane);
        return touch;
    }

    private void OnPenActivated(ActivateEventArgs args)
    {
        interactPressed = true;
    }

    private void OnPenDeactivated(DeactivateEventArgs args)
    {
        interactPressed = false;
    }

    private void OnPenSelectExited(SelectExitEventArgs args)
    {
        interactPressed = false;
    }
}
