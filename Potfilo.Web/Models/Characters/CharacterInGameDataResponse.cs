namespace Potfilo.Web.Models.Characters;

public sealed record CharacterInGameDataResponse(Guid CharacterId, string DisplayName, string ClassKey,
    int Level, long TotalExperience, InvestedAttributes InvestedAttributes, CurrentResources Resources,
    IReadOnlyList<OwnedItem> Items);

public sealed record InvestedAttributes(int Strength, int Dexterity, int Vitality, int Intelligence);
public sealed record CurrentResources(double? CurrentHp, double? CurrentMana, double? CurrentStamina);
public sealed record OwnedItem(Guid ItemUid, string DefinitionKey, int Quantity, int ItemLevel, string QualityKey,
    string Location, string? SlotKey, short? GridX, short? GridY, IReadOnlyList<RolledAffix> RolledAffixes);
public sealed record RolledAffix(string AffixRowKey, IReadOnlyList<RolledModifier> Modifiers);
public sealed record RolledModifier(string StatKey, string OperationKey, double StatValue);
