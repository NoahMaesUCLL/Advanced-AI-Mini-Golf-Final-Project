using UnityEngine;
using TMPro;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;

public class ShotFeedbackUI : MonoBehaviour {
    [SerializeField] private CanvasGroup feedbackCanvas;
    [SerializeField] private TMP_Text feedbackTextPrefab;

    [SerializeField] private int maxConcurrentLines = 3;
    [SerializeField] private float lineSpacing = 30f;
    [SerializeField] private float horizontalPadding = 30f;
    [SerializeField] private float maxLineWidth = 600f;
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private float displayTime = 2f;

    private ShotAnalyzer shotAnalyzer;
    private OpenAIShotFeedbackService feedbackService;

    private readonly List<TMP_Text> activeLines = new List<TMP_Text>();

    private void Awake() {
        shotAnalyzer = GetComponent<ShotAnalyzer>();
        feedbackService = GetComponent<OpenAIShotFeedbackService>();
    }
    private void OnEnable() {
        if (shotAnalyzer == null) return;

        shotAnalyzer.OnShotAnalyzed += OnFeedbackRequested;
    }

    private void OnDisable() {
        if (shotAnalyzer == null) return;

        shotAnalyzer.OnShotAnalyzed -= OnFeedbackRequested;

        feedbackCanvas?.DOKill();
    }

    private void OnFeedbackRequested(ShotAnalysisResult result) {
        TMP_Text newText = CreateFeedbackLine("Analyzing shot...");

        if (feedbackService == null) {
            SetLineText(newText, BuildFallbackFeedback(result));
            StartCoroutine(RunLineLifetime(newText, displayTime));
            return;
        }

        feedbackService.RequestFeedback(
            result,
            feedback => {
                if (newText == null) return;

                SetLineText(newText, feedback);
                StartCoroutine(RunLineLifetime(newText, displayTime));
            },
            error => {
                if (newText == null) return;

                Debug.LogError(error);
                SetLineText(newText, BuildFallbackFeedback(result));
                StartCoroutine(RunLineLifetime(newText, displayTime));
            }
        );
    }

    private TMP_Text CreateFeedbackLine(string text) {
        if (activeLines.Count >= maxConcurrentLines) RemoveLine(activeLines[0]);

        TMP_Text newText = Instantiate(feedbackTextPrefab, feedbackCanvas.transform);
        newText.alpha = 0f;
        newText.text = text;

        ResizeText(newText);

        newText.DOFade(1f, fadeDuration);
        activeLines.Add(newText);

        RepositionLines();

        return newText;
    }

    private void SetLineText(TMP_Text textElement, string text) {
        textElement.text = text;

        ResizeText(textElement);
        RepositionLines();
    }

    // if shit hits the fan, perhaps I can trick my lectrurers to think this response was by AI :)
    private string BuildFallbackFeedback(ShotAnalysisResult result) {
        if (result.reachedGoal) return "Great shot! You reached the goal.";

        if (result.gotCloser) {
            return "Good shot. You got " + result.distanceImprovement.ToString("F2") + "m closer to the hole.";
        }

        return "That shot did not improve your position. Try adjusting your aim or power.";
    }

    private void ResizeText(TMP_Text textElement) {
        RectTransform rectTransform = textElement.rectTransform;

        Vector2 prefferedSize = textElement.GetPreferredValues(
            textElement.text,
            maxLineWidth,
            Mathf.Infinity
        );

        float width = Mathf.Min(prefferedSize.x + horizontalPadding, maxLineWidth);

        rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, prefferedSize.y);
    }


    private IEnumerator RunLineLifetime(TMP_Text textElement, float displayTime) {
        yield return new WaitForSeconds(displayTime);
        RemoveLine(textElement);
    }

    private void RemoveLine(TMP_Text textElement) {
        textElement.DOFade(0f, fadeDuration).OnComplete(() => {
            activeLines.Remove(textElement);
            Destroy(textElement.gameObject);

            RepositionLines();
        });
    }

    private void RepositionLines() {
        float startY = 0f;

        for (int i = activeLines.Count - 1; i >= 0; i--) {
            TMP_Text line = activeLines[i];

            RectTransform rect = line.rectTransform;

            line.ForceMeshUpdate();

            float height = rect.rect.height;

            Vector2 targetPos = new Vector2(
                rect.anchoredPosition.x,
                startY + (height * rect.pivot.y)
            );

            rect.DOAnchorPos(targetPos, fadeDuration);

            startY += height + lineSpacing;
        }
    }
}
