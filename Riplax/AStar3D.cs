using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;

namespace Riplax
{
    public class AStar3D
    {
        private readonly Node[,,] field;
        private readonly List<Node> open = new();
        private readonly List<Node> closed = new();
        private readonly List<Node> path = new();

        public AStar3D(Node[,,] arr)
        {
            field = arr;
        }

        public bool TryFindPath(Node tgt, Node s, out List<Node> found)
        {
            if (s == null || tgt == null || s.o || tgt.o) { found = null; return false; }

            open.Clear();
            closed.Clear();
            path.Clear();

            var fw = field.GetLength(0);
            var fh = field.GetLength(1);
            var fd = field.GetLength(2);
            var b=s;
            b.g = 0;
            b.parent = null;
            open.Add(b);

            do
            {
                for (var z = Mathf.Max(0, b.z - 1); z <= Mathf.Min(fd - 1, b.z + 1); z++)
                {
                    if (b.x > 0 && b.y > 0)             Add(field[b.x - 1, b.y - 1, z], b, tgt);
                    if (b.y > 0)                        Add(field[b.x, b.y - 1, z], b, tgt);
                    if (b.y > 0 && b.x < fw - 1)        Add(field[b.x + 1, b.y - 1, z], b, tgt);
                    if (b.x < fw - 1)                   Add(field[b.x + 1, b.y, z], b, tgt);
                    if (b.x < fw - 1 && b.y < fh - 1)   Add(field[b.x + 1, b.y + 1, z], b, tgt);
                    if (b.y < fh - 1)                   Add(field[b.x, b.y + 1, z], b, tgt);
                    if (b.x > 0 && b.y < fh - 1)        Add(field[b.x - 1, b.y + 1, z], b, tgt);
                    if (b.x > 0)                        Add(field[b.x - 1, b.y, z], b, tgt);
                    if (z != b.z)                       Add(field[b.x, b.y, z], b, tgt);
                }

                if (b == tgt) {
                    // The whole path is basically needed only for gizmos, so here is the optimization point
                    // For better performance, the only next point can be returned - the last node with non-null parent
                    var q = new Stack<Node>();
                    for (var p = tgt; p != null; p = p.parent) q.Push(p);
                    while (q.TryPop(out b!)) path.Add(b);
                    found = path;
                    return true;
                }

                open.Remove(b);
                closed.Add(b);

                b = open.OrderBy(x => x.f).FirstOrDefault()!;
            } while (b != null);

            found = null;
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void Add(Node node, Node b, Node tgt)
        {
            if (node.o) return;
            if (closed.Contains(node) || open.Contains(node)) return;

            node.g = b.g + new Vector3(node.x - b.x, node.y - b.y, node.z - b.z).Length();
            node.h = Mathf.Abs(node.x - tgt.x) + Mathf.Abs(node.y - tgt.y) + Mathf.Abs(node.z - tgt.z);
            node.parent = b;
            open.Add(node);
        }

        public class Node
        {
            public int x;
            public int y;
            public int z;
            public Node parent;
            public bool o;
            public float g;
            public float h;
            public float f => g+h;
        }
    }
}
