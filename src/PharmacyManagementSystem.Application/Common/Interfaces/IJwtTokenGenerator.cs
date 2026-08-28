using PharmacyManagementSystem.Domain.Entities;

namespace PharmacyManagementSystem.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAt) GenerateToken(ApplicationUser user, IList<string> roles);
}
