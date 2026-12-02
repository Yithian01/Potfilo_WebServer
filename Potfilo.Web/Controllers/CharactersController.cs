using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Potfilo.Web.Data;
using Potfilo.Web.Models.Characters;

namespace Potfilo.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/characters")]
public sealed class CharactersController(GameDbContext db) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<CharacterPreviewResponse[]>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<CharacterPreviewResponse>>> GetMyCharacters(CancellationToken cancellation)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        var previewEquipment =
            from item in db.CharacterItems
            join definition in db.ItemDefinitions on item.DefinitionKey equals definition.DefinitionKey
            where item.Location == "equipped" &&
                  (item.SlotKey == "left_weapon" || item.SlotKey == "right_weapon" || item.SlotKey == "helmet")
            select new { item.CharacterId, item.SlotKey, item.DefinitionKey, definition.TwoHanded };

        var rows = await (
            from character in db.Characters
            where character.AccountId == accountId && character.DeletedAt == null
            join characterClass in db.CharacterClasses on character.ClassKey equals characterClass.ClassKey
            join item in previewEquipment on character.CharacterId equals item.CharacterId into equipment
            from item in equipment.DefaultIfEmpty()
            orderby character.LastPlayedAt descending, character.CharacterId, item.SlotKey
            select new
            {
                character.CharacterId,
                character.DisplayName,
                characterClass.PreviewKey,
                character.AppearanceJson,
                item.SlotKey,
                DefinitionKey = (string?)item.DefinitionKey,
                TwoHanded = (bool?)item.TwoHanded,
            }).ToListAsync(cancellation);

        var roster = rows.GroupBy(row => row.CharacterId).Select(group =>
        {
            var character = group.First();
            var equipment = group
                .Where(row => row.SlotKey is not null && row.DefinitionKey is not null)
                .Select(row => new PreviewEquipment(row.SlotKey!, row.DefinitionKey!, row.TwoHanded == true))
                .ToArray();
            return new CharacterPreviewResponse(character.CharacterId, character.DisplayName, character.PreviewKey,
                JsonSerializer.Deserialize<JsonElement>(character.AppearanceJson), equipment);
        }).ToList();

        return Ok(roster);
    }
}
