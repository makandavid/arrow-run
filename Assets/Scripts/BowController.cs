using Google.XR.Cardboard;
using UnityEngine;
using UnityEngine.InputSystem;

public class BowController : MonoBehaviour
{
    [SerializeField] private Arrow arrowPrefab;
    [SerializeField] private PlayerHealth health;

    [Header("Shooting")]
    [SerializeField] private float minSpeed = 20f;
    [SerializeField] private float maxSpeed = 80f;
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
    [SerializeField] private float doubleTapWindow = 0.35f;
    [SerializeField] private float tapMaxHold = 0.2f;

    [Header("Gaze recenter")]
    [SerializeField] private float gazeRecenterPitch = -0.85f; // look this far down
    [SerializeField] private float gazeRecenterHold = 2f;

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
    private Shield gazeShield;
    private VrUi ui;
    private bool charging;
    private float chargeStart, nextShot, tripleUntil, nextTeleport;
    private float gazeRecenterTime;
    private float recenterMessageUntil;

    private float pressTime; // when the current press started
    private float lastTapTime = float.NegativeInfinity; // release time of the previous tap
    private bool suppressPress; // this press is the second half of a recenter gesture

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

        ui = GetComponent<VrUi>();
        if (ui == null) ui = gameObject.AddComponent<VrUi>();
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

        if (ui != null && ui.IsPaused)
        {
            ui.HandlePausedInput();
            return;
        }

        if (GameManager.Instance.IsOver)
        {
            ClearGazeShield();
            return;
        }

        UpdateGazeShield();

        if (ui != null && ui.PauseButtonGazed && ActionButton.ReadInput())
        {
            charging = false;
            ClearGazeShield();
            ui.Pause();
            return;
        }

        if (carriedShield != null)
        {
            charging = false;
            carriedShield.SetRaised(ActionButton.IsHeld);
            if (runner != null) runner.SetSpeedFactor(1f);
            return;
        }

        if (TryGazeRecenter()) return;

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
        if (ui != null && ui.IsPaused) return;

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
        if (gazeShield == null) return false;

        carriedShield = gazeShield;
        gazeShield = null;
        carriedShield.SetHighlighted(false);
        carriedShield.PickUp(transform);

        if (ui != null)
        {
            ui.SetSelection(false);
            ui.SetHint(null);
        }

        return true;
    }

    private void UpdateGazeShield()
    {
        Shield best = null;

        if (carriedShield == null)
        {
            float bestDistance = shieldGazeDistance;

            foreach (Shield shield in Shield.Active)
            {
                if (shield == null || shield.Carried) continue;

                Vector3 to = shield.transform.position - transform.position;
                float distance = to.magnitude;

                if (distance > bestDistance || distance < 0.01f) continue;
                if (Vector3.Angle(transform.forward, to) > shieldGazeAngle) continue;

                best = shield;
                bestDistance = distance;
            }
        }

        if (best != gazeShield)
        {
            if (gazeShield != null) gazeShield.SetHighlighted(false);

            gazeShield = best;
            if (gazeShield != null) gazeShield.SetHighlighted(true);
        }

        if (ui != null)
        {
            ui.SetSelection(gazeShield != null);
            ui.SetHint(gazeShield != null ? "Press to pick up shield" : null);
        }
    }

    private void ClearGazeShield()
    {
        if (gazeShield != null) gazeShield.SetHighlighted(false);

        gazeShield = null;

        if (ui != null)
        {
            ui.SetSelection(false);
            ui.SetHint(null);
        }
    }

    private bool TryGazeRecenter()
    {
        if (Time.time < recenterMessageUntil && transform.forward.y < gazeRecenterPitch)
        {
            if (ui != null) ui.SetHint("View recentered");
            return true;
        }

        bool lookingDown = transform.forward.y < gazeRecenterPitch;

        if (!lookingDown || charging || ActionButton.IsHeld)
        {
            if (gazeRecenterTime > 0f)
            {
                gazeRecenterTime = 0f;
                if (ui != null) ui.SetHint(gazeShield != null ? "Press to pick up shield" : null);
            }

            return false;
        }

        gazeRecenterTime += Time.deltaTime;

        if (ui != null)
        {
            int seconds = Mathf.Max(1, Mathf.CeilToInt(gazeRecenterHold - gazeRecenterTime));
            ui.SetHint("Hold to recenter " + seconds + "s");
        }

        if (gazeRecenterTime < gazeRecenterHold) return false;

        gazeRecenterTime = 0f;
        recenterMessageUntil = Time.time + 1.5f;
        RecenterView();
        if (ui != null) ui.SetHint("View recentered");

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
