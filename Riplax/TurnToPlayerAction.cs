using System.Collections;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class TurnToPlayerAction : EnemyAction3D
    {
        [Export] public AudioStream clip;
        [Export] public string animationTrigger;
        [Export] public float delay;

        public override bool CanExecute(EnemyBehaviour3D e) => true;

        public override IEnumerator Execute(EnemyBehaviour3D e)
        {
            e.Play(animationTrigger, clip);
            var target = e.World.PlayerPosition;
            while (e.ActionTime < delay) yield return null;
            e.TurnTo(target);
        }

        public override bool InterruptibleByCollision => false;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => delay;

        public override string ToString() => "Turn To Player";
    }
}
