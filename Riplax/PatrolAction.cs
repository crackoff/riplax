using System.Collections;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class PatrolAction : EnemyAction3D
    {
        [Export] public string patrolAnimation = "Walk";
        [Export] public AudioStream clip;
        [Export] public float patrolSpeed = 2f;
        [Export] public float turnoverDistance = 0.5f;
        [Export] public float stopTime = 0.8f;

        public override bool CanExecute(EnemyBehaviour3D e) => true;

        public override IEnumerator Execute(EnemyBehaviour3D e)
        {
            var nextPatrolPoint = 0;
            var points = e.patrolPoints;
            if (points.Length < 2) yield break;

            e.Play(patrolAnimation, clip);
            while (true)
            {
                var t = points[nextPatrolPoint].GlobalPosition;
                if (!e.Traversing && e.GlobalPosition.DistanceTo(t) < turnoverDistance)
                {
                    nextPatrolPoint = (nextPatrolPoint + 1) % points.Length;
                    e.Stop();
                    var stopT = e.ActionTime + stopTime;
                    while (e.ActionTime < stopT) yield return null;
                    e.Play(patrolAnimation, clip);
                }
                else if (!e.MoveTo(t, patrolSpeed)) yield return EnemyActionState.Failed;
                yield return null;
            }
        }

        public override void Break(EnemyBehaviour3D e)
        {
            e.Stop();
        }

        public override bool InterruptibleByCollision => true;
        public override bool InterruptibleByNotice => true;
        public override float Timeout => float.MaxValue;

        public override string ToString() => "Patrol";
    }
}
