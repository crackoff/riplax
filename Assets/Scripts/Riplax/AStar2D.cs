using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Riplax
{
    public class AStar2D
    {
        private readonly Node[][] field;
        private readonly List<Node> open = new();
        private readonly List<Node> closed = new();
        private readonly List<Node> path = new();
        
        public AStar2D(Node[][] arr)
        {
            field = arr;
        }

        public bool TryFindPath(int fw, int fh, Node tgt, Node s, out List<Node> found)
        {
            if (s == null || tgt == null || s.o || tgt.o) { found = null; return false; }
            
            open.Clear();
            closed.Clear();
            path.Clear();
            
            var b=s;
            b.parent = null;
            open.Add(b);

            do
            {
                if (b.x > 0 && b.y > 0)             Add(field[b.x - 1][b.y - 1], b, tgt);
                if (b.y > 0)                        Add(field[b.x][b.y - 1], b, tgt);
                if (b.y > 0 && b.x < fh - 1)        Add(field[b.x + 1][b.y - 1], b, tgt);
                if (b.x < fh - 1)                   Add(field[b.x + 1][b.y], b, tgt);
                if (b.x < fh - 1 && b.y < fw - 1)   Add(field[b.x + 1][b.y + 1], b, tgt);
                if (b.y < fw - 1)                   Add(field[b.x][b.y + 1], b, tgt);
                if (b.x > 0 && b.y < fw - 1)        Add(field[b.x - 1][b.y + 1], b, tgt);
                if (b.x > 0)                        Add(field[b.x - 1][b.y], b, tgt);
                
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

            node.g = b.g + Mathf.Sqrt(Mathf.Pow(Mathf.Abs(node.x - b.x), 2) + Mathf.Pow(Mathf.Abs(node.y - b.y), 2));
            node.h = Mathf.Abs(node.x - tgt.x) + Mathf.Abs(node.y - tgt.y);
            node.parent = b;
            open.Add(node);
        }

        public class Node
        {
            public int x;
            public int y;
            public Node parent;
            public bool o;
            public float g;
            public float h;
            public float f => g+h;
        }
    }
}