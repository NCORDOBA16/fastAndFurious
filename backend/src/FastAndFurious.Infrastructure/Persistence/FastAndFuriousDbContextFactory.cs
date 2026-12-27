using FastAndFurious.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FastAndFurious.Infrastructure.Persistence;

public sealed class FastAndFuriousDbContextFactory : IDesignTimeDbContextFactory<FastAndFuriousDbContext>
{
    public FastAndFuriousDbContext CreateDbContext(string[] args)
    {
        var connectionString = AesGcmConnectionStringProtector.DecryptFromEnvironment();

        var options = new DbContextOptionsBuilder<FastAndFuriousDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new FastAndFuriousDbContext(options);
    }
}
