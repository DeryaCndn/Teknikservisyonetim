
using Microsoft.EntityFrameworkCore;
using Teknikservisyonetim.Models;

namespace Teknikservisyonetim.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Customer> Customers { get; set; }

        public DbSet<Device> Devices { get; set; }

        public DbSet<ServiceRecord> ServiceRecords { get; set; }
    }
}
