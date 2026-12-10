using System;
using LastEmber.World;
using UnityEngine;

namespace LastEmber.Core
{
    /// <summary>
    /// Tracks the overall game state. Ends the game when the campfire goes out.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] private Campfire _campfire;

        /// <summary>Called once when the game is lost. UI will show the Game Over screen.</summary>
        public event Action GameOver;

        public bool IsGameOver { get; private set; }

        private void Awake()
        {
            // The game could have been paused by a previous Game Over before reloading the scene.
            Time.timeScale = 1f;

            if (_campfire == null)
            {
                Debug.LogError("GameManager: assign the Campfire in the Inspector.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_campfire != null)
            {
                _campfire.Health.Died += HandleCampfireDied;
            }
        }

        private void OnDisable()
        {
            if (_campfire != null)
            {
                _campfire.Health.Died -= HandleCampfireDied;
            }
        }

        private void HandleCampfireDied()
        {
            TriggerGameOver("The campfire has gone out.");
        }

        private void TriggerGameOver(string reason)
        {
            if (IsGameOver)
            {
                return;
            }

            IsGameOver = true;
            Time.timeScale = 0f;
            Debug.Log($"Game Over: {reason}");
            GameOver?.Invoke();
        }
    }
}
