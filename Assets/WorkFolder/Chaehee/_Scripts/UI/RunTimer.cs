using System.Timers;
using UnityEngine;

public sealed class RunTimer : MonoBehaviour
{
     [SerializeField] private TimerUI timerUI;
     
     private const string BestTimeKey = "BestTime";
     private const float DefaultBestTime = -1f;
     
     private float bestTime;
     private float runTime;
     
     private bool isRunning = false;
     private bool isCompleted = false;

     private void Awake()
     {
         bestTime = PlayerPrefs.GetFloat(BestTimeKey, DefaultBestTime);
     }
     
     private void Start()
     {
         if (timerUI == null)
         {
             Debug.LogError("timerUI is null connect please");
             return;
         }
         
         timerUI.RefreshUI(runTime, bestTime);
     }

     private void Update()
     {
         UpdateTimer();
     }
     
     
     public void StartTimer()
     {
         if (isRunning || isCompleted) return;
         isRunning = true;
     }

     private void UpdateTimer()
     {
         if (!isRunning || isCompleted) return;
         
         runTime += Time.unscaledDeltaTime;
         
         timerUI.RefreshUI(runTime, bestTime);
     }

     public void StopTimer()
     {
         if (!isRunning || isCompleted) return;
         
         isRunning = false;
         isCompleted = true;

         if (bestTime < 0f || runTime > bestTime)
         {
             bestTime = runTime;
             
             PlayerPrefs.SetFloat(BestTimeKey, bestTime);
             PlayerPrefs.Save();
         }
         
         timerUI.RefreshUI(runTime, bestTime);
     }

     public void ResetTimer()
     {
         isRunning = false;
         isCompleted = false;
         runTime = 0f;
         
         timerUI.RefreshUI(runTime, bestTime);
     }
     
}
