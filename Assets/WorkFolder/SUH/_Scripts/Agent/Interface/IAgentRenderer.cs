namespace WorkFolder.SUH._Scripts.Agent.Interface
{
    public interface IAgentRenderer
    {
        bool IsFacingRight { get; }

        void Flip(float direction);
    }
}
