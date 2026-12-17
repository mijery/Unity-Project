using LastEmber.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LastEmber.UI
{
    /// <summary>
    /// Shows the Game Over panel with the reason and a Restart button.
    /// </summary>
    public class GameOverScreen : MonoBehaviour
    {
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Text _reasonText;
        [Tooltip("The big title: \"GAME OVER\", or \"VICTORY\" when the game is won.")]
        [SerializeField] private Text _titleText;
        [SerializeField] private Color _victoryColor = new Color(1f, 0.82f, 0.3f, 1f);
        [SerializeField] private Button _restartButton;

        private void Awake()
        {
            _panel.SetActive(false);
            _restartButton.onClick.AddListener(Restart);
        }

        private void OnEnable()
        {
            _gameManager.GameOver += Show;
            _gameManager.Won += ShowVictory;
        }

        private void OnDisable()
        {
            _gameManager.GameOver -= Show;
            _gameManager.Won -= ShowVictory;
        }

        private void Show(string reason)
        {
            _reasonText.text = reason;
            _panel.SetActive(true);
            _restartButton.Select();
        }

        private void ShowVictory()
        {
            if (_titleText != null)
            {
                _titleText.text = "VICTORY";
                _titleText.color = _victoryColor;
            }

            Show("You took the Ember Key from the Shadow Lord. The fire is safe.");
        }

        private void Restart()
        {
            // Straight back into the game, without the title screen.
            MainMenu.SkipOnNextLoad = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
