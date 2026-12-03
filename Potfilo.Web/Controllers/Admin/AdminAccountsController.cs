using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Potfilo.Web.Data;
using Potfilo.Web.Models.Admin;
using Potfilo.Web.Models.Characters;

namespace Potfilo.Web.Controllers.Admin;

[ApiController]
[Authorize(Policy = "AdminOnly")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/admin/accounts")]
public sealed class AdminAccountsController(GameDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<AdminAccountResponse>>> GetAccounts(CancellationToken cancellation)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var adminAccountId))
            return Forbid();

        return await db.Accounts.AsNoTracking()
            .Where(account => account.AccountId != adminAccountId)
            .OrderBy(account => account.NormalizedLogin)
            .Select(account => new AdminAccountResponse(
                account.AccountId, account.LoginName, account.IsEnabled, account.CreatedAt, account.DeletedAt))
            .ToListAsync(cancellation);
    }

    [HttpGet("{accountId:guid}/characters")]
    public async Task<ActionResult<List<AdminCharacterResponse>>> GetCharacters(
        Guid accountId, CancellationToken cancellation)
    {
        if (!await db.Accounts.AnyAsync(account => account.AccountId == accountId, cancellation))
            return NotFound();

        return await (
            from character in CharactersFor(accountId)
            join characterClass in db.CharacterClasses on character.ClassKey equals characterClass.ClassKey
            orderby character.CreatedAt, character.CharacterId
            select new AdminCharacterResponse(
                character.CharacterId, character.AccountId, character.DisplayName, character.ClassKey,
                characterClass.DisplayName, character.Level, character.Experience, character.Revision,
                character.CreatedAt, character.LastPlayedAt, character.DeletedAt)
        ).ToListAsync(cancellation);
    }

    [HttpGet("{accountId:guid}/characters/{characterId:guid}/items")]
    public async Task<ActionResult<List<AdminCharacterItemResponse>>> GetCharacterItems(
        Guid accountId, Guid characterId, CancellationToken cancellation)
    {
        var character = CharactersFor(accountId).Where(row => row.CharacterId == characterId);
        if (!await character.AnyAsync(cancellation))
            return NotFound();

        return await (
            from item in db.CharacterItems.AsNoTracking()
            join owner in character on item.CharacterId equals owner.CharacterId
            join definition in db.ItemDefinitions on item.DefinitionKey equals definition.DefinitionKey
            orderby item.Location descending, item.SlotKey, item.GridY, item.GridX, item.ItemUid
            select new AdminCharacterItemResponse(
                item.ItemUid, item.DefinitionKey, definition.UeAssetKey, definition.RequiredLevel,
                definition.TwoHanded, definition.GridWidth, definition.GridHeight, item.Quantity,
                item.ItemLevel, item.QualityKey, item.Location, item.SlotKey, item.GridX, item.GridY,
                (
                    from affix in db.ItemAffixes
                    join affixDefinition in db.AffixDefinitions on affix.AffixRowKey equals affixDefinition.AffixKey
                    where affix.ItemUid == item.ItemUid
                    orderby affix.AffixNo
                    select new AdminItemAffixResponse(
                        affixDefinition.AffixKey, affixDefinition.AffixKind, affixDefinition.DisplayNameSource,
                        db.AffixModifiers
                            .Where(modifier => modifier.ItemUid == affix.ItemUid && modifier.AffixNo == affix.AffixNo)
                            .OrderBy(modifier => modifier.ModifierNo)
                            .Select(modifier => new AdminAffixModifierResponse(
                                modifier.StatKey, modifier.OperationKey, modifier.StatValue))
                            .ToList())
                ).ToList())
        ).ToListAsync(cancellation);
    }

    private IQueryable<Character> CharactersFor(Guid accountId) =>
        db.Characters.AsNoTracking().Where(character => character.AccountId == accountId);
}
