using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastEmber.Skins
{
    /// <summary>One armor color: the 24 player frames, a big portrait for the menu, a name and a color.</summary>
    [Serializable]
    public class SkinData
    {
        public string Id = "skin";
        public string DisplayName = "Skin";
        public string Description;
        public Color Color = Color.white;
        [Tooltip("Large art for the menu (96x96 showcase).")]
        public Sprite Portrait;
        [Tooltip("Every frame of the player sheet, in the same order as in the original sheet (0..23).")]
        public Sprite[] Frames = Array.Empty<Sprite>();
    }

    /// <summary>
    /// All player skins. The first one is the original art: the player's animations use its frames,
    /// and PlayerSkin swaps them for the same frames of the equipped skin.
    /// The equipped skin is a setting, not part of a run: it is kept in PlayerPrefs and survives New Game.
    /// Create via Assets > Create > Last Ember > Skin Library.
    /// </summary>
    [CreateAssetMenu(fileName = "SkinLibrary", menuName = "Last Ember/Skin Library")]
    public class SkinLibrary : ScriptableObject
    {
        private const string PrefsKey = "LastEmber.Skin";

        [SerializeField] private List<SkinData> _skins = new List<SkinData>();

        /// <summary>Called with the new skin whenever a skin is equipped.</summary>
        public static event Action<SkinData> EquippedChanged;

        public IReadOnlyList<SkinData> Skins => _skins;

        /// <summary>The original art, used by the animations.</summary>
        public SkinData Default => _skins.Count > 0 ? _skins[0] : null;

        public SkinData Equipped => Find(PlayerPrefs.GetString(PrefsKey, string.Empty)) ?? Default;

        public SkinData Find(string id)
        {
            foreach (SkinData skin in _skins)
            {
                if (skin.Id == id)
                {
                    return skin;
                }
            }

            return null;
        }

        public void Equip(SkinData skin)
        {
            if (skin == null)
            {
                return;
            }

            PlayerPrefs.SetString(PrefsKey, skin.Id);
            PlayerPrefs.Save();
            EquippedChanged?.Invoke(skin);
        }
    }
}
