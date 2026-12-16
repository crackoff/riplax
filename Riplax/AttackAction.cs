using System.Collections;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class AttackAction : EnemyAction3D
    {
        [Export] public AudioStream clip;
        [Export] public float cost;
        [Export] public string animatorAttackState = "Attack";
        [Export] public float timeoutSec = 15f;

        public override bool CanExecute(EnemyBehaviour3D e) => e.EnemyContext.CanAttack();

        public override IEnumerator Execute(EnemyBehaviour3D e)
        {
            if (!e.Sensors.IsPlayerVisible()) yield break;

            e.EnemyContext.AttackCallback(ResourceName, cost);
            e.Play(animatorAttackState, clip);
            var started = false;
            using var state = new StringName(animatorAttackState);
            yield return null;
            while (!Helpers.AnimationEnded(e.Animator, state, ref started)) yield return null;
            e.Play("Idle");
        }

        public override bool InterruptibleByCollision => false;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => timeoutSec;

        public override string ToString() => "Attack";
    }
}
