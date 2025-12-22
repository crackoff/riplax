using System.Collections;
using UnityEngine;

namespace Riplax
{
    [CreateAssetMenu(menuName="Riplax/Turn To Player Action")]
    public class TurnToPlayerAction : EnemyAction2D
    {
        public AudioClip clip;
        public string animationTrigger;
        public float delay;
        
        public override bool CanExecute(EnemyBehaviour2D e) => true;

        public override IEnumerator Execute(EnemyBehaviour2D e)
        {
            if (!string.IsNullOrWhiteSpace(animationTrigger)) e.Animator.SetTrigger(animationTrigger);
            if (e.Audio&& clip) e.Audio.PlayOneShot(clip);
            
            yield return e.TurnToWithDelay(e.World.PlayerPosition, delay);
        }

        public override bool InterruptibleByCollision => false;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => delay;

        public override string ToString() => "Turn To Player";
    }
}