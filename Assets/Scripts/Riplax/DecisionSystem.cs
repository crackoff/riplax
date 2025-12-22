using System.Collections.Generic;
using UnityEngine;

namespace Riplax
{
    public abstract class DecisionSystem : MonoBehaviour
    {
        public abstract ActionChain2D Pick(List<ActionChain2D> items);
    }
}