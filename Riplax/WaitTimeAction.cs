using System.Collections;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class WaitTimeAction : EnemyAction3D
    {
        [Export] public float timeSeconds = 0.3f;
        [Export] public bool interruptible;

        public override bool CanExecute(EnemyBehaviour3D e) => true;

        public override IEnumerator Execute(EnemyBehaviour3D e)
        {
            e.Speed = Vector3.Zero;
            while (e.ActionTime < timeSeconds) yield return null;
        }

        public override bool InterruptibleByCollision => true;
        public override bool InterruptibleByNotice => interruptible;
        public override float Timeout => timeSeconds;

        public override string ToString() => "Wait time";
    }
}
