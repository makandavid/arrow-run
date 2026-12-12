using Google.XR.Cardboard;
using UnityEngine;
using UnityEngine.InputSystem;

public class BowController : MonoBehaviour
{
    [SerializeField] private Arrow arrowPrefab;
    [SerializeField] private PlayerHealth health;

    [Header("Shooting")]
    [SerializeField] private float minSpeed = 20f;
    [SerializeField] private float maxSpeed = 150f;
    [SerializeField] private float maxChargeTime = 1f;
    [SerializeField] private float shootCooldown = 0.8f;

    [Header("Teleport")]
    [SerializeField] private float lookDownThreshold = -0.3f;  // camera forward.y below this counts as "looking at the ground"
    [SerializeField] private float teleportDistance = 6f;
    [SerializeField] private float teleportCooldown = 5f;
    [SerializeField] private float teleportInvulnerability = 1.5f;
    [SerializeField] private float trackStartZ = 0f;

    [Header("Full draw")]
    [SerializeField] private float fullDrawSpeedFactor = 0.3f; // running speed multiplier while the bow is fully charged

    [Header("Recenter")]
    [SerializeField] private float doubleTapWindow = 0.35f; // two taps closer together than this recenter the view
    [SerializeField] private float tapMaxHold = 0.2f; // a press shorter than this is a tap, not a draw

    [Header("Shield")]
    [SerializeField] private float shieldGazeAngle = 7f;
    [SerializeField] private float shieldGazeDistance = 5f;

    [Header("Bow view")]
    [SerializeField] private BowView bowView;

    [Header("Feedback")]
    [SerializeField] private Vignette vignette;

    private Transform player;
    private PlayerRunner runner;
    private Shield carriedShield;
    private bool charging;
    private float chargeStart, nextShot, tripleUntil, nextTeleport;

    private float pressTime; // when the current press started
    private float lastTapTime = float.NegativeInfinity; // release time of the previous tap
    private bool suppressPress; // this press is the second half of a recenter gesture

    // 0 at rest, 1 at full draw. It reads Time.time directly, so the HUD bar and
    // the white vignette fill in exactly maxChargeTime seconds.
    public float Charge
    {
        get
        {
            if (!charging || carriedShield != null || GameManager.Instance.IsOver) return 0f;
            return Mathf.Clamp01((Time.time - chargeStart) / maxChargeTime);
        }
    }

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
        ActionButton.RegisterActionButton();

        if (GameManager.Instance.IsOver) return;

        if (carriedShield != null)
        {
            charging = false;
            carriedShield.SetRaised(ActionButton.IsHeld);
            if (runner != null) runner.SetSpeedFactor(1f);
            return;
        }

        bool isLookingDown = transform.forward.y < lookDownThreshold;

        if (ActionButton.ReadInput())
        {
            pressTime = Time.time;

            if (Time.time - lastTapTime <= doubleTapWindow)
            {
                RecenterView();
                suppressPress = true;
                charging = false;
                lastTapTime = float.NegativeInfinity;
            }
            else if (TryPickUpShield())
            {
                charging = false;
            }
            else if (isLookingDown)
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

        if (ActionButton.WasReleasedThisFrame)
        {
            if (suppressPress)
            {
                suppressPress = false;
            }
            else
            {
                bool wasTap = Time.time - pressTime <= tapMaxHold;

                if (wasTap) lastTapTime = Time.time;

                if (charging)
                {
                    charging = false;
                    if (!wasTap) Shoot(charge);
                }
            }
        }
    }

    private void LateUpdate()
    {
        if (vignette != null) vignette.SetCharge(Charge);

        if (bowView == null) return;

        if (GameManager.Instance.IsOver)
        {
            bowView.SetCharging(false);
            return;
        }

        bowView.SetVisible(carriedShield == null);
        bowView.SetCharging(charging);
    }

    public void RecenterView()
    {
        if (!Application.isEditor) Api.Recenter();
        Debug.Log("Recentered the view.");
    }

    private bool TryPickUpShield()
    {
        Shield best = null;
        float bestDistance = shieldGazeDistance;

        foreach (Shield shield in FindObjectsByType<Shield>())
        {
            if (shield == null || shield.Carried) continue;

            Vector3 to = shield.transform.position - transform.position;
            float distance = to.magnitude;

            if (distance > bestDistance || distance < 0.01f) continue;
            if (Vector3.Angle(transform.forward, to) > shieldGazeAngle) continue;

            best = shield;
            bestDistance = distance;
        }

        if (best == null) return false;

        carriedShield = best;
        carriedShield.PickUp(transform);
        return true;
    }

    private void TryTeleport()
    {
        if (Time.time < nextTeleport) return;
        nextTeleport = Time.time + teleportCooldown;

        Vector3 pos = player.position;
        pos.z = Mathf.Max(trackStartZ, pos.z - teleportDistance);
        player.position = pos;

        GameAudio.PlayTeleport();

        if (vignette != null) vignette.TeleportFlash();
        health.GrantInvulnerability(teleportInvulnerability);
    }

    private void Shoot(float charge)
    {
        if (Time.time < nextShot) return;
        nextShot = Time.time + shootCooldown;
        GameAudio.PlayShot();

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
