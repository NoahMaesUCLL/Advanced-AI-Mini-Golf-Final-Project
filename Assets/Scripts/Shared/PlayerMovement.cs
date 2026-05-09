using UnityEngine;
using DG.Tweening;
using System;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private GameObject pointer;

    [Header("Shot Settings")]
    [SerializeField] private float forceChargeSpeed = 20f;
    [SerializeField] private float maxForce = 10f;

    public float MaxForce {
        get {
            return maxForce;
        }
    }

    [Header("Aim Settings")]
    [SerializeField] private float orientationSpeed = 120f;

    [Header("Stationary Settings")]
    [SerializeField] private float stationaryCooldown = 1f;
    [SerializeField] private float stopVelocityThreshold = 0.5f;
    [SerializeField] private float finalVelocityThreshold = 0.08f;
    [SerializeField] private float finalAngularThreshold = 0.08f;
    [SerializeField] private float verticalVelocityThreshold = 0.1f;
    [SerializeField] private float stopTweenDuration = 0.5f;
    [SerializeField] private float groundedGraceTime = 0.1f;

    // Components
    private PlayerInput playerInput;
    private Rigidbody rigidBody;
    private GolfBallState golfBallState;

    // States
    private bool isStationary = true;

    public bool IsStationary {
        get {
            return isStationary;
        }
    }

    // Movement variables
    private float force;
    private float aimYaw;

    // Shooting / stopping variables
    private float lastShootTime = -1f;
    private float lastGroundedTime = -1f;

    private Tween stopVelocityTween;
    private Tween stopRotationTween;
    private bool isStopping;

    public event Action<Vector3, float> OnShotTaken;
    public event Action OnBallStopped;

    private void Awake() {
        rigidBody = GetComponent<Rigidbody>();
        playerInput = GetComponent<PlayerInput>();
        golfBallState = GetComponent<GolfBallState>();
    }

    private void OnEnable() {
        if (playerInput == null) return;

        playerInput.OnShootReleased += TryShoot;
    }

    private void OnDisable() {
        if (playerInput == null) return;
        
        playerInput.OnShootReleased -= TryShoot;
    }

    private void Update() {
        ConditionalMovement();
    }

    private void LateUpdate() {
        UpdatePointerTransform();
        DecideStationary();
    }

    private void UpdatePointerTransform() {
        if (pointer == null) return;

        Vector3 pointerPosition = rigidBody.position;
        pointerPosition.y = transform.position.y;

        pointer.transform.position = pointerPosition;
        pointer.transform.rotation = Quaternion.Euler(0f, aimYaw, 0f);
    }

    private void DecideStationary() {
        if (isStationary) return;

        if (Time.time - lastShootTime < stationaryCooldown) return;

        if (isStopping) return;

        if (!IsGrounded()) return;

        Vector3 horizontalVelocity = new Vector3(
            rigidBody.linearVelocity.x,
            0f,
            rigidBody.linearVelocity.z
        );

        if (horizontalVelocity.magnitude > stopVelocityThreshold) return;

        if (Mathf.Abs(rigidBody.linearVelocity.y) > verticalVelocityThreshold) return;

        StartStoppingTween();
    }

    private void StartStoppingTween() {
        isStopping = true;

        stopVelocityTween?.Kill();
        stopRotationTween?.Kill();

        stopVelocityTween = DOTween.To(
            () => new Vector3(rigidBody.linearVelocity.x, 0f, rigidBody.linearVelocity.z),
            v => rigidBody.linearVelocity = new Vector3(v.x, rigidBody.linearVelocity.y, v.z),
            Vector3.zero,
            stopTweenDuration
        ).SetEase(Ease.Linear);

        stopRotationTween = DOTween.To(
            () => rigidBody.angularVelocity,
            v => rigidBody.angularVelocity = v,
            Vector3.zero,
            stopTweenDuration
        )
        .SetEase(Ease.Linear)
        .OnComplete(() => {
            isStopping = false;

            if (!CanBecomeStationary()) return;

            rigidBody.linearVelocity = Vector3.zero;
            rigidBody.angularVelocity = Vector3.zero;

            isStationary = true;
            OnBallStopped?.Invoke();
        });
    }

    private bool CanBecomeStationary() {
        if (!IsGrounded()) return false;

        if (Mathf.Abs(rigidBody.linearVelocity.y) > verticalVelocityThreshold) return false;

        Vector3 horizontalVelocity = new Vector3(
            rigidBody.linearVelocity.x,
            0f,
            rigidBody.linearVelocity.z
        );

        if (horizontalVelocity.magnitude > finalVelocityThreshold) return false;
        if (rigidBody.angularVelocity.magnitude > finalAngularThreshold) return false;

        return true;
    }
    private bool IsGrounded() {
        return Time.time - lastGroundedTime <= groundedGraceTime;
    }

    private void OnCollisionStay(Collision collision) {
        foreach (ContactPoint contact in collision.contacts) {
            if (contact.normal.y > 0.5f) {
                lastGroundedTime = Time.time;
                return;
            }
        }
    }

    private void ConditionalMovement() {
        if (!isStationary) return;

        HandleOrientation();
        AdjustForce();
    }

    private Vector3 GetAimDirection() {
        Vector3 direction = Quaternion.Euler(0f, aimYaw, 0f) * Vector3.forward;
        direction.y = 0f;
        return direction.normalized;
    }

    private void HandleOrientation() {
        float orientationInput = playerInput.GetOrientation();

        aimYaw += orientationInput * orientationSpeed * Time.deltaTime;
    }

    private void AdjustForce() {
        if (!playerInput.IsShootHeld()) return;

        force += forceChargeSpeed * Time.deltaTime;
        force = Mathf.Clamp(force, 0f, maxForce);
    }


    private void TryShoot() {
        if (!isStationary) return;

        if (force <= 0f) return;

        Shoot(GetAimDirection());
    }

    public bool TryShootWithPower(float yaw, float power) {
        if (!isStationary) return false;

        aimYaw = yaw;
        force = Mathf.Clamp(power, 0f, maxForce);

        if (force <= 0f) return false;

        Shoot(GetAimDirection());

        return true;
    }

    private void Shoot(Vector3 direction) {
        isStationary = false;
        isStopping = false;

        stopVelocityTween?.Kill();
        stopRotationTween?.Kill();

        golfBallState.RegisterShot(direction, force);
        OnShotTaken?.Invoke(direction, force);

        rigidBody.AddForce(direction * force, ForceMode.Impulse);

        force = 0f;
        lastShootTime = Time.time;
    }

    public void ResetMovement(Vector3 position, float yaw = 0f) {
        stopVelocityTween?.Kill();
        stopRotationTween?.Kill();

        transform.position = position;
        transform.rotation = Quaternion.identity;

        rigidBody.linearVelocity = Vector3.zero;
        rigidBody.angularVelocity = Vector3.zero;

        force = 0f;
        aimYaw = yaw;
        isStationary = true;
        isStopping = false;
        lastShootTime = -1f;
        lastGroundedTime = Time.time;
    }

    private void OnDestroy() {
        stopVelocityTween?.Kill();
        stopRotationTween?.Kill();
    }
}