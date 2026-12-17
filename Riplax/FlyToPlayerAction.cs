using System.Collections;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class FlyToPlayerAction : EnemyAction3D
    {
        [Export] public float flySpeed = 4f;
        [Export] public string flyAnimation = "Fly";
        [Export] public AudioStream clip;
        [Export] public float timeoutSec = 15f;
        [Export] public float turnoverTime = 0.5f;

        public override bool CanExecute(EnemyBehaviour3D e) => !e.EnemyContext.IsDead();

        public override IEnumerator Execute(EnemyBehaviour3D e)
        {
            e.Play(flyAnimation, clip);
            while (e.Traversing || !e.Sensors.InAttackRange)
            {
                if (e.World.IsPlayerDead || (e.memoryTime > 0 && !e.Sensors.Detected && !e.RemembersPlayer) ||
                    !e.MoveTo(e.PursuitTarget, flySpeed, turnoverTime))
                    yield return EnemyActionState.Failed;
                yield return null;
            }
            Break(e);
        }

        public override void Break(EnemyBehaviour3D e)
        {
            e.Stop();
        }

        public override bool InterruptibleByCollision => false;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => timeoutSec;

        public override string ToString() => "FlyToPlayer";
    }
}
