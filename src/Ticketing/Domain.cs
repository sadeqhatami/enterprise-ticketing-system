namespace Ticketing;
public enum TicketStatus { Open, InProgress, Resolved }
public enum Role { Customer, Agent, Admin }
public sealed class Ticket
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string CustomerId { get; set; } = "";
    public string Subject { get; set; } = "";
    public TicketStatus Status { get; set; }
    public string? AssignedTo { get; set; }
    public int Version { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<TicketEvent> Events { get; set; } = [];
}
public sealed class TicketEvent
{
    public long Id { get; set; }
    public Guid TicketId { get; set; }
    public string ActorId { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Detail { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public record CreateTicket(string Subject, string Description);
public record AddComment(string Message, int Version);
public record ChangeStatus(TicketStatus Status, int Version);
public record AssignTicket(int Version);
public static class TicketRules
{
    public static bool CanView(Ticket ticket,string actorId,Role role) => role != Role.Customer || ticket.CustomerId == actorId;
    public static bool CanChange(Ticket ticket,string actorId,Role role,TicketStatus next) =>
        (role == Role.Admin || role == Role.Agent && ticket.AssignedTo == actorId) && ((ticket.Status,next) switch
        {
            (TicketStatus.Open,TicketStatus.InProgress) => true,
            (TicketStatus.InProgress,TicketStatus.Resolved) => true,
            (TicketStatus.Resolved,TicketStatus.Open) => true,
            _ => false
        });
    public static bool CanAssign(Ticket ticket, string actorId, Role role) =>
        ticket.Status != TicketStatus.Resolved && (role == Role.Admin || role == Role.Agent && (ticket.AssignedTo == null || ticket.AssignedTo == actorId));
}
