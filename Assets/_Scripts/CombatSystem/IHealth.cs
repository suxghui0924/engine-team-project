namespace CombatSystem
{
    public interface IHealth
    {
        event HealthComponent.HealthChange OnHealthChanged;
        event System.Action OnDead;

        float MaxHealth { get; }
        float CurrentHealth { get; set; }
        bool IsAlive { get; }
        bool CanIStateGetDamaged { set; }

        void SetMaxHealth(float value);
        void Revive();
        void TakeDamage(float damage);
    }
}
