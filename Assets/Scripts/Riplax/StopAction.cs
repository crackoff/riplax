using System.Collections;
using UnityEngine;

namespace Riplax
{
    [CreateAssetMenu(menuName="Riplax/Stop Action")]
    public class StopAction : EnemyAction2D
    {
        public override bool CanExecute(EnemyBehaviour2D e) => true;

        public override IEnumerator Execute(EnemyBehaviour2D e)
        {
            e.Speed = Vector2.zero;
            yield break;
        }

        public override void Break(EnemyBehaviour2D e)
        {
            if (e.Audio) e.Audio.Stop();
        }

        public override bool InterruptibleByCollision => false;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => 0.1f;

        public override string ToString() => "Stop";
    }
}