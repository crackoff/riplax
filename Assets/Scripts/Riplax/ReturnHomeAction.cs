using System.Collections;
using UnityEngine;

namespace Riplax
{
    // TODO: Support all directions
    [CreateAssetMenu(menuName="Riplax/Return Home Action")]
    public class ReturnHomeAction : EnemyAction2D
    {
        public AudioClip clip;
        public float returnHomeSpeed;
        public string patrolAnimation;
        public float timeoutSec = 5f;
        
        public override bool CanExecute(EnemyBehaviour2D e) => true;

        public override IEnumerator Execute(EnemyBehaviour2D e)
        {
            e.TurnToHome();
            e.Animator.SetBool(patrolAnimation, true);
            if (e.Audio && clip)
            {
                e.Audio.clip = clip;
                e.Audio.Play();
            }
            
            while (!e.IsNearHome())
            {
                e.Speed = new Vector3(returnHomeSpeed * e.transform.localScale.x, e.Speed.y);
                yield return null;
            }
            Break(e);
        }

        public override void Break(EnemyBehaviour2D e)
        {
            e.Animator.SetBool(patrolAnimation, false);
            if (e.Audio) e.Audio.Stop();
            e.Speed = new Vector2(0, e.Speed.y);
        }

        public override bool InterruptibleByCollision => true;
        public override bool InterruptibleByNotice => true;
        public override float Timeout => timeoutSec;

        public override string ToString() => "Return home";
    }
}