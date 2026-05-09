using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class OpenAIShotFeedbackService : MonoBehaviour {
    [Header("OpenAI Settings")]
    [SerializeField] private string apiKey = "API_KEY";
    [SerializeField] private string model = "gpt-4.1-mini";

    [Header("Feedback Settings")]
    [SerializeField] private int maxOutputTokens = 120;

    private const string endpoint = "https://api.openai.com/v1/responses";

    public void RequestFeedback(ShotAnalysisResult result, Action<string> onSuccess, Action<string> onError) {
        StartCoroutine(RequestFeedbackRoutine(result, onSuccess, onError));
    }

    private IEnumerator RequestFeedbackRoutine(ShotAnalysisResult result, Action<string> onSuccess, Action<string> onError) {
        OpenAIResponsesRequest requestBody = new OpenAIResponsesRequest {
            model = model,
            instructions = BuildInstructions(),
            input = BuildPrompt(result),
            max_output_tokens = maxOutputTokens
        };

        string jsonBody = JsonUtility.ToJson(requestBody);

        using UnityWebRequest request = new UnityWebRequest(endpoint, "POST");

        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", "Bearer " + apiKey);

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success) {
            onError?.Invoke("OpenAI request failed: " + request.error + "\n" + request.downloadHandler.text);
            yield break;
        }

        string responseJson = request.downloadHandler.text;
        string feedback = ExtractFeedbackText(responseJson);

        if (string.IsNullOrWhiteSpace(feedback)) {
            onError?.Invoke("OpenAI returned an empty response.");
            yield break;
        }

        onSuccess?.Invoke(feedback);
    }

    private string BuildInstructions() {
        return
            "You are a friendly mini golf coach. " +
            "Give short, useful feedback about the player's shot. " +
            "If reachedGoal is true, the player successfully made the ball into the goal. " +
            "If reachedGoal is true, your first sentence MUST clearly say that they made it into the goal. " +
            "If reachedGoal is true, do not suggest aiming differently, using different power, or trying again next time. " +
            "For goal shots, only celebrate the success and briefly mention what went well. " +
            "Use simple language. " +
            "Keep the response to 2 short sentences maximum.";
    }

    private string BuildPrompt(ShotAnalysisResult result) {
        return
            "Analyze this mini golf shot:\n" +
            "Shot number: " + result.shotNumber + "\n" +
            "Distance before shot: " + result.distanceBeforeShot.ToString("F2") + " meters\n" +
            "Distance after shot: " + result.distanceAfterShot.ToString("F2") + " meters\n" +
            "Distance improvement: " + result.distanceImprovement.ToString("F2") + " meters\n" +
            "Shot power: " + (result.shotPowerPercentage * 100f).ToString("F0") + "%\n" +
            "Aim error: " + result.aimErrorDegrees.ToString("F1") + " degrees\n" +
            "Got closer: " + result.gotCloser + "\n" +
            "Hit obstacle: " + result.hitObstacle + "\n" +
            "Obstacle hit count: " + result.obstacleHitCount + "\n" +
            "Reached goal: " + result.reachedGoal + "\n\n" +
            "Give feedback on aim, power, and what the player should try next.";
    }

    private string ExtractFeedbackText(string responseJson) {
        OpenAIResponsesResponse response = JsonUtility.FromJson<OpenAIResponsesResponse>(responseJson);

        if (response == null || response.output == null) return "";

        for (int i = 0; i < response.output.Length; i++) {
            if (response.output[i].content == null) continue;

            for (int j = 0; j < response.output[i].content.Length; j++) {
                if (!string.IsNullOrEmpty(response.output[i].content[j].text)) {
                    return response.output[i].content[j].text.Trim();
                }
            }
        }

        return "";
    }

    [Serializable]
    private class OpenAIResponsesRequest {
        public string model;
        public string instructions;
        public string input;
        public int max_output_tokens;
    }

    [Serializable]
    private class OpenAIResponsesResponse {
        public OpenAIResponseOutput[] output;
    }

    [Serializable]
    private class OpenAIResponseOutput {
        public OpenAIResponseContent[] content;
    }

    [Serializable]
    private class OpenAIResponseContent {
        public string type;
        public string text;
    }
}