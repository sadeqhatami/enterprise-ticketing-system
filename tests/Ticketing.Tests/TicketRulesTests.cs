using Ticketing;
using Xunit;
public class TicketRulesTests
{
    [Fact] public void CustomersCannotReadOtherCustomersTickets() => Assert.False(TicketRules.CanView(new(){CustomerId="a"},"b",Role.Customer));
    [Fact] public void CustomerCanReadOwnTicket() => Assert.True(TicketRules.CanView(new(){CustomerId="a"},"a",Role.Customer));
    [Fact] public void UnassignedAgentCannotChangeStatus()=>Assert.False(TicketRules.CanChange(new(),"agent",Role.Agent,TicketStatus.InProgress));
    [Fact] public void AssignedAgentCanStartWork()=>Assert.True(TicketRules.CanChange(new(){AssignedTo="agent"},"agent",Role.Agent,TicketStatus.InProgress));
    [Fact] public void CannotSkipStatus()=>Assert.False(TicketRules.CanChange(new(),"admin",Role.Admin,TicketStatus.Resolved));
    [Fact] public void CustomerCannotAssign()=>Assert.False(TicketRules.CanAssign(new(),"a",Role.Customer));
    [Fact] public void AgentCannotTakeAnotherAgentsTicket()=>Assert.False(TicketRules.CanAssign(new(){AssignedTo="other"},"agent",Role.Agent));
}
