using Microsoft.EntityFrameworkCore;
using Potfilo.Web.Models;

namespace Potfilo.Web.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<GameResult> GameResults => Set<GameResult>();
}
