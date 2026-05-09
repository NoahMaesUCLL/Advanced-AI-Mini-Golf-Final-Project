using UnityEngine;
using System.Collections;

public class PlayerGoalHandler : MonoBehaviour {
    [SerializeField] private float resetDelay = 1f;

    private PlayerMovement playerMovement;
    private GolfBallState golfBallState;
    private ShotAnalyzer shotAnalyzer;

    private bool isResetting;

    private void Awake() {
        playerMovement = GetComponent<PlayerMovement>();
        golfBallState = GetComponent<GolfBallState>();
        shotAnalyzer = GetComponent<ShotAnalyzer>();
    }

    private void OnEnable() {
        shotAnalyzer.OnShotAnalyzed += HandleShotAnalyzed;
    }

    private void OnDisable() {
        shotAnalyzer.OnShotAnalyzed -= HandleShotAnalyzed;
    }

    private void HandleShotAnalyzed(ShotAnalysisResult result) {
        if (!result.reachedGoal) return;
        if (isResetting) return;

        StartCoroutine(ResetAfterDelay());
    }

    private IEnumerator ResetAfterDelay() {
        isResetting = true;

        yield return new WaitForSeconds(resetDelay);

        playerMovement.ResetMovement(golfBallState.StartPosition, 0f);
        golfBallState.ResetState();

        isResetting = false;
    }
}