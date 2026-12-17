using System.Collections;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class JumpBackAction : EnemyAction3D
    {
        [Export] public AudioStream clip;
        [Export] public string animationTrigger;
        [Export] public float horizontalSpeed = 3f;
        [Export] public float duration = 0.5f;

        public override bool CanExecute(EnemyBehaviour3D e) => e.IsGrounded();

        public override IEnumerator Execute(EnemyBehaviour3D e)
        {
            e.Play(animationTrigger, clip);
            e.RequestJump();
            e.Speed = e.GlobalBasis.Z.Normalized() * horizontalSpeed;
            while (e.ActionTime < duration) yield return null;
            Break(e);
        }

        public override void Break(EnemyBehaviour3D e) => e.Stop();
        public override bool InterruptibleByCollision => false;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => 0;

        public override string ToString() => "Jump Back";
    }
}
