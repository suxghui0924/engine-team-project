namespace Agents
{
    public interface IAnimatorTrigger
    {
        event System.Action OnAnimationEnd;
        event System.Action OnDamageCast;
        event System.Action OnFootstep;
    }
}