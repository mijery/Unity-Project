using LastEmber.World;
using UnityEngine;
using UnityEngine.UI;

namespace LastEmber.UI
{
    /// <summary>
    /// Shows the day number and the time left until night (or until dawn).
    /// </summary>
    public class DayClockDisplay : MonoBehaviour
    {
        [SerializeField] private Text _text;
        [SerializeField] private Color _dayColor = new Color(1f, 0.92f, 0.7f);
        [SerializeField] private Color _nightColor = new Color(0.65f, 0.75f, 1f);

        private void Update()
        {
            DayNightCycle cycle = DayNightCycle.Current;
            if (cycle == null || _text == null)
            {
                return;
            }

            int seconds = Mathf.CeilToInt(cycle.PhaseTimeLeft);
            string time = $"{seconds / 60}:{seconds % 60:00}";
            bool isDay = cycle.Phase == DayPhase.Day;

            _text.text = isDay ? $"Day {cycle.Day}   night in {time}" : $"Night {cycle.Day}   dawn in {time}";
            _text.color = isDay ? _dayColor : _nightColor;
        }
    }
}
