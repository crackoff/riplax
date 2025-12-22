using UnityEngine;

namespace Riplax
{
    /// <summary>
    /// Context for the action. Should be implemented in player script
    /// </summary>
    public interface IPlayerContext2D
    {
        bool IsDead();
        Vector3 GetCenter();
    }
}