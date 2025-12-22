using System.Collections;
using UnityEngine;

namespace Riplax
{
    public static class Helpers
    {
        public static IEnumerator WaitAnimationEnd(Animator anim, string state, int layer = 0)
        {
            var stateHash = Animator.StringToHash(state);
            yield return null; // Wait one frame to allow the animation to start if it was just triggered
    
            while (true)
            {
                var stateInfo = anim.GetCurrentAnimatorStateInfo(layer);
                if (stateInfo.shortNameHash == stateHash) yield return null;
                else break;
            }
        }
    }
}