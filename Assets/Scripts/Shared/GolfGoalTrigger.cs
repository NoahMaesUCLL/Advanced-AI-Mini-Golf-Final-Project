using UnityEngine;

public class GolfGoalTrigger : MonoBehaviour {
    private void OnTriggerEnter(Collider other) {
        GolfBallState golfBallState = other.GetComponent<GolfBallState>();

        if (golfBallState == null) return;

        Debug.Log("Ball reached the goal: " + golfBallState.name);
        Debug.Log("Total shots taken: " + golfBallState.ShotCount);
        
        golfBallState.MarkGoalReached();
    }
}