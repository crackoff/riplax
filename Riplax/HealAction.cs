using System.Collections;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class HealAction : EnemyAction3D
    {
        [Export] public AudioStream clip;
        [Export] public string animationName = "Heal";
        [Export] public float hpRestore = 1;
        [Export] public float timeout = 1;

        public override bool CanExecute(EnemyBehaviour3D e) => true;

        public override IEnumerator Execute(EnemyBehaviour3D e)
        {
            e.Speed = Vector3.Zero;
            e.Play(animationName, clip);
            var started = false;
            using var state = new StringName(animationName);
            yield return null;
            while (!Helpers.AnimationEnded(e.Animator, state, ref started)) yield return null;
            e.EnemyContext.Heal(hpRestore);
            e.Play("Idle");
        }

        public override bool InterruptibleByCollision => true;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => timeout;

        public override string ToString() => "Heal";
    }
}
