
using DevLib.ModuleSystem;
using UnityEngine;

namespace CombatSystem
{
    public class HealthComponent : MonoModule, IHealth
    {
        [field: SerializeField] public float MaxHealth { get; private set; } = 50f;

        public delegate void HealthChange(float before, float current, float max);
        public event HealthChange OnHealthChanged;
        public event System.Action OnDead;

        private bool isAlive;
        
        [field: SerializeField] public bool CanIStateGetDamaged { private get; set; }
        
        public bool IsAlive {
            get
            {
                if (_currentHealth <= 0)
                {
                    isAlive = false;
                } return isAlive;
            }
            private set
            {
                bool before = value;
                if (isAlive != before)
                {
                    if (_currentHealth <= 0)
                    {
                        isAlive = false;
                        return;
                    } isAlive = value;
                    
                }
            }
        } 
        
        [SerializeField] private float _currentHealth;

        public float CurrentHealth
        {
            get => _currentHealth;
            set
            {
                float before = _currentHealth;
                _currentHealth = Mathf.Clamp(value, 0f, MaxHealth);
                if(!Mathf.Approximately(before, _currentHealth))
                    OnHealthChanged?.Invoke(before, _currentHealth, MaxHealth);
            }
        }

        private void Start()
        {
            Revive();
        }


        public void SetMaxHealth(float value) => MaxHealth = value;

        public void Revive()
        {
            CurrentHealth = MaxHealth;
            IsAlive = true;
        }

        public void TakeDamage(float damage)
        {
            if (!CanIStateGetDamaged)
                return;

            if (CurrentHealth <= 0f)
                return;

            CurrentHealth -= damage;
            if(CurrentHealth <= 0)
                OnDead?.Invoke();
        }
    }
}