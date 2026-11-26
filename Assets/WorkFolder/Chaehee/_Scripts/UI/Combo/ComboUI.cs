using DG.Tweening;
using TMPro;
using UnityEngine;

public sealed class ComboUI : MonoBehaviour
{
    [SerializeField] private Transform comboTrackBar;
    [SerializeField] private TextMeshProUGUI comboText;
    private Sequence feedback;
    private Vector3 baseTextScale;
    private Quaternion baseTextRotation;
    private bool isInitialized = false;

    private void Start()
    {
        InitializePose();
    }

    private void InitializePose()
    {
        if (isInitialized) return;
        
        baseTextScale = comboText.transform.localScale;
        baseTextRotation = comboText.transform.localRotation;
        
        isInitialized = true;
    }

    public void RefreshUI(int comboCount, float remainingTime, float comboDuration)
    {
        Vector3 scale = comboTrackBar.localScale;

        if (comboCount > 0 && comboDuration > 0f)
            scale.x = Mathf.Clamp01(remainingTime / comboDuration);
        else
            scale.x = 0f;
        
        comboTrackBar.localScale = scale;
        comboText.SetText(comboCount > 0 ? $"{comboCount}X COMBO" : string.Empty);

        if (comboCount == 0) 
            RestoreText();
    }

    public void PlayCountFeedback()
    {
        InitializePose();
        RestoreText();
        Transform text = comboText.transform;
        
        //도트윈
        feedback = DOTween.Sequence();
        feedback.Append(text.DOScale(baseTextScale * 1.3f, .09f).SetEase(Ease.OutQuad));
        feedback.Join(text.DOLocalRotateQuaternion(baseTextRotation * Quaternion.Euler(0, 0, 25), .09f));
        feedback.Append(text.DOScale(baseTextScale, .17f).SetEase(Ease.OutBack));
        feedback.Join(text.DOLocalRotateQuaternion(baseTextRotation, .17f));
    }

    private void RestoreText()
    {
        feedback?.Kill();
        feedback = null;
        
        comboText.transform.localScale = baseTextScale;
        comboText.transform.localRotation = baseTextRotation;
    }

    private void OnDisable() => RestoreText();
    private void OnDestroy() => feedback?.Kill(); //실행 중이었던 도트윈 강제 종료
}
