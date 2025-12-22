using System;
using System.Collections;
using UnityEngine;

namespace Riplax
{
    [CreateAssetMenu(menuName="Riplax/Run To Player Action")]
    public class RunToPlayerAction : EnemyAction2D
    {
        public AudioClip clip;
        public float runSpeed;
        public string runAnimation = "run";
        public float turnoverTime = 0.3f;
        public float timeoutSec = 15f;
        
        public override bool CanExecute(EnemyBehaviour2D e) => e.EnemyContext.CanAttack() && !e.EnemyContext.IsDead();

        public override IEnumerator Execute(EnemyBehaviour2D e)
        {
            e.Animator.SetBool(runAnimation, true);
            if (e.Audio && clip)
            {
                e.Audio.clip = clip;
                e.Audio.Play();
            }
            
            while (!e.Sensors.PlayerInRadius(e.Sensors.attackRange))
            {
                var next = e.World.PlayerPosition;
                var pathFound = false;
                var path = e.FindPathToPosition(e.World.PlayerPosition);

                if (Vector3.Distance(next, path) > 0.1f)
                {
                    next = path;
                    pathFound = true;
                }
                
                if (Math.Sign(e.World.PlayerPosition.x - e.transform.position.x) != Math.Sign(e.transform.localScale.x))
                {
                    Break(e);
                    yield return e.TurnToWithDelay(e.World.PlayerPosition, turnoverTime);
                    e.Animator.SetBool(runAnimation, true);
                }
                
                if (pathFound && next.y - e.transform.position.y > 0.5f && e.IsGrounded()) e.RequestJump();
                e.Speed = new Vector3(runSpeed * e.transform.localScale.x, e.Speed.y);
                yield return null;
            }
            Break(e);
        }

        public override void Break(EnemyBehaviour2D e)
        {
            e.Animator.SetBool(runAnimation, false);
            if (e.Audio) e.Audio.Stop();
            e.Speed = new Vector2(0, e.Speed.y);
        }

        public override bool InterruptibleByCollision => false;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => timeoutSec;

        public override string ToString() => "RunToPlayer";
    }
}