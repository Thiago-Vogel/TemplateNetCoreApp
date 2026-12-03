using AppCore.Models;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.DataTypes
{
    public class EF_SqlServerContext : EF_Context
    {
        public const string InitialMigrationId = "20261202171207_CreateSqlServerDatabase";

        public EF_SqlServerContext(DbContextOptions<EF_SqlServerContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Entidade>().Property(entity => entity.Id).UseIdentityColumn(1, 1);
        }
    }
}
