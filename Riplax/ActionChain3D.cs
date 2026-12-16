using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class ActionChain3D : Resource
    {
        /// <summary>
        /// For decision-making system, not in use for now
        /// </summary>
        [Export] public EnemyActionNature nature;

        /// <summary>
        /// Trigger of action
        /// </summary>
        [Export] public EnemyActionTrigger trigger;

        /// <summary>
        /// Probability of the action inside selected trigger
        /// </summary>
        [Export] public float probability;

        /// <summary>
        /// Chain of actions to execute
        /// </summary>
        [Export] public EnemyAction3D[] actions = [];
    }
}
