using System.Collections.Generic;
using UnityEngine;

namespace Riplax
{
    [CreateAssetMenu(menuName="Riplax/Action Chain 2D")]
    public class ActionChain2D : ScriptableObject
    {
        /// <summary>
        /// For decision-making system, not in use for now
        /// </summary>
        public EnemyActionNature nature;
        
        /// <summary>
        /// Trigger of action
        /// </summary>
        public EnemyActionTrigger trigger;
        
        /// <summary>
        /// Probability of the action inside selected trigger
        /// </summary>
        public float probability;
        
        /// <summary>
        /// Chain of actions to execute
        /// </summary>
        public List<EnemyAction2D> actions;
    }
}