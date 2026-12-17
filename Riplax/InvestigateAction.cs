using System.Collections;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class InvestigateAction : EnemyAction3D
    {
        [Export] public bool searchLastPosition;
        [Export] public float speed = 2;
        [Export] public float searchTime = 2;
        [Export] public float timeoutSec = 10;
        [Export] public string animation = "Walk";

        public override bool CanExecute(EnemyBehaviour3D e) => !searchLastPosition || e.RemembersPlayer;

        public override IEnumerator Execute(EnemyBehaviour3D e)
        {
            var target = searchLastPosition ? e.LastKnownPosition : e.SoundPosition;
            e.Play(animation);
            while (e.Traversing || e.GlobalPosition.DistanceTo(target) > 0.4f)
            {
                if (searchLastPosition && !e.RemembersPlayer) { Break(e); yield break; }
                if (!e.MoveTo(target, speed)) yield return EnemyActionState.Failed;
                yield return null;
            }

            e.Stop();
            var end = e.ActionTime + searchTime;
            while (e.ActionTime < end && (!searchLastPosition || e.RemembersPlayer))
            {
                e.RotateY(Mathf.Tau * e.Delta / searchTime);
                yield return null;
            }
        }

        public override void Break(EnemyBehaviour3D e) => e.Stop();
        public override bool InterruptibleByCollision => true;
        public override bool InterruptibleByNotice => true;
        public override float Timeout => timeoutSec;

        public override string ToString() => searchLastPosition ? "Search" : "Investigate";
    }
}
