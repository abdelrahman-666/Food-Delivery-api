using Talabat.Api.Models.Entities;

namespace Talabat.Api.Services;

public interface ITokenService
{
    string CreateToken(User user);
}