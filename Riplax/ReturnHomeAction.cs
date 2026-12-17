using System.Collections;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class ReturnHomeAction : EnemyAction3D
    {
        [Export] public AudioStream clip;
        [Export] public float returnHomeSpeed = 2f;
        [Export] public string patrolAnimation = "Walk";
        [Export] public float timeoutSec = 5f;

        public override bool CanExecute(EnemyBehaviour3D e) => true;

        public override IEnumerator Execute(EnemyBehaviour3D e)
        {
            e.Play(patrolAnimation, clip);
            while (e.Traversing || !e.IsNearHome())
            {
                if (!e.MoveTo(e.HomePosition, returnHomeSpeed)) yield return EnemyActionState.Failed;
                yield return null;
            }
            Break(e);
        }

        public override void Break(EnemyBehaviour3D e)
        {
            e.Stop();
        }

        public override bool InterruptibleByCollision => true;
        public override bool InterruptibleByNotice => true;
        public override float Timeout => timeoutSec;

        public override string ToString() => "Return home";
    }
}
