using System;
using LastEmber.Combat;
using LastEmber.World;
using UnityEngine;

namespace LastEmber.Core
{
    /// <summary>
    /// Tracks the overall game state. The game is lost when the campfire goes out or the player dies.
    /// Also pauses the game for the pause menu.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [Header("Lose conditions")]
        [SerializeField] private Campfire _campfire;
        [SerializeField] private Health _playerHealth;

        [Header("Game Over")]
        [Tooltip("Player scripts to switch off on Game Over and while paused (movement, attack, animation).")]
        [SerializeField] private Behaviour[] _disableOnGameOver;

        /// <summary>Called once when the game is lost, with a short reason for the UI.</summary>
        public event Action<string> GameOver;

        public bool IsGameOver { get; private set; }

        public bool IsPaused { get; private set; }

        private void Awake()
        {
            // The game could have been paused by a previous Game Over before reloading the scene.
            Time.timeScale = 1f;

            if (_campfire == null || _playerHealth == null)
            {
                Debug.LogError("GameManager: assign the Campfire and the Player Health in the Inspector.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_campfire != null)
            {
                _campfire.Health.Died += HandleCampfireDied;
            }

            if (_playerHealth != null)
            {
                _playerHealth.Died += HandlePlayerDied;
            }
        }

        private void OnDisable()
        {
            if (_campfire != null)
            {
                _campfire.Health.Died -= HandleCampfireDied;
            }

            if (_playerHealth != null)
            {
                _playerHealth.Died -= HandlePlayerDied;
            }
        }

        /// <summary>Stops time and the player's controls (pause menu). Does nothing after Game Over.</summary>
        public void SetPaused(bool paused)
        {
            if (IsGameOver || IsPaused == paused)
            {
                return;
            }

            IsPaused = paused;
            SetPlayerControlsEnabled(!paused);
            Time.timeScale = paused ? 0f : 1f;
        }

        private void HandleCampfireDied()
        {
            TriggerGameOver("The campfire has gone out");
        }

        private void HandlePlayerDied()
        {
            TriggerGameOver("You have fallen");
        }

        private void TriggerGameOver(string reason)
        {
            if (IsGameOver)
            {
                return;
            }

            IsGameOver = true;
            IsPaused = false;
            SetPlayerControlsEnabled(false);

            Time.timeScale = 0f;
            Debug.Log($"Game Over: {reason}");
            GameOver?.Invoke(reason);
        }

        private void SetPlayerControlsEnabled(bool isEnabled)
        {
            foreach (Behaviour behaviour in _disableOnGameOver)
            {
                if (behaviour != null)
                {
                    behaviour.enabled = isEnabled;
                }
            }
        }
    }
}
