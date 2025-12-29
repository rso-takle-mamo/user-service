using Microsoft.EntityFrameworkCore;
using UserService.Database.Entities;

namespace UserService.Database.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User?> Get(Guid id);
    Task Create(User user);
    Task<User?> UpdateAsync(User user);
    Task<bool> DeleteAsync(Guid id);
    Task<User?> GetByUsername(string username);
    Task<bool> UsernameExists(string username);
    Task<bool> UsernameExistsExcept(Guid userId, string username);
    Task<User?> GetByEmail(string email);
    Task<bool> EmailExists(string email);
    Task<bool> EmailExistsExcept(Guid userId, string email);
    Task<bool> VerifyPassword(string username, string password);
}