using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;

public class MyClaimsTransformation : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        ClaimsIdentity claimsIdentity = new ClaimsIdentity();
        var claimType = "realm_access";
        if (!principal.HasClaim(claim => claim.Type == claimType))
        {
            claimsIdentity.AddClaim(new Claim(claimType, "realm_access"));
        }

        var identity = principal.Identity as ClaimsIdentity;

        var realmAccessClaim = identity?.FindFirst("realm_access");
        if (realmAccessClaim != null)
        {
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true }; // Ignore case when deserializing JSON

            // Deserialize the realm_access JSON to extract the roles
            var realmAccess = JsonSerializer.Deserialize<RealmAccess>(
                realmAccessClaim.Value,
                options
            );

            if (realmAccess?.Roles != null)
            {
                foreach (var role in realmAccess.Roles)
                {
                    // Add each role as a Claim of type ClaimTypes.Role
                    claimsIdentity.AddClaim(new Claim(ClaimTypes.Role, role));
                }
            }
        }

        principal.AddIdentity(claimsIdentity);
        return Task.FromResult(principal);
    }

    public class RealmAccess
    {
        public List<string>? Roles { get; set; }
    } // one user can be assigned multiple roles
}
