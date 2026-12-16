using Godot;

namespace Riplax
{
    public static class Helpers
    {
        public static bool AnimationEnded(AnimationNodeStateMachinePlayback anim, StringName state, ref bool started)
        {
            if (anim == null) return true;
            if (anim.GetCurrentNode() != state) return started && anim.GetFadingFromNode() != state;

            started = true;
            return anim.GetCurrentLength() > 0 && anim.GetCurrentPlayPosition() >= anim.GetCurrentLength();
        }
    }
}
