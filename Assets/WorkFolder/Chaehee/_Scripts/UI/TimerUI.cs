using TMPro;
using UnityEngine;

public class TimerUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI bestTimeText;

    public void RefreshUI(float runTime, float bestTime)
    {
        timerText.SetText(runTime.ToString("F2"));
        bestTimeText.SetText($"BEST: {(bestTime >= 0f ? bestTime.ToString("F2") : string.Empty)}");
    }
}


