using Microsoft.EntityFrameworkCore;
using UserService.Api.Requests;
using UserService.Api.Responses;
using UserService.Api.Exceptions;
using UserService.Api.Events.User;
using UserService.Api.Events.Tenant;
using UserService.Database;
using UserService.Database.Entities;
using UserService.Database.Enums;
using UserService.Database.Repositories.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using UserService.Api.Services.Interfaces;

namespace UserService.Api.Services;

public class AuthService(IUserRepository userRepository, IJwtTokenService jwtTokenService, ISessionService sessionService, ITenantRepository tenantRepository, UserDbContext dbContext, ITransactionalEventPublisher eventPublisher)
    : IAuthService
{
    public async Task<TokenResponse> LoginAsync(LoginRequest request)
    {
        var user = await userRepository.GetByUsername(request.Username);
        if (user == null)
        {
            throw new NotFoundException("User",  request.Username);
        }
        
        var isValidPassword = await userRepository.VerifyPassword(request.Username, request.Password);
        if (!isValidPassword)
        {
            throw new AuthenticationException("login", "Invalid username or password");
        }
        
        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                await sessionService.InvalidateUserSessionsAsync(user.Id);
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });

        var token = jwtTokenService.GenerateToken(user, out var tokenJti);
        var expiresAt = DateTime.UtcNow.AddHours(24);

        await sessionService.CreateSessionAsync(user.Id, tokenJti, expiresAt);

        return new TokenResponse
        {
            AccessToken = token,
            ExpiresIn = expiresAt
        };
    }
    
    public async Task LogoutAsync(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            throw new ValidationException("Invalid token format");
        }

        var actualToken = token.StartsWith("Bearer ")
            ? token.Replace("Bearer ", "")
            : token;

        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var jsonToken = tokenHandler.ReadJwtToken(actualToken);
            var tokenJti = jsonToken.Id;

            if (!string.IsNullOrEmpty(tokenJti))
            {
                var invalidated = await sessionService.InvalidateSessionAsync(tokenJti);
                if (!invalidated)
                {
                    throw new DatabaseOperationException("invalidate", "Session", "Session not found or already invalidated");
                }
            }
            else
            {
                throw new ValidationException("Invalid token: missing JTI claim");
            }
        }
        catch (ValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new DatabaseOperationException("process", "Token", "Failed to process token during logout", ex);
        }
    }
    
    public async Task<TokenResponse> RegisterCustomerAsync(CustomerRegisterRequest request)
    {
        var usernameExists = await userRepository.UsernameExists(request.Username);
        if (usernameExists)
        {
            throw new ConflictException("username", "Username already exists");
        }

        var emailExists = await userRepository.EmailExists(request.Email);
        if (emailExists)
        {
            throw new ConflictException("email", "Email already exists");
        }

        var user = await eventPublisher.PublishEventsAfterCommitAsync(async () =>
        {
            var newUser = new User
            {
                Id = Guid.NewGuid(),
                Username = request.Username,
                Password = request.Password,
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email,
                Role = UserRole.Customer,
                TenantId = null,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await userRepository.Create(newUser);

            eventPublisher.AddUserEventToPending(new CustomerCreatedEvent
            {
                UserId = newUser.Id,
                Username = newUser.Username,
                FirstName = newUser.FirstName,
                LastName = newUser.LastName,
                Email = newUser.Email,
                Role = newUser.Role,
                TenantId = newUser.TenantId
            });

            return newUser;
        });

        var token = jwtTokenService.GenerateToken(user, out var tokenJti);
        var expiresAt = DateTime.UtcNow.AddHours(24);

        await sessionService.CreateSessionAsync(user.Id, tokenJti, expiresAt);

        return new TokenResponse
        {
            AccessToken = token,
            ExpiresIn = expiresAt
        };
    }
    
    public async Task<TokenResponse> RegisterProviderAsync(ProviderRegisterRequest request)
    {
        var usernameExists = await userRepository.UsernameExists(request.Username);
        if (usernameExists)
        {
            throw new ConflictException("username", "Username already exists");
        }

        var emailExists = await userRepository.EmailExists(request.Email);
        if (emailExists)
        {
            throw new ConflictException("email", "Email already exists");
        }

        var user = await eventPublisher.PublishEventsAfterCommitAsync(async () =>
        {
            var newUser = new User
            {
                Id = Guid.NewGuid(),
                Username = request.Username,
                Password = request.Password,
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email,
                Role = UserRole.Provider,
                TenantId = null,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await userRepository.Create(newUser);

            var tenant = new Tenant
            {
                Id = Guid.NewGuid(),
                OwnerId = newUser.Id,
                VatNumber = request.VatNumber,
                BusinessName = request.BusinessName,
                BusinessEmail = request.BusinessEmail,
                BusinessPhone = request.BusinessPhone,
                Address = request.Address,
                Description = request.Description,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await tenantRepository.CreateAsync(tenant);

            newUser.TenantId = tenant.Id;
            newUser.UpdatedAt = DateTime.UtcNow;
            await userRepository.UpdateAsync(newUser);

            // Send ProviderCreatedEvent with both user and tenant data for notification service
            // This eliminates race condition between user and tenant creation
            eventPublisher.AddProviderEventToPending(new ProviderCreatedEvent
            {
                // User data
                UserId = newUser.Id,
                Username = newUser.Username,
                FirstName = newUser.FirstName,
                LastName = newUser.LastName,
                Email = newUser.Email,
                Role = newUser.Role,

                // Tenant data
                TenantId = tenant.Id,
                OwnerId = tenant.OwnerId,
                VatNumber = tenant.VatNumber,
                BusinessName = tenant.BusinessName,
                BusinessEmail = tenant.BusinessEmail,
                BusinessPhone = tenant.BusinessPhone,
                Address = tenant.Address,
                Description = tenant.Description
            });

            // Send TenantCreatedEvent for other services (availability, booking, service-catalog)
            eventPublisher.AddTenantEventToPending(new TenantCreatedEvent
            {
                TenantId = tenant.Id,
                OwnerId = tenant.OwnerId,
                VatNumber = tenant.VatNumber,
                BusinessName = tenant.BusinessName,
                BusinessEmail = tenant.BusinessEmail,
                BusinessPhone = tenant.BusinessPhone,
                Address = tenant.Address,
                Description = tenant.Description
            });

            return newUser;
        });

        var token = jwtTokenService.GenerateToken(user, out var tokenJti);
        var expiresAt = DateTime.UtcNow.AddHours(24);

        await sessionService.CreateSessionAsync(user.Id, tokenJti, expiresAt);

        return new TokenResponse
        {
            AccessToken = token,
            ExpiresIn = expiresAt
        };
    }

    public async Task<bool> CheckUsernameExistsAsync(string username)
    {
        return await userRepository.UsernameExists(username);
    }

    public async Task<bool> CheckEmailExistsAsync(string email)
    {
        return await userRepository.EmailExists(email);
    }
}