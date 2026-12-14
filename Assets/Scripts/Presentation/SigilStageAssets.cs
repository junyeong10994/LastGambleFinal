using LastGamble.Data;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed class SigilStageAssets : ScriptableObject
    {
        public const string ResourceName = "SigilStageAssets";

        [SerializeField] private GameObject[] environment;
        [SerializeField] private GameObject firstPersonArms;
        [SerializeField] private CharacterProfile[] profiles;
        [SerializeField] private Mesh[] roomSources;
        [SerializeField] private Mesh[] roomReadable;

        public GameObject FirstPersonArms => firstPersonArms;

        public GameObject Find(string prefabName)
        {
            foreach (var prefab in environment)
                if (prefab != null && prefab.name == prefabName)
                    return prefab;
            return null;
        }

        public CharacterProfile FindProfile(CharacterId id) =>
            profiles == null ? null : System.Array.Find(profiles, profile => profile != null && profile.Id == id);

        public Mesh ReadableRoomMesh(Mesh source)
        {
            int index = System.Array.IndexOf(roomSources, source);
            return index < 0 ? null : roomReadable[index];
        }

#if UNITY_EDITOR
        public void Configure(GameObject[] prefabs, GameObject arms, Mesh[] sources, Mesh[] copies)
        {
            environment = prefabs;
            firstPersonArms = arms;
            roomSources = sources;
            roomReadable = copies;
        }
#endif
    }
}
