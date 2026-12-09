using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerRunner : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private Transform enemy;
    [SerializeField] private float minGap = 15f;
    [SerializeField] private float speedChangeRate = 2.5f;

    [Header("Infinite track")]
    [SerializeField] private float trackStartZ = 0f;
    [SerializeField] private float wrapAtZ = 550f;

    [Header("Steering")]
    [SerializeField] private float strafeSpeed = 4f;
    [SerializeField] private float maxStrafeX = 4.5f;
    [SerializeField] private float stickDeadZone = 0.15f;

    private float speedFactor = 1f;
    private float targetSpeedFactor = 1f;

    public void SetSpeedFactor(float factor) { targetSpeedFactor = Mathf.Clamp01(factor); }

    private void Start()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            ActionButton.Reserve(keyboard.aKey);
            ActionButton.Reserve(keyboard.dKey);
        }
    }

    private void Update()
    {
        if (GameManager.Instance.IsOver) return;

        speedFactor = Mathf.MoveTowards(speedFactor, targetSpeedFactor, speedChangeRate * Time.deltaTime);

        float steer = ReadSteer();

        Vector3 position = transform.position;

        position.x = Mathf.Clamp(position.x + steer * strafeSpeed * Time.deltaTime,
                                 -maxStrafeX, maxStrafeX);

        if (enemy == null || enemy.position.z - position.z >= minGap)
        {
            position += Vector3.forward * speed * speedFactor * Time.deltaTime;
        }

        if (position.z > wrapAtZ)
        {
            float shift = position.z - trackStartZ;
            position.z = trackStartZ;

            if (enemy != null)
            {
                Vector3 ePos = enemy.position;
                ePos.z -= shift;
                enemy.position = ePos;
            }
        }

        transform.position = position;
    }

    private float ReadSteer()
    {
        float stick = ApplyDeadZone(ReadStickX());
        return Mathf.Clamp(stick + ReadKeyboardSteer(), -1f, 1f);
    }

    private static float ReadStickX()
    {
        float fromGamepad = Gamepad.current != null
            ? Gamepad.current.leftStick.ReadValue().x
            : 0f;

        float fromJoystick = Joystick.current != null
            ? Joystick.current.stick.ReadValue().x
            : 0f;

        return Mathf.Abs(fromGamepad) >= Mathf.Abs(fromJoystick) ? fromGamepad : fromJoystick;
    }

    private static float ReadKeyboardSteer()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return 0f;

        float steer = 0f;
        if (keyboard.dKey.isPressed) steer += 1f;
        if (keyboard.aKey.isPressed) steer -= 1f;
        return steer;
    }

    private float ApplyDeadZone(float value)
    {
        float magnitude = Mathf.Abs(value);
        if (magnitude <= stickDeadZone) return 0f;

        return Mathf.Sign(value) * Mathf.InverseLerp(stickDeadZone, 1f, magnitude);
    }
}
