using System.Text;
using Godot;

namespace Riplax
{
    public partial class EnemyBehaviour3D
    {
        [ExportGroup("Gizmos")]
        [Export] public bool showGizmos;

        private Label3D _label;
        private MeshInstance3D _lines;
        private ImmediateMesh _mesh;
        private StringBuilder _qSb;
        private float _drawT;
        private EnemyActionTrigger _trigger;

        private void DrawGizmos()
        {
            if (!showGizmos)
            {
                if (_label != null) _label.Visible = _lines.Visible = false;
                return;
            }

            if ((_drawT -= Delta) > 0) return;
            _drawT = 0.1f;
            if (_label == null)
            {
                _label = new Label3D
                {
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true,
                    Position = Vector3.Up * 2.8f, FontSize = 28, PixelSize = 0.016f,
                };
                _mesh = new ImmediateMesh();
                _lines = new MeshInstance3D
                {
                    Mesh = _mesh, TopLevel = true,
                    MaterialOverride = new StandardMaterial3D
                    {
                        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, VertexColorUseAsAlbedo = true, NoDepthTest = true,
                    },
                };
                AddChild(_lines);
                AddChild(_label);
                _qSb = new StringBuilder();
            }

            _lines.Visible = _label.Visible = true;
            _qSb.Clear();
            _qSb.AppendFormat("Q: {0}, Current: {1}", _actionsQueue.Count, _currentAction?.ToString() ?? ActionState.ToString());
            foreach (var a in _actionsQueue) _qSb.Append(" > ").Append(a);
            _qSb.AppendLine();
            foreach (var (condition, trigger) in _actionTriggers)
            {
                if (!condition() && (trigger != _trigger || _currentAction == null)) continue;
                _qSb.Append(trigger).Append(' ');
                if (!_actionChains.TryGetValue(trigger, out var chains)) continue;
                foreach (var c in chains)
                    _qSb.AppendFormat("{0} {1:0.##} ", c.actions[0], DecisionSystem.Score(c));
            }
            foreach (var p in parameters)
                _qSb.AppendFormat("\n{0}: {1:0.0}/{2}", p.parameterName, _currentParamValues[p.parameterName], p.maxValue);
            _qSb.AppendFormat("\n{0} / {1} / RVO {2}", flying ? "A*" : "Ground",
                Traversing ? _link.movement : _unreachable ? "Blocked" : _hasPath ? "Moving" : "Idle", Agent?.AvoidanceEnabled ?? false);
            _label.Text = _qSb.ToString();

            _mesh.ClearSurfaces();
            _mesh.SurfaceBegin(Mesh.PrimitiveType.Lines);
            var eye = Sensors.GlobalPosition;
            var range = Sensors.visionReactionRange;
            var h = Mathf.DegToRad(Sensors.visionSector / 2);
            var v = Mathf.DegToRad(Sensors.verticalSector / 2);
            var last = eye;
            for (var i = 0; i <= 32; i++)
            {
                var a = i * Mathf.Tau / 32;
                Line(eye + Vector3.Forward.Rotated(Vector3.Up, a) * Sensors.noiseReactionRange,
                     eye + Vector3.Forward.Rotated(Vector3.Up, a + Mathf.Tau / 32) * Sensors.noiseReactionRange, Colors.Yellow);

                var edge = eye + Sensors.GlobalBasis * Vector3.Forward.Rotated(Vector3.Right, v * Mathf.Sin(a)).Rotated(Vector3.Up, h * Mathf.Cos(a)) * range;
                Line(last, edge, Colors.Coral);
                if (i % 4 == 0) Line(eye, edge, Colors.Coral);
                last = edge;
            }

            last = GlobalPosition;
            if (_hasPath)
            {
                if (flying)
                    for (var i = _next; i < _path.Count; i++) { Line(last, _path[i], Colors.Lime); last = _path[i]; }
                else
                {
                    var path = Agent.GetCurrentNavigationPath();
                    for (var i = Agent.GetCurrentNavigationPathIndex(); i < path.Length; i++) { Line(last, path[i], Colors.Lime); last = path[i]; }
                }
                Line(Target, Target + Vector3.Up, Colors.Cyan);
            }
            if (RemembersPlayer) Line(LastKnownPosition, LastKnownPosition + Vector3.Up * 2, Colors.Magenta);
            _mesh.SurfaceEnd();
        }

        private void Line(Vector3 from, Vector3 to, Color color)
        {
            _mesh.SurfaceSetColor(color);
            _mesh.SurfaceAddVertex(from);
            _mesh.SurfaceAddVertex(to);
        }
    }
}
