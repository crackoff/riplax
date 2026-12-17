using System.Collections;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class WaitParameterAction : EnemyAction3D
    {
        [Export] public string parameterName = "Stamina";
        [Export] public float timeoutSec = 15f;
        [Export] public bool interruptible;

        [Export] public bool waitUntilFull = true;

        public override bool CanExecute(EnemyBehaviour3D e) => e.TryGetParamMaxValue(parameterName, out _);

        public override IEnumerator Execute(EnemyBehaviour3D e)
        {
            if (!e.TryGetParamMaxValue(parameterName, out var max)) yield break;

            e.Speed = Vector3.Zero;
            while (e.TryGetParamValue(parameterName, out var cur) && (waitUntilFull ? cur < max : cur <= 0))
                yield return null;
        }

        public override bool InterruptibleByCollision => interruptible;
        public override bool InterruptibleByNotice => interruptible;
        public override float Timeout => timeoutSec;

        public override string ToString() => $"Wait parameter: {parameterName}";
    }
}
