using System;
using System.Collections.Generic;
using LastEmber.World;
using UnityEngine;

namespace LastEmber.Saving
{
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public string SavedAt;

        [Header("Day and night")]
        public int Day = 1;
        public DayPhase Phase = DayPhase.Day;
        public float TimeInPhase;

        [Header("Player")]
        public Vector2 PlayerPosition;
        public int PlayerHealth;
        public List<ItemCount> Inventory = new List<ItemCount>();

        [Header("World")]
        public int CampfireHealth;
        [Tooltip("Ids of trees, rocks, bushes... from the scene that the player has broken.")]
        public List<string> DestroyedObjects = new List<string>();
        [Tooltip("Supply crates that were spawned and not broken yet.")]
        public List<Vector2> Crates = new List<Vector2>();
        [Tooltip("Items lying on the ground that were not picked up yet.")]
        public List<PickupState> Pickups = new List<PickupState>();
        [Tooltip("Fences, torches... the player has built.")]
        public List<StructureState> Structures = new List<StructureState>();
        [Tooltip("Only read: fences from saves made before torches (now in Structures).")]
        public List<Vector2Int> Fences = new List<Vector2Int>();
        [Tooltip("Only read: fences from saves made before torches (now in Structures).")]
        public List<Vector2Int> VerticalFences = new List<Vector2Int>();
    }
    [Serializable]
    public class ItemCount
    {
        public string Item;
        public int Amount;
    }
    [Serializable]
    public class StructureState
    {
        [Tooltip("Name of the item the structure is built from.")]
        public string Item;
        public Vector2Int Cell;
        public bool Vertical;
    }
    [Serializable]
    public class PickupState
    {
        public string Item;
        public Vector2 Position;
    }
}
