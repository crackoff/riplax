using System.Collections;
using UnityEngine;

namespace Riplax
{
    [CreateAssetMenu(menuName="Riplax/Defend Action")]
    public class DefendAction : EnemyAction2D
    {
        public AudioClip clip;
        public float timeMin = 3f;
        public float timeMax = 60f;
        public bool resetAfterHit = false;
        public string animationParam = "defend";
        public float damageReduction = 0.8f;
        public float hitCost;
        
        public override bool CanExecute(EnemyBehaviour2D e) => true;

        public override IEnumerator Execute(EnemyBehaviour2D e)
        {
            var defendTime = Random.Range(timeMin, timeMax);
            e.Speed = Vector2.zero;
            e.EnemyContext.DamageReduction = (damageReduction, hitCost);
            if (clip) e.Audio.PlayOneShot(clip);
            e.Animator.SetBool(animationParam, true);
            yield return new WaitForSeconds(defendTime);
            Break(e);
        }

        public override void Break(EnemyBehaviour2D e)
        {
            base.Break(e);
            e.EnemyContext.DamageReduction = (0, 0);
            e.Animator.SetBool(animationParam, false);
        }

        public override bool InterruptibleByCollision => resetAfterHit;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => timeMax;

        public override string ToString() => "Defend";
    }
}