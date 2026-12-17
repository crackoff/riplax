using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class TraversalLink3D : NavigationLink3D
    {
        public enum Traversal { Jump, Climb, Cross }

        [Export] public Traversal movement;
        [Export(PropertyHint.Range, "0.1,10,0.1")] public float duration = 0.8f;
        [Export] public float jumpHeight = 1.5f;

        public Vector3 GetPoint(Vector3 from, Vector3 to, float t)
        {
            var p = from.Lerp(to, t);
            if (movement == Traversal.Jump) p.Y += 4 * jumpHeight * t * (1 - t);
            if (movement == Traversal.Climb)
            {
                var top = from.Y < to.Y ? new Vector3(from.X, to.Y, from.Z) : new Vector3(to.X, from.Y, to.Z);
                p = t < 0.5f ? from.Lerp(top, t * 2) : top.Lerp(to, t * 2 - 1);
            }
            return p;
        }
    }
}
