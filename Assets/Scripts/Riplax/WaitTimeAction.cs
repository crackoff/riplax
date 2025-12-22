using System.Collections;
using UnityEngine;

namespace Riplax
{
    [CreateAssetMenu(menuName="Riplax/Wait Time Action")]
    public class WaitTimeAction : EnemyAction2D
    {
        public float timeSeconds = 0.3f;
        public bool interruptible;
        
        public override bool CanExecute(EnemyBehaviour2D e) => true;

        public override IEnumerator Execute(EnemyBehaviour2D e)
        {
            e.Speed = Vector2.zero;
            yield return new WaitForSeconds(timeSeconds);
        }

        public override bool InterruptibleByCollision => true;
        public override bool InterruptibleByNotice => interruptible;
        public override float Timeout => timeSeconds;

        public override string ToString() => "Wait time";
    }
}