using System;
using UnityEngine;

[Serializable]
public class ShotAnalysisResult {
    public int shotNumber;

    public float distanceBeforeShot;
    public float distanceAfterShot;
    public float distanceImprovement;

    public float shotPower;
    public float maxShotPower;
    public float shotPowerPercentage;

    public Vector3 shotDirection;
    public Vector3 directionToGoalBeforeShot;

    public float aimErrorDegrees;

    public bool gotCloser;
    public bool reachedGoal;

    public int obstacleHitCount;
    public bool hitObstacle;

    public float shotDuration;

    public Vector3 startPosition;
    public Vector3 endPosition;
}