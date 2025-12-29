using UserService.Api.Requests;
using UserService.Api.Responses;

namespace UserService.Api.Services.Interfaces;

public interface IAuthService
{
    Task<TokenResponse> LoginAsync(LoginRequest request);
    Task<TokenResponse> RegisterCustomerAsync(CustomerRegisterRequest request);
    Task<TokenResponse> RegisterProviderAsync(ProviderRegisterRequest request);
    Task LogoutAsync(string token);
    Task<bool> CheckUsernameExistsAsync(string username);
    Task<bool> CheckEmailExistsAsync(string email);
}