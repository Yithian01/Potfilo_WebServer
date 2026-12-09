using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Potfilo.Web.Data;
using Potfilo.Web.Models.Characters;
using Potfilo.Web.Models.Items;

namespace Potfilo.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/characters")]
public sealed class CharactersController(GameDbContext db) : ControllerBase
{
    private const int StartingLevel = 1;
    private const int MaxCharactersPerAccount = 4;
    private const string StarterSwordKey = "OneHandedSword_1";
    private const string HelmetSlot = "helmet";
    private const string LeftWeaponSlot = "left_weapon";
    private const string RightWeaponSlot = "right_weapon";

    [HttpGet]
    [ProducesResponseType<CharacterPreviewResponse[]>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<CharacterPreviewResponse>>> GetMyCharacters(CancellationToken cancellation)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        var activeCharacters = ActiveCharactersFor(accountId);
        var characters = await (
            from character in activeCharacters
            join characterClass in db.CharacterClasses on character.ClassKey equals characterClass.ClassKey
            orderby character.LastPlayedAt descending, character.CharacterId
            select new
            {
                character.CharacterId,
                character.DisplayName,
                character.Level,
                ClassName = characterClass.DisplayName,
            }
        ).ToArrayAsync(cancellation);

        if (characters.Length == 0)
            return Ok(Array.Empty<CharacterPreviewResponse>());

        var characterIds = characters.Select(character => character.CharacterId).ToArray();
        var equipment = await (
            from item in db.CharacterItems
            where characterIds.Contains(item.CharacterId) && item.Location == "equipped"
            where activeCharacters.Any(character => character.CharacterId == item.CharacterId)
            where item.SlotKey == LeftWeaponSlot || item.SlotKey == RightWeaponSlot || item.SlotKey == HelmetSlot
            join definition in db.ItemDefinitions on item.DefinitionKey equals definition.DefinitionKey
            orderby item.SlotKey
            select new
            {
                item.CharacterId,
                item.SlotKey,
                item.DefinitionKey,
                definition.TwoHanded,
            }
        ).ToListAsync(cancellation);
        var equipmentByCharacter = equipment.ToLookup(item => item.CharacterId,
            item => new PreviewEquipment(ToUnrealSlot(item.SlotKey), item.DefinitionKey, item.TwoHanded));

        var roster = new List<CharacterPreviewResponse>(characters.Length);
        for (var index = 0; index < characters.Length; index++)
        {
            var character = characters[index];
            roster.Add(new CharacterPreviewResponse(character.CharacterId, character.DisplayName,
                character.Level, character.ClassName, equipmentByCharacter[character.CharacterId].ToArray()));
        }

        return Ok(roster);
    }

    [HttpGet("{characterId:guid}/ingame-data")]
    [ProducesResponseType<CharacterInGameDataResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CharacterInGameDataResponse>> GetInGameData(
        Guid characterId, CancellationToken cancellation)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        // Read the character, placements and rolled values from one SQLite snapshot.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var character = await ActiveCharactersFor(accountId).AsNoTracking()
            .Where(character => character.CharacterId == characterId)
            .SingleOrDefaultAsync(cancellation);
        if (character is null)
            return NotFound();

        var state = await db.Set<CharacterPlayState>().AsNoTracking()
            .SingleOrDefaultAsync(row => row.CharacterId == characterId, cancellation);
        var items = await db.CharacterItems.AsNoTracking()
            .Where(item => item.CharacterId == characterId)
            .OrderBy(item => item.ItemUid)
            .Select(item => new OwnedItem(item.ItemUid, item.DefinitionKey, item.Quantity, item.ItemLevel,
                item.QualityKey, item.Location, item.SlotKey, item.GridX, item.GridY,
                item.Affixes.OrderBy(affix => affix.AffixNo)
                    .Select(affix => new RolledAffix(affix.AffixRowKey,
                        affix.Modifiers.OrderBy(modifier => modifier.ModifierNo)
                            .Select(modifier => new RolledModifier(modifier.StatKey, modifier.OperationKey,
                                modifier.StatValue)).ToList())).ToList()))
            .ToListAsync(cancellation);
        await transaction.CommitAsync(cancellation);

        return Ok(new CharacterInGameDataResponse(character.CharacterId, character.DisplayName, character.ClassKey,
            character.Level, character.Experience, new InvestedAttributes(state?.InvestedStrength ?? 0,
                state?.InvestedDexterity ?? 0, state?.InvestedVitality ?? 0, state?.InvestedIntelligence ?? 0),
            new CurrentResources(state?.CurrentHp, state?.CurrentMana, state?.CurrentStamina), items));
    }

