using System;
using UnityEngine;

namespace Riplax
{
    public class WorldContext2D : MonoBehaviour
    {
        public Grid grid;
        public MonoBehaviour player;
        public LayerMask occluderLayers;
        public LayerMask groundLayer;
        public LayerMask playerLayer;
        public string enemyTag = "Enemy";

        private IPlayerContext2D _player;
        
        public Vector3 PlayerPosition => _player.GetCenter();
        public bool IsPlayerDead => _player.IsDead();

        private void Awake()
        {
            if (!grid) grid = FindFirstObjectByType<Grid>();
            _player = player.GetComponent<IPlayerContext2D>();

            if (_player == null) throw new Exception("Error initializing WorldContext2D object: player not found");
        }
    }
}