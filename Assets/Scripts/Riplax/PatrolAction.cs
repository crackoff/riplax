using System.Collections;
using UnityEngine;

namespace Riplax
{
    /// <summary>
    /// Patrolling. Now works only for "ground" enemies, for flying ones work in progress
    /// </summary>
    [CreateAssetMenu(menuName="Riplax/Patrol Action")]
    public class PatrolAction : EnemyAction2D
    {
        public string patrolAnimation;
        public AudioClip clip;
        public float patrolSpeed = 2f;
        public float turnoverDistance = 0.5f;
        public float stopTime = 0.8f;

        public override bool CanExecute(EnemyBehaviour2D e) => true;

        public override IEnumerator Execute(EnemyBehaviour2D e)
        {
            var nextPatrolPoint = 0;
            var stopT = 0f;
            var points = e.patrolPoints;

            if (points.Length >= 2) 
                e.TurnTo(points[nextPatrolPoint].position);
            else 
                yield break;
            
            e.Animator.SetBool(patrolAnimation, true);
            if (e.Audio && clip)
            {
                e.Audio.clip = clip;
                e.Audio.Play();
            }
            
            while (Timeout > 0)
            {
                stopT = Mathf.Clamp(stopT - Time.deltaTime, 0, stopTime);
                if (stopT > 0f)
                {
                    e.Animator.SetBool(patrolAnimation, false);
                    e.Speed = Vector2.zero;
                }
                else
                {
                    e.Animator.SetBool(patrolAnimation, true);

                    float dx = points[nextPatrolPoint].position.x - e.transform.position.x;
                    if (Mathf.Abs(dx) < turnoverDistance)
                    {
                        nextPatrolPoint = (nextPatrolPoint + 1) % points.Length;
                        e.TurnTo(points[nextPatrolPoint].position);
                        stopT = stopTime;
                    }
                    else
                    {
                        e.Speed = new Vector2(patrolSpeed * Mathf.Sign(e.transform.localScale.x), e.Speed.y);
                    }
                }
                yield return null;
            }
            Break(e);
        }

        public override void Break(EnemyBehaviour2D e)
        {
            e.Animator.SetBool(patrolAnimation, false);
            if (e.Audio) e.Audio.Stop();
            e.Speed = Vector2.zero;
        }

        public override bool InterruptibleByCollision => true;
        public override bool InterruptibleByNotice => true;
        public override float Timeout => float.MaxValue;

        public override string ToString() => "Patrol";
    }
}