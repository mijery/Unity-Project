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
        [SerializeField] private Button _restartButton;

        private void Awake()
        {
            _panel.SetActive(false);
            _restartButton.onClick.AddListener(Restart);
        }

        private void OnEnable()
        {
            _gameManager.GameOver += Show;
        }

        private void OnDisable()
        {
            _gameManager.GameOver -= Show;
        }

        private void Show(string reason)
        {
            _reasonText.text = reason;
            _panel.SetActive(true);
            _restartButton.Select();
        }

        private void Restart()
        {
            // Straight back into the game, without the title screen.
            MainMenu.SkipOnNextLoad = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
