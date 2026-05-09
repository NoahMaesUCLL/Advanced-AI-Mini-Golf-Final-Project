using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

public class GolfAgent : Agent {
    [Header("References")]
    private PlayerMovement playerMovement;
    private GolfBallState golfBallState;

    [Header("UI")]
    [SerializeField] private TrainingStatsUI trainingStatsUI;

    [Header("Episode Settings")]
    [SerializeField] private int maxShots = 8;
    [SerializeField] private float maxEpisodeTime = 30f;

    [Header("Observation Settings")]
    [SerializeField] private float maxCourseDistance = 30f;
    [SerializeField] private float maxVelocityForObservation = 20f;

    [Header("Reward Settings")]
    [SerializeField] private float goalReward = 1f;
    [SerializeField] private float shotPenalty = -0.15f;
    [SerializeField] private float failedShotPenalty = -0.05f;
    [SerializeField] private float collisionPenalty = -0.5f;
    [SerializeField] private float noImprovementPenalty = -0.1f;
    [SerializeField] private float distanceRewardMultiplier = 0.1f;
    [SerializeField] private float timeoutPenalty = -1f;
    [SerializeField] private float maxShotsPenalty = -0.5f;

    private float maxShotPower;
    private float episodeStartTime;
    private float distanceBeforeShot;
    private float bestDistance;

    private bool waitingForShotToEnd;
    private bool decisionRequested;
    private bool episodeFinished;

    public override void Initialize() {
        playerMovement = GetComponent<PlayerMovement>();
        golfBallState = GetComponent<GolfBallState>();

        maxShotPower = playerMovement.MaxForce;
    }

    public override void OnEpisodeBegin() {
        float randomYaw = Random.Range(-180f, 180f);

        playerMovement.ResetMovement(golfBallState.StartPosition, randomYaw);
        golfBallState.ResetState();

        episodeStartTime = Time.time;
        distanceBeforeShot = golfBallState.DistanceToGoal;
        bestDistance = golfBallState.DistanceToGoal;

        waitingForShotToEnd = false;
        decisionRequested = false;
        episodeFinished = false;
        trainingStatsUI?.RegisterRunStarted();
    }

    private void FinishEpisode(bool reachedGoal, float reward) {
        if (episodeFinished) return;
        episodeFinished = true;

        if (reachedGoal) {
            float shotEfficiency = 1f - Mathf.Clamp01((float)golfBallState.ShotCount / maxShots);
            AddReward(goalReward + shotEfficiency);
        } else {
            AddReward(reward);
        }

        trainingStatsUI?.RegisterRunFinished(reachedGoal);

        EndEpisode();
    }

    public override void CollectObservations(VectorSensor sensor) {
        Vector3 directionToGoal = golfBallState.DirectionToGoal;
        Vector3 horizontalVelocity = golfBallState.HorizontalVelocity;
        Vector3 relativePosition = transform.position - golfBallState.StartPosition;

        sensor.AddObservation(directionToGoal.x);
        sensor.AddObservation(directionToGoal.z);

        sensor.AddObservation(Mathf.Clamp01(golfBallState.DistanceToGoal / maxCourseDistance));

        sensor.AddObservation(Mathf.Clamp(relativePosition.x / maxCourseDistance, -1f, 1f));
        sensor.AddObservation(Mathf.Clamp(relativePosition.z / maxCourseDistance, -1f, 1f));

        sensor.AddObservation(Mathf.Clamp(horizontalVelocity.x / maxVelocityForObservation, -1f, 1f));
        sensor.AddObservation(Mathf.Clamp(horizontalVelocity.z / maxVelocityForObservation, -1f, 1f));

        sensor.AddObservation(golfBallState.LastShotDirection.x);
        sensor.AddObservation(golfBallState.LastShotDirection.z);

        sensor.AddObservation(Mathf.Clamp01(golfBallState.LastShotPower / maxShotPower));
        sensor.AddObservation(Mathf.Clamp01((float)golfBallState.ShotCount / maxShots));
        sensor.AddObservation(playerMovement.IsStationary);
    }

    public override void OnActionReceived(ActionBuffers actions) {
        if (!playerMovement.IsStationary) {
            AddReward(failedShotPenalty);
            decisionRequested = false;
            return;
        }

        float yawAction = Mathf.Clamp(actions.ContinuousActions[0], -1f, 1f);
        float powerAction = Mathf.Clamp(actions.ContinuousActions[1], -1f, 1f);

        float goalYaw = GetYawFromDirection(golfBallState.DirectionToGoal);
        float yawOffset = yawAction * 90f;
        float yaw = goalYaw + yawOffset;

        float power01 = Mathf.InverseLerp(-1f, 1f, powerAction);
        float power = Mathf.Lerp(1f, maxShotPower, power01);

        distanceBeforeShot = golfBallState.DistanceToGoal;

        bool didShoot = playerMovement.TryShootWithPower(yaw, power);

        decisionRequested = false;

        if (!didShoot) {
            AddReward(failedShotPenalty);
            return;
        }

        AddReward(shotPenalty);

        waitingForShotToEnd = true;
    }
    
    private float GetYawFromDirection(Vector3 direction) {
        if (direction == Vector3.zero) return 0f;

        return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
    }

    public override void Heuristic(in ActionBuffers actionsOut) {
        ActionSegment<float> continuousActions = actionsOut.ContinuousActions;

        continuousActions[0] = Random.Range(-1f, 1f);
        continuousActions[1] = Random.Range(-1f, 1f);
    }

    private void FixedUpdate() {
        if (golfBallState.HasReachedGoal) {
            FinishEpisode(true, goalReward);
            return;
        }

        if (Time.time - episodeStartTime >= maxEpisodeTime) {
            FinishEpisode(false, timeoutPenalty);
            return;
        }

        if (waitingForShotToEnd && playerMovement.IsStationary) {
            RewardShotResult();
            waitingForShotToEnd = false;
        }

        if (golfBallState.ShotCount >= maxShots && playerMovement.IsStationary) {
            FinishEpisode(false, maxShotsPenalty);
            return;
        }

        if (!playerMovement.IsStationary) return;
        if (waitingForShotToEnd) return;
        if (decisionRequested) return;

        decisionRequested = true;
        RequestDecision();
    }

    private void OnCollisionEnter(Collision collision) {
        if (collision.gameObject.CompareTag("Obstacle")) AddReward(collisionPenalty);
    }

    private void RewardShotResult() {
        float currentDistance = golfBallState.DistanceToGoal;
        float improvement = distanceBeforeShot - currentDistance;
        float normalizedImprovement = improvement / maxCourseDistance;

        float distanceReward = Mathf.Clamp(normalizedImprovement * distanceRewardMultiplier, -0.5f, 0.5f);

        AddReward(distanceReward);

        if (currentDistance < bestDistance) {
            bestDistance = currentDistance;
            return;
        }

        AddReward(noImprovementPenalty);
    }
}