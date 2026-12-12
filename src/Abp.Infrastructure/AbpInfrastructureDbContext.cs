using Abp.EntityFrameworkCore;
using Abp.Infrastructure.BackgroundJob;
using Abp.Infrastructure.Settings;
using Microsoft.EntityFrameworkCore;

namespace Abp
{
    public class AbpInfrastructureDbContext : AbpDbContext
    {
        public virtual DbSet<Setting> Settings { get; set; }

        public virtual DbSet<BackgroundJobLog> BackgroundJobLogs { get; set; }

        public AbpInfrastructureDbContext(DbContextOptions<AbpInfrastructureDbContext> options) : base(options)
        {
        }

        // protected override void OnModelCreating(ModelBuilder modelBuilder)
        // {
        //     // Database.SetInitializer<AbpInfrastructureDbContext>(null);
        //     Database.EnsureCreated();
        //
        //     base.OnModelCreating(modelBuilder);
        // }
    }
}
