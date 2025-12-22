namespace Riplax
{
    /// <summary>
    /// All possible triggers for action chains
    /// </summary>
    public enum EnemyActionTrigger
    {
        /// <summary>
        /// Called when enemy has nothing to do.
        /// By default, using for call chain Return Home -> Patrol
        /// </summary>
        NothingToDo,
        
        /// <summary>
        /// Called when enemy noticed player first time by sight.
        /// Enemy can see player when player is in the Sight radius and 
        /// </summary>
        NoticedPlayerSight,
        
        /// <summary>
        /// Called whe enemy noticed player first time by noise
        /// </summary>
        NoticedPlayerNoise,
        
        /// <summary>
        /// Called when enemy already notices that player is near
        /// </summary>
        PlayerIsStillNear,
        
        /// <summary>
        /// Called when player has gone
        /// </summary>
        PlayerHasGone,
        
        /// <summary>
        /// Called when enemy got damaged by player
        /// </summary>
        TookDamage,
        
        /// <summary>
        /// Called when player jumped to the top of the enemy
        /// </summary>
        PlayerOnTop,
        
        /// <summary>
        /// Called when player collides, except it's on top
        /// </summary>
        PlayerCollision,
        
        /// <summary>
        /// Called when enemy collides with another enemy
        /// </summary>
        EnemyCollision,
        
        /// <summary>
        /// Called when enemy is exhausted
        /// </summary>
        Exhausted,
    }
}