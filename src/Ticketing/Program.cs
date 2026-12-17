using System.Security.Claims;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Ticketing;
var builder = WebApplication.CreateBuilder(args);
var keys = new[]{"customer-a","customer-b","agent","admin"}.Select(id => builder.Configuration[$"DemoKeys:{id}"]).ToArray();
if (keys.Any(x => string.IsNullOrWhiteSpace(x) || x.Length < 24) || keys.Distinct().Count() != keys.Length)
    throw new InvalidOperationException("Configure four distinct demo keys of at least 24 characters.");
builder.Services.AddDbContext<TicketDb>(options => options.UseSqlite(builder.Configuration.GetConnectionString("Tickets") ?? "Data Source=tickets.db"));
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues:false)));
builder.Services.AddAuthentication("Demo").AddScheme<AuthenticationSchemeOptions,DemoAuth>("Demo",_=>{});
builder.Services.AddAuthorization();
var app = builder.Build();
using (var scope=app.Services.CreateScope()) await scope.ServiceProvider.GetRequiredService<TicketDb>().Database.EnsureCreatedAsync();
app.UseAuthentication(); app.UseAuthorization();
app.MapGet("/health",()=>Results.Ok(new {status="running"}));
var api=app.MapGroup("/tickets").RequireAuthorization();
api.MapPost("/",async (CreateTicket input,ClaimsPrincipal user,TicketDb db,CancellationToken ct) =>
{
    var (id,role)=Actor(user);
    if(role!=Role.Customer) return Results.Forbid();
    if(!Valid(input.Subject,120) || !Valid(input.Description,4000)) return Results.BadRequest(new {error="Subject (1-120) and description (1-4000) are required"});
    var ticket=new Ticket{CustomerId=id,Subject=input.Subject.Trim()};
    Record(ticket,id,"created",input.Description.Trim());
    db.Tickets.Add(ticket); await db.SaveChangesAsync(ct);
    return Results.Created($"/tickets/{ticket.Id}",View(ticket));
});
api.MapGet("/",async (ClaimsPrincipal user,TicketDb db,int? page,CancellationToken ct) =>
{
    var (id,role)=Actor(user); var index=Math.Clamp(page??1,1,100000);
    var query=db.Tickets.AsNoTracking().AsQueryable();
    if(role==Role.Customer) query=query.Where(x=>x.CustomerId==id);
    var rows=await query.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Skip((index-1)*25).Take(25).ToListAsync(ct);
    return Results.Ok(rows.Select(View));
});
api.MapGet("/{id:guid}",async (Guid id,ClaimsPrincipal user,TicketDb db,CancellationToken ct) =>
{
    var (actor,role)=Actor(user); var ticket=await db.Tickets.AsNoTracking().Include(x=>x.Events).FirstOrDefaultAsync(x=>x.Id==id,ct);
    if(ticket is null || !TicketRules.CanView(ticket,actor,role)) return Results.NotFound();
    return Results.Ok(new {ticket=View(ticket),history=ticket.Events.OrderBy(x=>x.Id).Select(x=>new {x.ActorId,x.Kind,x.Detail,x.CreatedAt})});
});
api.MapPost("/{id:guid}/comments",async (Guid id,AddComment input,ClaimsPrincipal user,TicketDb db,CancellationToken ct) =>
{
    var (actor,role)=Actor(user); var ticket=await db.Tickets.FindAsync(new object[] { id },ct);
    if(ticket is null || !TicketRules.CanView(ticket,actor,role)) return Results.NotFound();
    if(!Valid(input.Message,4000)) return Results.BadRequest(new {error="Comment must contain 1-4000 characters"});
    if(ticket.Status==TicketStatus.Resolved) return Results.Conflict(new {error="Resolved ticket is read-only"});
    if(ticket.Version!=input.Version) return Stale();
    Record(ticket,actor,"comment",input.Message.Trim()); return await Save(db,ticket,ct);
});
api.MapPost("/{id:guid}/assign",async (Guid id,AssignTicket input,ClaimsPrincipal user,TicketDb db,CancellationToken ct) =>
{
    var (actor,role)=Actor(user); var ticket=await db.Tickets.FindAsync(new object[] { id },ct);
    if(ticket is null || !TicketRules.CanView(ticket,actor,role)) return Results.NotFound();
    if(!TicketRules.CanAssign(ticket,actor,role)) return Results.Forbid();
    if(ticket.Version!=input.Version) return Stale();
    ticket.AssignedTo=actor; Record(ticket,actor,"assigned",actor); return await Save(db,ticket,ct);
});
api.MapPost("/{id:guid}/status",async (Guid id,ChangeStatus input,ClaimsPrincipal user,TicketDb db,CancellationToken ct) =>
{
    var (actor,role)=Actor(user); var ticket=await db.Tickets.FindAsync(new object[] { id },ct);
    if(ticket is null || !TicketRules.CanView(ticket,actor,role)) return Results.NotFound();
    if(!TicketRules.CanChange(ticket,actor,role,input.Status)) return Results.Forbid();
    if(ticket.Version!=input.Version) return Stale();
    var previous=ticket.Status; ticket.Status=input.Status;
    Record(ticket,actor,"status-changed",$"{previous} -> {input.Status}"); return await Save(db,ticket,ct);
});
app.Run();
static (string,Role) Actor(ClaimsPrincipal user)=>(user.FindFirstValue(ClaimTypes.NameIdentifier)!,Enum.Parse<Role>(user.FindFirstValue(ClaimTypes.Role)!));
static bool Valid(string? value,int limit)=>!string.IsNullOrWhiteSpace(value)&&value.Length<=limit;
static object View(Ticket x)=>new{x.Id,x.CustomerId,x.Subject,x.Status,x.AssignedTo,x.Version,x.CreatedAt};
static void Record(Ticket ticket,string actor,string kind,string detail)=>ticket.Events.Add(new TicketEvent{TicketId=ticket.Id,ActorId=actor,Kind=kind,Detail=detail});
static IResult Stale()=>Results.Conflict(new{error="Version conflict. Reload the ticket and retry."});
static async Task<IResult> Save(TicketDb db,Ticket ticket,CancellationToken ct)
{
    ticket.Version++;
    try { await db.SaveChangesAsync(ct); return Results.Ok(View(ticket)); }
    catch(DbUpdateConcurrencyException){return Stale();}
}
