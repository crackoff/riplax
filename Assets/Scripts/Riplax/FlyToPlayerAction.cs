using System;
using System.Collections;
using UnityEngine;

namespace Riplax
{
    [CreateAssetMenu(menuName="Riplax/Fly To Player Action")]
    public class FlyToPlayerAction : EnemyAction2D
    {
        public float flySpeed;
        public string flyAnimation;
        public AudioClip clip;
        public float timeoutSec = 15f;
        public float turnoverTime = 0.5f;
        
        public override bool CanExecute(EnemyBehaviour2D e) => !e.EnemyContext.IsDead();
        
        public override IEnumerator Execute(EnemyBehaviour2D e)
        {
            e.Animator.SetBool(flyAnimation, true);
            if (e.Audio && clip)
            {
                e.Audio.clip = clip;
                e.Audio.Play();
            }
            
            while (!e.Sensors.PlayerInRadius(e.Sensors.attackRange))
            {
                var next = e.FindPathToPosition(e.World.PlayerPosition);
                
                if (Math.Sign(e.World.PlayerPosition.x - e.transform.position.x) != Math.Sign(e.transform.localScale.x))
                {
                    Break(e);
                    yield return e.TurnToWithDelay(e.World.PlayerPosition, turnoverTime);
                    e.Animator.SetBool(flyAnimation, true);
                }
                
                var delta = (next - e.transform.position).normalized;
                e.Speed = new Vector3(flySpeed * delta.x, flySpeed * delta.y);
                yield return null;
            }
            Break(e);
        }

        public override void Break(EnemyBehaviour2D e)
        {
            e.Animator.SetBool(flyAnimation, false);
            if (e.Audio) e.Audio.Stop();
            e.Speed = Vector2.zero;
        }

        public override bool InterruptibleByCollision => false;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => timeoutSec;

        public override string ToString() => "FlyToPlayer";
    }
}