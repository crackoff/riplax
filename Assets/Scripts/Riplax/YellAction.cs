using System.Collections;
using UnityEngine;

namespace Riplax
{
    [CreateAssetMenu(menuName="Riplax/Yell Action")]
    public class YellAction : EnemyAction2D
    {
        public AudioClip clip;
        public string animatorYellState = "Yell";
        public string animatorYellTrigger = "Yell";
        public float timeoutSec = 5f;

        public override bool CanExecute(EnemyBehaviour2D e) => e.EnemyContext.CanAttack();

        public override IEnumerator Execute(EnemyBehaviour2D e)
        {
            e.Animator.SetTrigger(animatorYellTrigger);
            if (e.Audio && clip) e.Audio.PlayOneShot(clip);
            yield return Helpers.WaitAnimationEnd(e.Animator, animatorYellState);
        }

        public override bool InterruptibleByCollision => true;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => timeoutSec;

        public override string ToString() => "Yell";
    }
}