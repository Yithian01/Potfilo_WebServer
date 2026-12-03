namespace Potfilo.Web.Models.Admin;

public sealed record AdminAccountResponse(
    Guid AccountId, string LoginName, bool IsEnabled, DateTime CreatedAt, DateTime? DeletedAt);

public sealed record AdminCharacterResponse(
    Guid CharacterId, Guid AccountId, string DisplayName, string ClassKey, string ClassName, int Level,
    long Experience, long Revision, DateTime CreatedAt, DateTime? LastPlayedAt, DateTime? DeletedAt);

public sealed record AdminCharacterItemResponse(
    Guid ItemUid, string DefinitionKey, string UeAssetKey, int RequiredLevel, bool TwoHanded,
    short GridWidth, short GridHeight, int Quantity, int ItemLevel, string QualityKey,
    string Location, string? SlotKey, short? GridX, short? GridY, List<AdminItemAffixResponse> Affixes);

public sealed record AdminItemAffixResponse(
    string AffixKey, string AffixKind, string DisplayNameSource, List<AdminAffixModifierResponse> Modifiers);

public sealed record AdminAffixModifierResponse(string StatKey, string OperationKey, double StatValue);
