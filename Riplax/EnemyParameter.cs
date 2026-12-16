using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class EnemyParameter : Resource
    {
        [Export] public string parameterName;
        [Export] public float maxValue;
        [Export] public float recoverySpeed;
    }
}
