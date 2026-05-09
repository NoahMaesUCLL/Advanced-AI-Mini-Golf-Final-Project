using System;
using UnityEngine;

public class GolfBallState : MonoBehaviour {
    private GolfGoalTrigger goal;
    private Rigidbody rigidBody;

    public event Action OnGoalReached;
    public int ShotCount { get; private set; }
    public Vector3 StartPosition { get; private set; }
    public Vector3 LastShotDirection { get; private set; }
    public float LastShotPower { get; private set; }
    public bool HasReachedGoal { get; private set; }

    public float DistanceToGoal {
        get {
            if (goal == null) return 0f;

            Vector3 ballPosition = transform.position;
            Vector3 goalPosition = goal.transform.position;

            ballPosition.y = 0f;
            goalPosition.y = 0f;

            return Vector3.Distance(ballPosition, goalPosition);
        }
    }

    public Vector3 DirectionToGoal {
        get {
            if (goal == null) return Vector3.zero;

            Vector3 direction = goal.transform.position - transform.position;
            direction.y = 0f;

            if (direction == Vector3.zero) return Vector3.zero;

            return direction.normalized;
        }
    }

    public Vector3 CurrentVelocity {
        get {
            if (rigidBody == null) return Vector3.zero;

            return rigidBody.linearVelocity;
        }
    }

    public Vector3 HorizontalVelocity {
        get {
            if (rigidBody == null) return Vector3.zero;

            Vector3 velocity = rigidBody.linearVelocity;
            velocity.y = 0f;

            return velocity;
        }
    }

    public void Initialize(GolfGoalTrigger goalTrigger) {
        goal = goalTrigger;
        ResetState();
    }

    public void ResetState() {
        ShotCount = 0;
        LastShotDirection = Vector3.zero;
        LastShotPower = 0f;
        HasReachedGoal = false;
    }

    public void RegisterShot(Vector3 direction, float power) {
        ShotCount++;
        LastShotDirection = direction.normalized;
        LastShotPower = power;
    }

    public void MarkGoalReached() {
        HasReachedGoal = true;
        OnGoalReached?.Invoke();
    }

    private void Awake() {
        rigidBody = GetComponent<Rigidbody>();
        goal = FindFirstObjectByType<GolfGoalTrigger>();
        StartPosition = transform.position;
    }
}