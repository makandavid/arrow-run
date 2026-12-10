using UnityEngine;

public class BowView : MonoBehaviour
{
    [Header("Model")]
    [SerializeField] private Transform model;
    [SerializeField] private float length = 1.1f;
    [SerializeField] private Vector3 modelRotation = new Vector3(0f, 0f, 90f);

    [Header("Placement")]
    [SerializeField] private Vector3 restPosition = new Vector3(0f, -0.32f, 0.65f);
    [SerializeField] private Vector3 chargedPosition = new Vector3(0f, -0.27f, 0.65f);
    [SerializeField] private float raiseSpeed = 5f;

    [Header("Nocked arrow")]
    [SerializeField] private GameObject arrow;
    [SerializeField] private Transform arrowModel;
    [SerializeField] private Vector3 nockPosition = new Vector3(0f, 0f, 0.5f);
    [SerializeField] private Vector3 arrowRotation = new Vector3(180f, 0f, 90f);
    [SerializeField] private float arrowLength = 0.7f;

    private bool charging;

    private void Awake()
    {
        FitBow();
        FitArrow();

        transform.localPosition = restPosition;
        if (arrow != null) arrow.SetActive(false);
    }

    private void Update()
    {
        Vector3 target = charging ? chargedPosition : restPosition;
        transform.localPosition = Vector3.MoveTowards(transform.localPosition, target, raiseSpeed * Time.deltaTime);

        if (arrow != null && arrow.activeSelf != charging) arrow.SetActive(charging);
    }

    public void SetCharging(bool value) => charging = value;

    public void SetVisible(bool value)
    {
        if (!value) charging = false;
        if (gameObject.activeSelf != value) gameObject.SetActive(value);
    }

    private void FitBow()
    {
        if (model == null) return;

        model.localRotation = Quaternion.Euler(modelRotation);
        Fit(model, length, transform);
    }

    private void FitArrow()
    {
        if (arrow == null || arrowModel == null) return;

        Fit(arrowModel, arrowLength, arrow.transform);

        Quaternion rotation = Quaternion.Euler(arrowRotation);
        arrow.transform.localRotation = rotation;
        arrow.transform.localPosition =
            nockPosition + rotation * (Vector3.forward * (arrowLength * 0.5f));
    }

    private void Fit(Transform part, float size, Transform space)
    {
        Bounds bounds = Measure(part, space);
        float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        if (longest < 0.0001f) return;   // no renderer, keep the authored transform

        part.localScale *= size / longest;

        bounds = Measure(part, space);
        part.localPosition -= bounds.center;
    }

    private Bounds Measure(Transform part, Transform space)
    {
        Bounds bounds = new Bounds();
        bool first = true;

        foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>(true))
        {
            Bounds mesh = renderer.localBounds;

            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 offset = new Vector3(
                    (corner & 1) == 0 ? -mesh.extents.x : mesh.extents.x,
                    (corner & 2) == 0 ? -mesh.extents.y : mesh.extents.y,
                    (corner & 4) == 0 ? -mesh.extents.z : mesh.extents.z);

                Vector3 point = space.InverseTransformPoint(
                    renderer.transform.TransformPoint(mesh.center + offset));

                if (first)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    first = false;
                }
                else
                {
                    bounds.Encapsulate(point);
                }
            }
        }

        return bounds;
    }
}
