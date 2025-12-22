using System.Collections;
using UnityEngine;

namespace Riplax
{
    [CreateAssetMenu(menuName="Riplax/Heal Action")]
    public class HealAction : EnemyAction2D
    {
        public AudioClip clip;
        public string animationTrigger = "heal";
        public string animationName = "Heal";
        public float hpRestore = 1;
        public float timeout = 1;
        
        public override bool CanExecute(EnemyBehaviour2D e) => true;

        public override IEnumerator Execute(EnemyBehaviour2D e)
        {
            e.Speed = Vector2.zero;
            if (clip) e.Audio.PlayOneShot(clip);
            e.Animator.SetTrigger(animationTrigger);
            yield return Helpers.WaitAnimationEnd(e.Animator, animationName);
            e.EnemyContext.Heal(hpRestore);
        }

        public override bool InterruptibleByCollision => true;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => timeout;

        public override string ToString() => "Heal";
    }
}