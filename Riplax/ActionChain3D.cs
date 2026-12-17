using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class ActionChain3D : Resource
    {
        /// <summary>
        /// Used for aggression and utility scoring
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

        [ExportGroup("Utility")]
        [Export] public float score = 1;
        [Export] public float nearPlayer;
        [Export] public float inSight;
        [Export] public string parameterName;
        [Export] public float parameterWeight;
    }
}
