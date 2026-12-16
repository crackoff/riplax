using System.Collections;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class YellAction : EnemyAction3D
    {
        [Export] public AudioStream clip;
        [Export] public string animatorYellState = "Yell";
        [Export] public float timeoutSec = 5f;

        public override bool CanExecute(EnemyBehaviour3D e) => e.EnemyContext.CanAttack();

        public override IEnumerator Execute(EnemyBehaviour3D e)
        {
            e.Play(animatorYellState, clip);
            yield return null;
            while (!Helpers.AnimationEnded(e.Animator, animatorYellState)) yield return null;
            e.Play("Idle");
        }

        public override bool InterruptibleByCollision => true;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => timeoutSec;

        public override string ToString() => "Yell";
    }
}
