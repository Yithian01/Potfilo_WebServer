using System.Text.Json;

namespace Potfilo.Web.Models.Characters;

public sealed record CharacterPreviewResponse(Guid CharacterId, string DisplayName, string PreviewKey,
    JsonElement Appearance, IReadOnlyList<PreviewEquipment> Equipment);

public sealed record PreviewEquipment(string SlotKey, string DefinitionKey, bool TwoHanded);