    [HttpPost]
    [ProducesResponseType<CharacterPreviewResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<CharacterPreviewResponse>> CreateCharacter(
        CreateCharacterRequest request, CancellationToken cancellation)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var className = await db.CharacterClasses
            .Where(row => row.ClassKey == request.ClassKey)
            .Select(row => row.DisplayName)
            .SingleOrDefaultAsync(cancellation);
        if (className is null)
        {
            ModelState.AddModelError(nameof(request.ClassKey), "Unknown character class.");
            return UnprocessableEntity(new ValidationProblemDetails(ModelState)
            {
                Status = StatusCodes.Status422UnprocessableEntity,
            });
        }

        // Recheck inside the write transaction so withdrawal and creation cannot cross.
        if (!await db.Accounts.AnyAsync(account => account.AccountId == accountId &&
            account.IsEnabled && account.DeletedAt == null, cancellation))
            return Forbid();

        var characterCount = await ActiveCharactersFor(accountId).CountAsync(cancellation);
        if (characterCount >= MaxCharactersPerAccount)
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Character limit reached.",
                detail: $"An account can have up to {MaxCharactersPerAccount} characters.");

        var starterAvailable = await (
            from definition in db.ItemDefinitions
            where definition.DefinitionKey == StarterSwordKey && !definition.TwoHanded
                  && definition.RequiredLevel <= StartingLevel
            join slot in db.DefinitionSlots on definition.DefinitionKey equals slot.DefinitionKey
            where slot.SlotKey == RightWeaponSlot
            select definition.DefinitionKey
        ).AnyAsync(cancellation);

        if (!starterAvailable)
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Starter character data is unavailable.");

        var character = new Character
        {
            CharacterId = Guid.NewGuid(),
            AccountId = accountId,
            ClassKey = request.ClassKey,
            DisplayName = request.DisplayName,
            Level = StartingLevel,
        };
        db.Characters.Add(character);
        db.CharacterItems.Add(new CharacterItem
        {
            ItemUid = Guid.NewGuid(),
            CharacterId = character.CharacterId,
            DefinitionKey = StarterSwordKey,
            Quantity = 1,
            ItemLevel = StartingLevel,
            QualityKey = "Normal",
            Location = "equipped",
            SlotKey = RightWeaponSlot,
        });
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);

        var equipment = new PreviewEquipment(ToUnrealSlot(RightWeaponSlot), StarterSwordKey, TwoHanded: false);
        var response = new CharacterPreviewResponse(character.CharacterId, character.DisplayName,
            character.Level, className, [equipment]);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpDelete("{characterId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCharacter(Guid characterId, CancellationToken cancellation)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
            return Unauthorized();

        var deletedAt = DateTime.UtcNow;
        var updated = await ActiveCharactersFor(accountId)
            .Where(character => character.CharacterId == characterId)
            .Where(character => db.Accounts.Any(account => account.AccountId == character.AccountId &&
                account.IsEnabled && account.DeletedAt == null))
            .ExecuteUpdateAsync(update => update.SetProperty(character => character.DeletedAt, deletedAt), cancellation);

        return updated > 0 ? NoContent() : NotFound();
    }

    private static UnrealEquipmentSlot ToUnrealSlot(string? slotKey) => slotKey switch
    {
        HelmetSlot => UnrealEquipmentSlot.Helmet,
        LeftWeaponSlot => UnrealEquipmentSlot.LeftWeapon,
        RightWeaponSlot => UnrealEquipmentSlot.RightWeapon,
        _ => throw new InvalidOperationException($"Unsupported character preview slot: '{slotKey}'."),
    };

    private IQueryable<Character> ActiveCharactersFor(Guid accountId) =>
        db.Characters.Where(character => character.AccountId == accountId && character.DeletedAt == null);
}
