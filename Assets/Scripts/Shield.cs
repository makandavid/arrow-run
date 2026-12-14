using System.Collections.Generic;
using UnityEngine;

public class Shield : MonoBehaviour
{
    [Header("On the track")]
    [SerializeField] private float worldHeight = 1f;
    [SerializeField] private float spinSpeed = 30f;

    [Header("In hand")]
    [SerializeField] private float carriedHeight = 0.5f;
    [SerializeField] private Vector3 restPosition = new Vector3(0f, -0.38f, 0.7f);
    [SerializeField] private Vector3 raisedPosition = new Vector3(0f, -0.16f, 0.7f);
    [SerializeField] private Vector3 carriedRotation = new Vector3(0f, -90f, 0f);
    [SerializeField] private float raiseSpeed = 5f;

    [Header("Blocking")]
    [SerializeField] private float consumeDelay = 0.6f;

    private BoxCollider hitbox;
    private bool carried;
    private bool raised;
    private bool blocking;
    private float consumeAt;
    private Vector3 targetPosition;
    private Vector3 baseScale;
    private bool highlighted;

    public bool Carried => carried;

    private static readonly List<Shield> active = new List<Shield>();
    public static IReadOnlyList<Shield> Active => active;

    private void OnEnable()
    {
        if (!active.Contains(this)) active.Add(this);
    }

    private void OnDisable()
    {
        active.Remove(this);
    }

    private void Awake()
    {
        hitbox = GetComponent<BoxCollider>();
        Fit(worldHeight);
        baseScale = transform.localScale;

        if (hitbox != null) hitbox.enabled = false;
    }

    private void Update()
    {
        if (!carried)
        {
            if (GameManager.Instance.IsOver) return;
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            return;
        }

        if (consumeAt > 0f && Time.time >= consumeAt)
        {
            Destroy(gameObject);
            return;
        }

        transform.localPosition = Vector3.MoveTowards(
            transform.localPosition, targetPosition, raiseSpeed * Time.deltaTime);
    }

    public void PickUp(Transform holder)
    {
        carried = true;
        raised = false;
        blocking = false;
        consumeAt = 0f;

        transform.SetParent(holder, false);

        transform.localRotation = Quaternion.Euler(carriedRotation);
        Fit(carriedHeight);
        baseScale = transform.localScale;
        highlighted = false;
        transform.localPosition = restPosition;
        targetPosition = restPosition;

        SizeHitbox();
        if (hitbox != null) hitbox.enabled = false;
    }

    public void SetRaised(bool value)
    {
        if (!carried) return;
        if (blocking) value = true;
        if (value == raised) return;

        raised = value;
        targetPosition = value ? raisedPosition : restPosition;

        if (hitbox != null) hitbox.enabled = value;
    }

    public void SetHighlighted(bool value)
    {
        if (highlighted == value) return;

        highlighted = value;

        if (carried) return;

        transform.localScale = baseScale * (value ? 1.12f : 1f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!carried || blocking) return;

        Arrow arrow = other.GetComponentInParent<Arrow>();
        if (arrow == null || arrow.FromPlayer) return;

        blocking = true;
        raised = true;
        targetPosition = raisedPosition;
        consumeAt = Time.time + consumeDelay;
        GameAudio.PlayShieldBlock(transform.position);

        Debug.Log("Shield blocked an arrow.");
    }

    private void Fit(float height)
    {
        Bounds bounds = Measure();
        if (bounds.size.y < 0.0001f) return;

        transform.localScale = Vector3.one * (height / bounds.size.y);
    }

    private void SizeHitbox()
    {
        if (hitbox == null) return;

        Bounds bounds = Measure();

        float scale = Mathf.Max(Mathf.Abs(transform.lossyScale.y), 0.0001f);
        float pad = 0.1f / scale;
        float minimum = 0.3f / scale;

        hitbox.center = bounds.center;
        hitbox.size = Vector3.Max(bounds.size + Vector3.one * pad, Vector3.one * minimum);
    }

    private Bounds Measure()
    {
        Bounds bounds = new Bounds();
        bool first = true;

        foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
        {
            Bounds mesh = renderer.localBounds;

            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 offset = new Vector3(
                    (corner & 1) == 0 ? -mesh.extents.x : mesh.extents.x,
                    (corner & 2) == 0 ? -mesh.extents.y : mesh.extents.y,
                    (corner & 4) == 0 ? -mesh.extents.z : mesh.extents.z);

                Vector3 point = transform.InverseTransformPoint(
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
