using PlayerBody = WorkFolder.SUH._Scripts.Player.Player;

namespace WorkFolder.LSO._Scripts.Enemy.Interfaces
{
    public interface IPossessionTarget : IPossessable
    {
        PlayerBody Player { get; }

        void Clear();
        void ForceRelease();
    }
}
