using Godot;

namespace Riplax
{
    public static class Helpers
    {
        public static bool AnimationEnded(AnimationNodeStateMachinePlayback anim, string state)
        {
            return anim == null || anim.GetCurrentNode() != state || anim.GetCurrentPlayPosition() >= anim.GetCurrentLength();
        }
    }
}
