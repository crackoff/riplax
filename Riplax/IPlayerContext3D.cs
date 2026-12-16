using Godot;

namespace Riplax
{
    /// <summary>
    /// Context for the action. Should be implemented in player script
    /// </summary>
    public interface IPlayerContext3D
    {
        bool IsDead();
        Vector3 GetCenter();
    }
}
