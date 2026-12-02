using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Potfilo.Web.Data;
using Potfilo.Web.Models;

namespace Potfilo.Web.Controllers;

[ApiController]
[Route("api/Ranking")]
public sealed class RankingController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<List<GameResult>> List(CancellationToken cancellation) =>
        db.GameResults.AsNoTracking().OrderByDescending(row => row.Score).ThenBy(row => row.Id)
            .ToListAsync(cancellation);

    [HttpGet("{id:int}")]
    [ProducesResponseType<GameResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellation)
    {
        var row = await db.GameResults.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, cancellation);
        return new JsonResult(row);
    }

    [HttpPost]
    public async Task<bool> Create(GameResultInput input, CancellationToken cancellation)
    {
        db.GameResults.Add(new GameResult
        {
            UserId = input.UserId, UserName = input.UserName, UserEmail = input.UserEmail,
            Score = input.Score, Date = input.Date,
        });
        return await db.SaveChangesAsync(cancellation) > 0;
    }

    [HttpPut]
    public async Task<bool> Update(GameResultInput input, CancellationToken cancellation)
    {
        var row = await db.GameResults.Where(row => row.UserId == input.UserId)
            .OrderBy(row => row.Id).FirstOrDefaultAsync(cancellation);
        if (row is null)
            return false;

        row.UserEmail = input.UserEmail;
        row.Score = input.Score;
        row.Date = input.Date;
        return await db.SaveChangesAsync(cancellation) > 0;
    }

    [HttpDelete("{id:int}")]
    public async Task<bool> Delete(int id, CancellationToken cancellation) =>
        await db.GameResults.Where(row => row.Id == id).ExecuteDeleteAsync(cancellation) > 0;
}
