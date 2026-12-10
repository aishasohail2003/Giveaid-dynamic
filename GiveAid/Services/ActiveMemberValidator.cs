using System.Security.Claims;
using GiveAid.Web.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Web.Services;

/// <summary>
/// Cookie validation hook. A signed-in cookie is only trusted while the
/// matching member still exists, is active and still has the expected role.
/// This also makes an admin logout from another browser take effect at once.
/// </summary>
public sealed class ActiveMemberValidator(AppDbContext db)
{
    public async Task ValidateAsync(CookieValidatePrincipalContext context, string scheme)
    {
        var expectedRole = scheme == "AdminScheme" ? "Admin" : "User";

        if (!int.TryParse(context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var memberId))
        {
            context.RejectPrincipal();
            return;
        }

        var member = await db.Members.AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == memberId);

        if (member is null || !member.IsActive ||
            !string.Equals(member.Role, expectedRole, StringComparison.OrdinalIgnoreCase))
        {
            context.RejectPrincipal();
        }
    }
}
