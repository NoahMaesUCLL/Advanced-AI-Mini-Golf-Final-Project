using TMPro;
using UnityEngine;

public class TrainingStatsUI : MonoBehaviour {
    [SerializeField] private TMP_Text runsStartedText;
    [SerializeField] private TMP_Text runsFinishedText;
    [SerializeField] private TMP_Text goalsReachedText;
    [SerializeField] private TMP_Text successRateText;

    private int runsStarted;
    private int runsFinished;
    private int goalsReached;

    private void Start() {
        UpdateUI();
    }

    public void RegisterRunStarted() {
        runsStarted++;
        UpdateUI();
    }

    public void RegisterRunFinished(bool reachedGoal) {
        runsFinished++;

        if (reachedGoal) goalsReached++;

        UpdateUI();
    }

    private void UpdateUI() {
        float successRate = runsFinished > 0 ? (float)goalsReached / runsFinished * 100f : 0f;

        if (runsStartedText != null) runsStartedText.text = "Runs Started: " + runsStarted;
        if (runsFinishedText != null) runsFinishedText.text = "Runs Finished: " + runsFinished;
        if (goalsReachedText != null) goalsReachedText.text = "Goals: " + goalsReached;
        if (successRateText != null) successRateText.text = "Success Rate: " + successRate.ToString("F1") + "%";
    }
}