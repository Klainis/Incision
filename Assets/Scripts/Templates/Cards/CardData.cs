using Incision;
using Incision.Enums;
using UnityEngine;

[CreateAssetMenu(fileName = "CardData", menuName = "Scriptable Objects/CardData")]
public class CardData : ScriptableObject
{
    [Header("Object ID")]
    [SerializeField] private string _id;

    [Header("General")]
    [SerializeField] private CardRarity _rarity;
    [SerializeField] private string _cardName;
    [SerializeField] private string _description;
    [SerializeField] private Sprite _cardIcon;
    [SerializeField] private Material _cardHandMaterial;

    [Header("Card Projectile")]
    [SerializeField] private CardProjectile _projectilePrefab;
    [SerializeField] private float _projectileSpeed;

    [Header("Card Attack Stats")]
    [SerializeField] private float _damage = 20f;
    [SerializeField] private int _maxAmmo = 20;
    [SerializeField] private int _spendAttackAmmo = 1;
    [SerializeField] private float _attackSpeed = 1.5f;
    [SerializeField][Range(0f, 1f)] private float _critChance = 0.1f;
    [SerializeField] private float _critDamageMultiplier = 1.5f;

    [Header("Card Ability")]
    [SerializeField] private CardAbility _cardAbility;
    [SerializeField] private float _abilityCoolDown = 5f;
    [SerializeField] private int _spendAbilityAmmo = 10;

    public string ID => _id;

    public CardRarity Rarity => _rarity;
    public string CardName => _cardName;
    public string Description => _description;
    public Sprite CardIcon => _cardIcon;
    public Material CardHandMaterial => _cardHandMaterial;
    public CardProjectile CardPrefab => _projectilePrefab;
    public float ProjectileSpeed => _projectileSpeed;
    public float Damage => _damage;
    public float AttackSpeed => _attackSpeed;
    public int MaxAmmo => _maxAmmo;
    public int SpendAttackAmmo => _spendAttackAmmo;
    public float CritChance => _critChance;
    public float CritDamageMultiplier => _critDamageMultiplier;
    public float AbilityCoolDown => _abilityCoolDown;
    public int SpendAbilityAmmo => _spendAbilityAmmo;
    public CardAbility CardAbility => _cardAbility;
}
