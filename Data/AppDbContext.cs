using Mayday.Models;
using Microsoft.EntityFrameworkCore;

namespace Mayday.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<ServiceTicket> ServiceTickets => Set<ServiceTicket>();
    public DbSet<TicketNote> TicketNotes => Set<TicketNote>();
    public DbSet<TicketAttachment> TicketAttachments => Set<TicketAttachment>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();
    public DbSet<KanbanBoard> KanbanBoards => Set<KanbanBoard>();
    public DbSet<KanbanCard> KanbanCards => Set<KanbanCard>();
    public DbSet<KanbanTicketHistoryEntry> KanbanTicketHistoryEntries => Set<KanbanTicketHistoryEntry>();
    public DbSet<KnowledgeBaseItem> KnowledgeBaseItems => Set<KnowledgeBaseItem>();
    public DbSet<ManagedTag> ManagedTags => Set<ManagedTag>();
    public DbSet<DocumentTemplate> DocumentTemplates => Set<DocumentTemplate>();
    public DbSet<OnlineTicketInvite> OnlineTicketInvites => Set<OnlineTicketInvite>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>().HasIndex(x => x.PhoneNumber).IsUnique();
        modelBuilder.Entity<Employee>().HasIndex(x => x.Login).IsUnique();
        modelBuilder.Entity<ServiceTicket>().HasIndex(x => x.TicketCode).IsUnique();
        modelBuilder.Entity<KanbanBoard>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<KnowledgeBaseItem>().HasIndex(x => new { x.ParentId, x.Title });
        modelBuilder.Entity<ManagedTag>().HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<DocumentTemplate>().HasIndex(x => x.Slug).IsUnique();
        modelBuilder.Entity<OnlineTicketInvite>().HasIndex(x => x.Token).IsUnique();
        modelBuilder.Entity<KanbanTicketHistoryEntry>().ToTable("KanbanCardHistoryEntries");

        modelBuilder.Entity<ServiceTicket>()
            .HasOne(x => x.Customer)
            .WithMany(x => x.Tickets)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ServiceTicket>()
            .HasOne(x => x.OwnerEmployee)
            .WithMany(x => x.OwnedTickets)
            .HasForeignKey(x => x.OwnerEmployeeId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<KanbanCard>()
            .HasOne(x => x.KanbanBoard)
            .WithMany(x => x.Cards)
            .HasForeignKey(x => x.KanbanBoardId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<KanbanBoard>()
            .HasOne(x => x.OwnerEmployee)
            .WithMany()
            .HasForeignKey(x => x.OwnerEmployeeId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<KanbanCard>()
            .HasOne(x => x.ServiceTicket)
            .WithMany(x => x.KanbanCards)
            .HasForeignKey(x => x.ServiceTicketId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<KanbanCard>()
            .HasOne(x => x.LinkedServiceTicket)
            .WithMany()
            .HasForeignKey(x => x.LinkedServiceTicketId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<KanbanTicketHistoryEntry>()
            .HasOne(x => x.KanbanCard)
            .WithMany(x => x.HistoryEntries)
            .HasForeignKey(x => x.KanbanCardId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<KanbanTicketHistoryEntry>()
            .HasOne(x => x.ServiceTicket)
            .WithMany(x => x.KanbanHistoryEntries)
            .HasForeignKey(x => x.ServiceTicketId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<KnowledgeBaseItem>()
            .HasOne(x => x.Parent)
            .WithMany(x => x.Children)
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OnlineTicketInvite>()
            .HasOne(x => x.CreatedTicket)
            .WithMany()
            .HasForeignKey(x => x.CreatedTicketId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
