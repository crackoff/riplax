using System;
using System.Collections.Generic;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class UtilityDecisionSystem : DecisionSystem
    {
        public override float Score(ActionChain3D chain)
        {
            var sensors = Enemy.Sensors;
            var distance = sensors.Distance / Mathf.Max(0.01f, sensors.visionReactionRange);
            var score = chain.score + chain.nearPlayer * (1 - Mathf.Clamp(distance, 0, 1));
            if (sensors.CanSeePlayer()) score += chain.inSight;
            if (!string.IsNullOrEmpty(chain.parameterName) && Enemy.TryGetParamMaxValue(chain.parameterName, out var max) &&
                max > 0 && Enemy.TryGetParamValue(chain.parameterName, out var value))
                score += chain.parameterWeight * value / max;

            return score;
        }

        public override ActionChain3D Pick(List<ActionChain3D> items)
        {
            if (items == null || items.Count == 0) throw new ArgumentException("items empty");

            var best = items[0];
            var score = Score(best);
            for (var i = 1; i < items.Count; i++) {
                var v = Score(items[i]);
                if (v <= score) continue;
                best = items[i];
                score = v;
            }
            return best;
        }
    }
}
