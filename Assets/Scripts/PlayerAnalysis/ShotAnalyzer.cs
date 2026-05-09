using System;
using UnityEngine;

public class ShotAnalyzer : MonoBehaviour {
    [SerializeField] private bool logShotAnalysis = true;

    private PlayerMovement playerMovement;
    private GolfBallState golfBallState;

    private bool isTrackingShot;

    private Vector3 shotStartPosition;
    private Vector3 shotDirection;
    private Vector3 directionToGoalBeforeShot;

    private float distanceBeforeShot;
    private float shotPower;
    private float shotStartTime;

    private int obstacleHitCount;

    public event Action<ShotAnalysisResult> OnShotAnalyzed;

    private void Awake() {
        playerMovement = GetComponent<PlayerMovement>();
        golfBallState = GetComponent<GolfBallState>();
    }

    private void OnEnable() {
        playerMovement.OnShotTaken += HandleShotTaken;
        playerMovement.OnBallStopped += HandleBallStopped;
        golfBallState.OnGoalReached += HandleGoalReached;
    }

    private void OnDisable() {
        playerMovement.OnShotTaken -= HandleShotTaken;
        playerMovement.OnBallStopped -= HandleBallStopped;
        golfBallState.OnGoalReached -= HandleGoalReached;
    }

    private void HandleShotTaken(Vector3 direction, float power) {
        isTrackingShot = true;

        shotStartPosition = transform.position;
        shotDirection = direction.normalized;
        directionToGoalBeforeShot = golfBallState.DirectionToGoal;

        distanceBeforeShot = golfBallState.DistanceToGoal;
        shotPower = power;
        shotStartTime = Time.time;

        obstacleHitCount = 0;
    }

    private void HandleBallStopped() {
        if (!isTrackingShot) return;

        AnalyzeShot();
        isTrackingShot = false;
    }

    private void HandleGoalReached() {
        if (!isTrackingShot) return;

        AnalyzeShot();
        isTrackingShot = false;
    }

    private void OnCollisionEnter(Collision collision) {
        if (!isTrackingShot) return;
        if (collision.gameObject.CompareTag("Obstacle")) obstacleHitCount++;
    }

    private void AnalyzeShot() {
        float distanceAfterShot = golfBallState.DistanceToGoal;
        float distanceImprovement = distanceBeforeShot - distanceAfterShot;

        ShotAnalysisResult result = new ShotAnalysisResult {
            shotNumber = golfBallState.ShotCount,

            distanceBeforeShot = distanceBeforeShot,
            distanceAfterShot = distanceAfterShot,
            distanceImprovement = distanceImprovement,

            shotPower = shotPower,
            maxShotPower = playerMovement.MaxForce,
            shotPowerPercentage = shotPower / playerMovement.MaxForce,

            shotDirection = shotDirection,
            directionToGoalBeforeShot = directionToGoalBeforeShot,

            aimErrorDegrees = GetSignedAngleXZ(directionToGoalBeforeShot, shotDirection),

            gotCloser = distanceImprovement > 0f,
            reachedGoal = golfBallState.HasReachedGoal,

            obstacleHitCount = obstacleHitCount,
            hitObstacle = obstacleHitCount > 0,

            shotDuration = Time.time - shotStartTime,

            startPosition = shotStartPosition,
            endPosition = transform.position
        };

        if (logShotAnalysis) Debug.Log(JsonUtility.ToJson(result, true));

        OnShotAnalyzed?.Invoke(result);
        Debug.Log(result);
    }

    private float GetSignedAngleXZ(Vector3 fromDirection, Vector3 toDirection) {
        fromDirection.y = 0f;
        toDirection.y = 0f;

        if (fromDirection == Vector3.zero) return 0f;
        if (toDirection == Vector3.zero) return 0f;

        return Vector3.SignedAngle(fromDirection.normalized, toDirection.normalized, Vector3.up);
    }
}