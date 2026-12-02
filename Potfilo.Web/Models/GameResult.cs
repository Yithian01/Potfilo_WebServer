namespace Potfilo.Web.Models;

public sealed class GameResult
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public required string UserName { get; set; }
    public required string UserEmail { get; set; }
    public int Score { get; set; }
    public DateTimeOffset Date { get; set; }
}

public sealed record GameResultInput
{
    public int Id { get; init; }
    public required int UserId { get; init; }
    public required string UserName { get; init; }
    public required string UserEmail { get; init; }
    public required int Score { get; init; }
    public required DateTimeOffset Date { get; init; }
}
