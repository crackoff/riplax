using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace Riplax
{
    [CreateAssetMenu(menuName="Riplax/Attack Action")]
    public class AttackAction : EnemyAction2D
    {
        public AudioClip clip;
        public float cost;
        public string animatorAttackTrigger = "attack";
        public string animatorAttackState = "Attack";
        public float timeoutSec = 15f;

        public override bool CanExecute(EnemyBehaviour2D e) => e.EnemyContext.CanAttack();

        public override IEnumerator Execute(EnemyBehaviour2D e)
        {
            if (!e.Sensors.IsPlayerVisible()) yield break;

            e.EnemyContext.AttackCallback(name, cost);
            e.Animator.SetTrigger(animatorAttackTrigger);

            if (clip) e.Audio.PlayOneShot(clip);
            yield return Helpers.WaitAnimationEnd(e.Animator, animatorAttackState);
        }

        public override bool InterruptibleByCollision => false;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => timeoutSec;

        public override string ToString() => "Attack";
    }
}