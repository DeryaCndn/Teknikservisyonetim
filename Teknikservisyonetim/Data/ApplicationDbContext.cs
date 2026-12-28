
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Teknikservisyonetim.Models;

namespace Teknikservisyonetim.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Customer> Customers { get; set; }

        public DbSet<Device> Devices { get; set; }

        public DbSet<ServiceRecord> ServiceRecords { get; set; }

        public DbSet<ExternalService> ExternalServices { get; set; }

        public DbSet<Payment> Payments { get; set; }

        public DbSet<PasswordResetCode> PasswordResetCodes { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>()
                .Ignore(u => u.PhoneNumber);
        }
    }
}
