using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;

namespace Riplax
{
    public class AStar3D
    {
        private readonly Node[,,] field;
        private readonly PriorityQueue<Node, float> open = new();
        private readonly HashSet<Node> discovered = new();
        private readonly HashSet<Node> closed = new();
        private readonly List<Node> path = new();

        public AStar3D(Node[,,] arr)
        {
            field = arr;
        }

        public bool TryFindPath(Node tgt, Node s, out List<Node> found)
        {
            if (s == null || tgt == null || s.o || tgt.o) { found = null; return false; }

            open.Clear();
            discovered.Clear();
            closed.Clear();
            path.Clear();

            var fw = field.GetLength(0);
            var fh = field.GetLength(1);
            var fd = field.GetLength(2);
            var b=s;
            b.g = 0;
            b.parent = null;
            discovered.Add(b);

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
                    for (var p = tgt; p != null; p = p.parent) path.Add(p);
                    path.Reverse();
                    found = path;
                    return true;
                }

                closed.Add(b);
                do { open.TryDequeue(out b, out _); } while (b != null && closed.Contains(b));
            } while (b != null);

            found = null;
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void Add(Node node, Node b, Node tgt)
        {
            if (node.o || closed.Contains(node)) return;

            var x = node.x != b.x;
            var y = node.y != b.y;
            var z = node.z != b.z;
            if (x && y && (field[node.x, b.y, b.z].o || field[b.x, node.y, b.z].o)) return;
            if (x && z && (field[node.x, b.y, b.z].o || field[b.x, b.y, node.z].o)) return;
            if (y && z && (field[b.x, node.y, b.z].o || field[b.x, b.y, node.z].o)) return;
            if (x && y && z && (field[node.x, node.y, b.z].o || field[node.x, b.y, node.z].o || field[b.x, node.y, node.z].o)) return;

            var g = b.g + new Vector3(node.x - b.x, node.y - b.y, node.z - b.z).Length();
            if (!discovered.Add(node) && g >= node.g) return;

            node.g = g;
            node.h = new Vector3(node.x - tgt.x, node.y - tgt.y, node.z - tgt.z).Length();
            node.parent = b;
            open.Enqueue(node, node.f);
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
