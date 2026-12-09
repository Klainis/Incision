using UnityEngine;

namespace Incision.Arcana
{
    [CreateAssetMenu(menuName = "General/Arcana/Definition", fileName = "ArcanaDefinition")]
    public sealed class ArcanaDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField, TextArea] private string _description;
        [SerializeField] private ArcanaRarity _rarity;
        [SerializeField] private ArcanaEffectTemplate _effect;

        [Header("Sprites")]
        [SerializeField] private Sprite _icon;
        [SerializeField] private Sprite _rarityFront;
        [SerializeField] private Sprite _deckRarityFront;

        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public ArcanaRarity Rarity => _rarity;
        public ArcanaEffectTemplate Effect => _effect;
        public Sprite Icon => _icon;
        public Sprite RarityFront => _rarityFront;
        public Sprite DeckRarityFront => _deckRarityFront != null ? _deckRarityFront : _rarityFront;

        public string GetBonusDescription(int level, int? nextLevel = null) =>
            _effect != null ? _effect.GetBonusDescription(level, nextLevel) : string.Empty;
    }
}
