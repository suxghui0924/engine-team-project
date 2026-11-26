using DevLib.ServiceLocator;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ComboTracker : MonoBehaviour, IComboCounter
{
    [SerializeField] private ComboUI comboUI;
    public int count;
    public float remainingTime;
    [Min(0.01f)] private float duration = 3f;

    private void OnEnable()
    {
        ResetCombo();
        ServiceLocator.Register<IComboCounter>(this);
        Refresh();
    }

    private void OnDisable()
    {
        ServiceLocator.Unregister<IComboCounter>();
        ResetCombo();
    }
    
    public void AddCount()
    {
        count++;
        remainingTime = duration;
        Refresh();
        if (comboUI != null) comboUI.PlayCountFeedback();
    }
    
    public void ResetCombo()
    {
        count = 0;
        remainingTime = 0f;
        
        Refresh();
    }

    private void Update()
    {
        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            AddCount();
        }
        
        if (count == 0) return;
        
        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0)
        {
            ResetCombo();
            return;
        }
        
        Refresh();
    }

    private void Refresh()
    {
        if (comboUI != null) comboUI.RefreshUI(count, remainingTime, duration);
    }
    
}
