namespace Potfilo.Web.Models.Characters;

public sealed record CharacterPreviewResponse(Guid CharacterId, string DisplayName, int Level, string ClassName,
    IReadOnlyList<PreviewEquipment> Equipment);

public sealed record PreviewEquipment(UnrealEquipmentSlot SlotKey, string DefinitionKey, bool TwoHanded);
