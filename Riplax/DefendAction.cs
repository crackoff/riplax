using System.Collections;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class DefendAction : EnemyAction3D
    {
        [Export] public AudioStream clip;
        [Export] public float timeMin = 3f;
        [Export] public float timeMax = 60f;
        [Export] public bool resetAfterHit = false;
        [Export] public string animationParam = "Defend";
        [Export] public float damageReduction = 0.8f;
        [Export] public float hitCost;

        public override bool CanExecute(EnemyBehaviour3D e) => true;

        public override IEnumerator Execute(EnemyBehaviour3D e)
        {
            var defendTime = Mathf.Lerp(timeMin, timeMax, e.Random.NextSingle());
            e.Speed = Vector3.Zero;
            e.EnemyContext.DamageReduction = (damageReduction, hitCost);
            e.Play(animationParam, clip);
            while (e.ActionTime < defendTime) yield return null;
            Break(e);
        }

        public override void Break(EnemyBehaviour3D e)
        {
            e.EnemyContext.DamageReduction = (0, 0);
            e.Stop();
        }

        public override bool InterruptibleByCollision => resetAfterHit;
        public override bool InterruptibleByNotice => false;
        public override float Timeout => 0;

        public override string ToString() => "Defend";
    }
}
