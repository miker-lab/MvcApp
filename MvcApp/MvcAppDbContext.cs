using Microsoft.EntityFrameworkCore;
using MvcApp.Models.Domain;

namespace MvcApp
{
    public class MvcAppDbContext : DbContext
    {
        public MvcAppDbContext(DbContextOptions<MvcAppDbContext> options)
            : base(options) { }

        public DbSet<Users> Users { get; set; }
    }
}
