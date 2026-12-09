using System;
using UnityEngine;

namespace MoonpetalValley.Core
{
    public enum VillagerId
    {
        Unknown = 0,
        Bach = 1,
        Hana = 2,
        Toby = 3,
        Otis = 4,
        Linh = 5,
        Kael = 6,
        Mara = 7
    }

    [CreateAssetMenu(
        fileName = "NightMarketNpcVisuals",
        menuName = "Moonpetal Valley/Core/Night Market NPC Visuals")]
    public class NightMarketNpcVisualsSO : ScriptableObject
    {
        public const string ResourcesPath = "Moonpetal/NightMarketNpcVisuals";

        [Serializable]
        public class Entry
        {
            public VillagerId villagerId = VillagerId.Unknown;
            public string displayName = "";
            public Sprite[] idleFrames;
            public float idleFps = 2.6f;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public Entry[] Entries
        {
            get => entries;
            set => entries = value != null ? value : Array.Empty<Entry>();
        }

        public Entry GetEntry(VillagerId id)
        {
            if (entries == null || id == VillagerId.Unknown) return null;
            for (int i = 0; i < entries.Length; i++)
            {
                Entry e = entries[i];
                if (e != null && e.villagerId == id)
                    return e;
            }
            return null;
        }

        public static NightMarketNpcVisualsSO LoadFromResources()
        {
            return Resources.Load<NightMarketNpcVisualsSO>(ResourcesPath);
        }
    }
}
