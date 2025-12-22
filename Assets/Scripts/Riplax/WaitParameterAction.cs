using System.Collections;
using UnityEngine;

namespace Riplax
{
    [CreateAssetMenu(menuName="Riplax/Wait Parameter Action")]
    public class WaitParameterAction : EnemyAction2D
    {
        public string parameterName = "Stamina";
        public float timeoutSec = 15f;
        public bool interruptible;
        
        public bool waitUntilFull = true;
        
        public override bool CanExecute(EnemyBehaviour2D e) => true;

        public override IEnumerator Execute(EnemyBehaviour2D e)
        {
            if (!e.TryGetParamMaxValue(parameterName, out var max)) yield break;
            
            e.Speed = Vector2.zero;
            
            while (e.TryGetParamValue(parameterName, out var cur) && waitUntilFull ? cur < max : cur <= 0)
            {
                yield return null;
            }
        }

        public override bool InterruptibleByCollision => interruptible;
        public override bool InterruptibleByNotice => interruptible;
        public override float Timeout => timeoutSec;

        public override string ToString() => $"Wait parameter: {parameterName}";
    }
}