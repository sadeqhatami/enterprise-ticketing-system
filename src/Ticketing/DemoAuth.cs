using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
namespace Ticketing;
// Local-only authentication; replace with OIDC for real deployments.
public sealed class DemoAuth(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
    UrlEncoder encoder,IConfiguration config) : AuthenticationHandler<AuthenticationSchemeOptions>(options,logger,encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ",StringComparison.OrdinalIgnoreCase)) return Task.FromResult(AuthenticateResult.NoResult());
        var supplied = SHA256.HashData(Encoding.UTF8.GetBytes(header[7..].Trim()));
        foreach(var (id,role) in new[] {("customer-a",Role.Customer),("customer-b",Role.Customer),("agent",Role.Agent),("admin",Role.Admin)})
        {
            var key = config[$"DemoKeys:{id}"];
            if (string.IsNullOrEmpty(key)) continue;
            if (!CryptographicOperations.FixedTimeEquals(supplied,SHA256.HashData(Encoding.UTF8.GetBytes(key)))) continue;
            var claims = new[] {new Claim(ClaimTypes.NameIdentifier,id),new Claim(ClaimTypes.Role,role.ToString())};
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(claims,Scheme.Name)),Scheme.Name)));
        }
        return Task.FromResult(AuthenticateResult.Fail("Invalid demo key"));
    }
}
