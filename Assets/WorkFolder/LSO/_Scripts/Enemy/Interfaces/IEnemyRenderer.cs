using Agents;

namespace WorkFolder.LSO._Scripts.Enemy.Interfaces
{
    public interface IEnemyRenderer : IAnimateRenderer, IAnimatorTrigger
    {
        event System.Action OnHeavyCast;
    }
}
