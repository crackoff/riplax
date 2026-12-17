using System;
using Godot;

namespace Riplax
{
    [GlobalClass]
    public partial class WorldContext3D : Node3D
    {
        [Export] public FlightGrid3D flightGrid;
        [Export] public CharacterBody3D player;
        [Export(PropertyHint.Layers3DPhysics)] public uint occluderLayers = 1;
        [Export(PropertyHint.Layers3DPhysics)] public uint playerLayer = 2;

        [Signal] public delegate void NoiseEventHandler(Vector3 position, float intensity);
        public event Action<EnemyBehaviour3D, Vector3> Alert;

        public void MakeNoise(Vector3 position, float intensity = 1)
        {
            if (intensity > 0) EmitSignal(SignalName.Noise, position, intensity);
        }

        public void Notify(EnemyBehaviour3D sender, Vector3 position) => Alert?.Invoke(sender, position);

        private IPlayerContext3D _player;

        public Vector3 PlayerPosition => _player.GetCenter();
        public bool IsPlayerDead => _player.IsDead();

        public override void _EnterTree()
        {
            _player = player as IPlayerContext3D;
            if (_player == null) throw new Exception("Error initializing WorldContext3D object: player not found");
        }
    }
}
