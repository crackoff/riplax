using System.Collections.Generic;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public abstract partial class DecisionSystem : Node
    {
        public EnemyBehaviour3D Enemy { get; internal set; }

        public virtual float Score(ActionChain3D chain) => Mathf.Max(0, chain.probability);

        public abstract ActionChain3D Pick(List<ActionChain3D> items);
    }
}
