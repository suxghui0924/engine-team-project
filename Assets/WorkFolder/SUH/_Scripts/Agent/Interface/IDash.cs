namespace WorkFolder.SUH._Scripts.Agent.Interface
{
    public interface IDash
    {
        bool IsDashing { get; }
        bool CanAirDash { get; }

        void SetDash(float direction);
        void Tick(bool isGrounded);
        void RestoreDash();
        void CancelDash();
    }
}
