using AppCore.Models;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.DataTypes
{
    public class EF_Context : DbContext
    {
        public EF_Context(DbContextOptions<EF_Context> options) : this((DbContextOptions)options)
        {
        }

        protected EF_Context(DbContextOptions options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var entidade = modelBuilder.Entity<Entidade>();
            entidade.ToTable("Entidades");
            entidade.HasKey(entity => entity.Id);
            entidade.Property(entity => entity.Id).ValueGeneratedOnAdd();
            entidade.Property(entity => entity.texto).IsRequired(false);
        }
    }
}
