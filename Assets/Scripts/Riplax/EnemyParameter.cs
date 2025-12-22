using UnityEngine;

namespace Riplax
{
    [CreateAssetMenu(menuName="Riplax/Enemy Parameter")]
    public class EnemyParameter : ScriptableObject
    {
        public string parameterName;
        public float maxValue;
        public float recoverySpeed;
    }
}