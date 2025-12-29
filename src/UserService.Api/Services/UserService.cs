using UserService.Api.Requests;
using UserService.Api.Responses;
using UserService.Api.Extensions;
using UserService.Api.Exceptions;
using UserService.Api.Events.User;
using UserService.Api.Services.Interfaces;
using UserService.Database.Entities;
using UserService.Database.Enums;
using UserService.Database.Repositories.Interfaces;

namespace UserService.Api.Services;

public class UserService(
    IUserRepository userRepository,
    ITransactionalEventPublisher eventPublisher
) : IUserService
{
    public async Task<UserResponse> GetProfileAsync(Guid userId)
    {
        var user = await userRepository.Get(userId);
        return user == null ? throw new NotFoundException("User", userId) : user.ToResponse();
    }

    public async Task<UserResponse> UpdateProfileAsync(Guid userId, UpdateUserRequest request)
    {
        var user = await userRepository.Get(userId);
        if (user == null)
        {
            throw new NotFoundException("User", userId);
        }

        var hasUpdates = false;
        if (!string.IsNullOrEmpty(request.Username) && request.Username != user.Username)
        {
            if (await userRepository.UsernameExistsExcept(userId, request.Username))
            {
                throw new ConflictException("username", "Username already exists");
            }
            user.Username = request.Username;
            hasUpdates = true;
        }

        if (!string.IsNullOrEmpty(request.Email) && request.Email != user.Email)
        {
            if (await userRepository.EmailExistsExcept(userId, request.Email))
            {
                throw new ConflictException("email", "Email already exists");
            }
            user.Email = request.Email;
            hasUpdates = true;
        }

        // Note: TenantId cannot be updated through profile updates
        if (!string.IsNullOrEmpty(request.FirstName) && request.FirstName != user.FirstName)
        {
            user.FirstName = request.FirstName;
            hasUpdates = true;
        }

        if (!string.IsNullOrEmpty(request.LastName) && request.LastName != user.LastName)
        {
            user.LastName = request.LastName;
            hasUpdates = true;
        }

        if (!string.IsNullOrEmpty(request.Email) && request.Email != user.Email)
        {
            user.Email = request.Email;
            hasUpdates = true;
        }

        if (!hasUpdates) return user.ToResponse();

        return await eventPublisher.PublishEventsAfterCommitAsync(async () =>
        {
            user.UpdatedAt = DateTime.UtcNow;
            var updatedUser = await userRepository.UpdateAsync(user);

            if (updatedUser == null)
            {
                throw new DatabaseOperationException("update", "User", "Failed to update user profile");
            }

            eventPublisher.AddUserEventToPending(new UserUpdatedEvent
            {
                UserId = updatedUser.Id,
                Username = updatedUser.Username,
                FirstName = updatedUser.FirstName,
                LastName = updatedUser.LastName,
                Email = updatedUser.Email,
                Role = updatedUser.Role,
                TenantId = updatedUser.TenantId
            });

            return updatedUser.ToResponse();
        });
    }

    public async Task DeleteUserAsync(Guid userId)
    {
        await eventPublisher.PublishEventsAfterCommitAsync(async () =>
        {
            var user = await userRepository.Get(userId);
            if (user == null)
            {
                throw new NotFoundException("User", userId);
            }

            eventPublisher.AddUserEventToPending(new UserDeletedEvent
            {
                UserId = userId
            });

            var deleted = await userRepository.DeleteAsync(userId);
            if (!deleted)
            {
                throw new DatabaseOperationException("delete", "User", "Failed to delete user account");
            }
        });
    }
}