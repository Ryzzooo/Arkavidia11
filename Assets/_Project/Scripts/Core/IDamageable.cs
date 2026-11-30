namespace YokaiBlast.Core
{
    public interface IDamageable
    {
        float CurrentHp { get; }
        float MaxHp { get; }
        bool IsAlive { get; }
        void TakeDamage(float amount);
    }
}
