using System.Collections;
using Godot;

namespace Riplax
{
    /// <summary>
    /// Base interface for enemy action
    /// </summary>
    public abstract partial class EnemyAction3D : Resource
    {
        /// <summary>
        /// Checks if the action can be executed in the current context
        /// </summary>
        /// <param name="e">Action context</param>
        /// <returns></returns>
        public abstract bool CanExecute(EnemyBehaviour3D e);

        /// <summary>
        /// Starts action execution
        /// </summary>
        /// <param name="e">Action context</param>
        public abstract IEnumerator Execute(EnemyBehaviour3D e);

        /// <summary>
        /// Called when action is being break
        /// </summary>
        /// <param name="e"></param>
        public virtual void Break(EnemyBehaviour3D e){}

        /// <summary>
        /// Can action be interrupted by player's actions like hit or collision
        /// </summary>
        public abstract bool InterruptibleByCollision { get; }

        /// <summary>
        /// Can action be interrupted by notice - sight or hear
        /// </summary>
        public abstract bool InterruptibleByNotice { get; }

        /// <summary>
        /// Action timeout in seconds
        /// </summary>
        public abstract float Timeout { get; }
    }
}
