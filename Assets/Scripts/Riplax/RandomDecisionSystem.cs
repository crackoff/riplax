using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Riplax
{
    public class RandomDecisionSystem : DecisionSystem
    {
        public override ActionChain2D Pick(List<ActionChain2D> items) 
        {
            if (items == null || items.Count == 0) throw new ArgumentException("items empty");
            if (items.Count == 1) return items[0];

            var total = 0f;
            for (var i = 0; i < items.Count; i++)
                total += Mathf.Max(0f, items[i].probability);

            if (total <= 0f) return items[Random.Range(0, items.Count)];

            var r = Random.value * total;
            var cum = 0f;
            for (var i = 0; i < items.Count; i++) {
                cum += Mathf.Max(0f, items[i].probability);
                if (r < cum) return items[i];
            }
            return items[^1];
        }
    }
}