using Microsoft.EntityFrameworkCore;
using SubscriptionsService.Models.Configurations;
using SubscriptionsService.Models.Entities;

namespace SubscriptionsService.Models;

public class Context : DbContext
{
    public DbSet<ApplicationEntity> Applications { get; set; }
    public DbSet<SubscriptionEntity> Subscriptions { get; set; }
    public DbSet<DemoPaymentEntity> DemoPayments { get; set; }

    public Context(DbContextOptions<Context> options) : base(options) {}

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfiguration(new ApplicationConfiguration());
        builder.ApplyConfiguration(new SubscriptionConfiguration());
        builder.Entity<DemoPaymentEntity>().HasKey(payment => payment.PaymentId);
    }
}
