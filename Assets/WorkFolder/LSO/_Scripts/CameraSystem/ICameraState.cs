namespace WorkFolder.LSO._Scripts.CameraSystem
{
    public interface ICameraState
    {
        float VerticalVelocity { get; }
        bool IsStable { get; }
        bool IsFacingRight { get; }
    }
}
