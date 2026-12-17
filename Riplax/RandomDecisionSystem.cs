using System;
using System.Collections.Generic;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class RandomDecisionSystem : DecisionSystem
    {
        public override ActionChain3D Pick(List<ActionChain3D> items)
        {
            if (items == null || items.Count == 0) throw new ArgumentException("items empty");
            if (items.Count == 1) return items[0];

            var random = Enemy?.Random ?? Random.Shared;
            var total = 0f;
            for (var i = 0; i < items.Count; i++)
                total += Score(items[i]);

            if (total <= 0f) return items[random.Next(items.Count)];

            var r = random.NextSingle() * total;
            var cum = 0f;
            for (var i = 0; i < items.Count; i++) {
                cum += Score(items[i]);
                if (r < cum) return items[i];
            }
            return items[^1];
        }
    }
}
