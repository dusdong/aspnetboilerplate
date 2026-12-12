using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace Abp
{
    public static class AbpInfrastructureDbContextConfigurer
    {
        public static void Configure(DbContextOptionsBuilder<AbpInfrastructureDbContext> builder, string connectionString)
        {
            builder.UseSqlServer(connectionString);
        }

        public static void Configure(DbContextOptionsBuilder<AbpInfrastructureDbContext> builder, DbConnection connection)
        {
            builder.UseSqlServer(connection);
        }
    }
}
