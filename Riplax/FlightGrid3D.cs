using System.Collections.Generic;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class FlightGrid3D : Node3D
    {
        [Export] public Vector3I size = new(32, 8, 32);
        [Export(PropertyHint.Range, "0.1,10,0.1")] public float cellSize = 1f;
        [Export] public Godot.Collections.Array<Aabb> obstacles = new();

        private AStar3D.Node[,,] _field;
        private AStar3D _aStar;
        public int Revision { get; private set; }

        public override void _Ready() => Rebuild();

        public void Rebuild()
        {
            _field = new AStar3D.Node[size.X, size.Y, size.Z];
            for (var x = 0; x < size.X; x++)
            for (var y = 0; y < size.Y; y++)
            for (var z = 0; z < size.Z; z++)
                _field[x, y, z] = new AStar3D.Node { x = x, y = y, z = z };

            foreach (var box in obstacles)
            {
                var min = (Vector3I)(box.Position / cellSize).Floor().Max(Vector3.Zero);
                var max = (Vector3I)(box.End / cellSize).Ceil().Min(size);
                for (var x = min.X; x < max.X; x++)
                for (var y = min.Y; y < max.Y; y++)
                for (var z = min.Z; z < max.Z; z++)
                    _field[x, y, z].o = true;
            }

            _aStar = new AStar3D(_field);
            Revision++;
        }

        private AStar3D.Node WorldToCell(Vector3 point)
        {
            var p = (Vector3I)(ToLocal(point) / cellSize).Floor();
            if (p.X < 0 || p.X >= size.X || p.Y < 0 || p.Y >= size.Y || p.Z < 0 || p.Z >= size.Z) return null;
            return _field[p.X, p.Y, p.Z];
        }

        public bool TryFindPath(Vector3 from, Vector3 target, List<Vector3> path)
        {
            path.Clear();
            if (!_aStar.TryFindPath(WorldToCell(target), WorldToCell(from), out var nodes)) return false;

            for (var i = 1; i < nodes.Count; i++)
            {
                var n = nodes[i];
                path.Add(ToGlobal(new Vector3(n.x + 0.5f, n.y + 0.5f, n.z + 0.5f) * cellSize));
            }
            path.Add(target);
            return true;
        }
    }
}
