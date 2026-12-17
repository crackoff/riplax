using System.Collections;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class StopAction : EnemyAction3D
    {
        public override bool CanExecute(EnemyBehaviour3D e) => true;

        public override IEnumerator Execute(EnemyBehaviour3D e)
        {
            e.Stop();
            yield break;
        }

        public override bool InterruptibleByCollision => false;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => 0.1f;

        public override string ToString() => "Stop";
    }
}
