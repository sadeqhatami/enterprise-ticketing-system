using Microsoft.EntityFrameworkCore;
namespace Ticketing;
public sealed class TicketDb(DbContextOptions<TicketDb> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketEvent> Events => Set<TicketEvent>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var ticket = modelBuilder.Entity<Ticket>();
        ticket.Property(x => x.Version).IsConcurrencyToken();
        ticket.Property(x => x.Status).HasConversion<string>();
        ticket.HasIndex(x => new {x.CustomerId,x.CreatedAt});
        ticket.HasMany(x => x.Events).WithOne().HasForeignKey(x => x.TicketId);
        modelBuilder.Entity<TicketEvent>().HasIndex(x => new {x.TicketId,x.CreatedAt});
    }
}
