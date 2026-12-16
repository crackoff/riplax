using System.Collections.Generic;
using Godot;

namespace Riplax
{
    public abstract partial class DecisionSystem : Node
    {
        public abstract ActionChain3D Pick(List<ActionChain3D> items);
    }
}
