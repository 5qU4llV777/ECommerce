using CatalogService.Models;
using System.Threading.Tasks;

namespace CatalogService.Services
{
    public interface IAuthService
    {
        Task<AuthResponse> LoginAsync(LoginRequest request);
        Task<AuthResponse> RegisterAsync(RegisterRequest request);
        string GenerateJwtToken(User user);
    }
}