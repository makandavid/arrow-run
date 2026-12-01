using UnityEngine;
using UnityEngine.InputSystem;

public class BowController : MonoBehaviour
{
    [SerializeField] private Arrow arrowPrefab;
    [SerializeField] private PlayerHealth health;

    [Header("Shooting")]
    [SerializeField] private float minSpeed = 20f;
    [SerializeField] private float maxSpeed = 150f;
    [SerializeField] private float maxChargeTime = 2f;
    [SerializeField] private float shootCooldown = 0.8f;

    [Header("Teleport")]
    [SerializeField] private float lookDownThreshold = -0.3f;  // camera forward.y below this counts as "looking at the ground"
    [SerializeField] private float teleportDistance = 6f;
    [SerializeField] private float teleportCooldown = 5f;
    [SerializeField] private float teleportInvulnerability = 1.5f;
    [SerializeField] private float trackStartZ = 0f;

    [Header("Full draw")]
    [SerializeField] private float fullDrawSpeedFactor = 0.3f; // running speed multiplier while the bow is fully charged

    private Transform player;
    private PlayerRunner runner;
    private bool charging;
    private float chargeStart, nextShot, tripleUntil, nextTeleport;

    public void GrantTripleShot(float seconds) { tripleUntil = Time.time + seconds; }

    private void Awake()
    {
        player = transform.root;
        runner = player.GetComponent<PlayerRunner>();
    }

    private void Start()
    {
        ActionButton.Init();

        foreach (InputDevice device in InputSystem.devices)
            Debug.Log($"Input device: '{device.displayName}' layout={device.layout} " +
                      $"gamepad={device is Gamepad} joystick={device is Joystick}");
    }

    private void Update()
    {
        // Same order as the example: register the button, then read it, both every frame. The
        // very first press therefore binds and acts on the same frame (the example behaves the
        // same way, because it saves the keycode before it reads it).
        ActionButton.RegisterActionButton();

        if (GameManager.Instance.IsOver) return;

        bool isLookingDown = transform.forward.y < lookDownThreshold;

        if (ActionButton.ReadInput())
        {
            if (isLookingDown)
            {
                TryTeleport();
            }
            else if (!charging)
            {
                charging = true;
                chargeStart = Time.time;
            }
        }

        float charge = charging ? Mathf.Clamp01((Time.time - chargeStart) / maxChargeTime) : 0f;
        if (runner != null) runner.SetSpeedFactor(charge >= 1f ? fullDrawSpeedFactor : 1f);

        // Only one button exists, so the release always belongs to the press that started the
        // draw - there is no second control that could cancel it.
        if (charging && ActionButton.WasReleasedThisFrame)
        {
            Shoot(charge);
            charging = false;
        }
    }

    private void TryTeleport()
    {
        if (Time.time < nextTeleport) return;
        nextTeleport = Time.time + teleportCooldown;

        Vector3 pos = player.position;
        pos.z = Mathf.Max(trackStartZ, pos.z - teleportDistance);
        player.position = pos;

        health.GrantInvulnerability(teleportInvulnerability);
    }

    private void Shoot(float charge)
    {
        if (Time.time < nextShot) return;
        nextShot = Time.time + shootCooldown;

        float speed = Mathf.Lerp(minSpeed, maxSpeed, charge);
        Vector3 origin = transform.position + transform.forward * 0.6f - transform.up * 0.15f;

        Fire(origin, transform.forward, speed);
        if (Time.time < tripleUntil)
        {
            Fire(origin, Quaternion.AngleAxis(-2f, transform.up) * transform.forward, speed);
            Fire(origin, Quaternion.AngleAxis(2f, transform.up) * transform.forward, speed);
        }
    }

    private void Fire(Vector3 origin, Vector3 dir, float speed)
    {
        var a = Instantiate(arrowPrefab, origin, Quaternion.LookRotation(dir));
        a.Launch(dir * speed, true);
    }
}
