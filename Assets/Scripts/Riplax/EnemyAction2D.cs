using System.Collections;
using UnityEngine;

namespace Riplax
{
    /// <summary>
    /// Base interface for enemy action
    /// </summary>
    public abstract class EnemyAction2D : ScriptableObject
    {
        /// <summary>
        /// Checks if the action can be executed in the current context
        /// </summary>
        /// <param name="e">Action context</param>
        /// <returns></returns>
        public abstract bool CanExecute(EnemyBehaviour2D e);

        /// <summary>
        /// Starts action execution
        /// </summary>
        /// <param name="e">Action context</param>
        public abstract IEnumerator Execute(EnemyBehaviour2D e);

        /// <summary>
        /// Called when action is being break
        /// </summary>
        /// <param name="e"></param>
        public virtual void Break(EnemyBehaviour2D e){}
    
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