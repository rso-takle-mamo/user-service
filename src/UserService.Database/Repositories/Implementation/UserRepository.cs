using System.Security.Cryptography;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.EntityFrameworkCore;
using UserService.Database.Entities;
using UserService.Database.Repositories.Interfaces;

namespace UserService.Database.Repositories.Implementation;

internal class UserRepository(UserDbContext context) : IUserRepository
{
    public async Task<User?> Get(Guid id)
    {
        return await context.Users
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task Create(User user)
    {
        user.Password = HashPassword(user.Password);
        user.CreatedAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;

        await context.Users.AddAsync(user);
        await context.SaveChangesAsync();
    }

    public async Task<User?> GetByUsername(string username)
    {
        return await context.Users
            .FirstOrDefaultAsync(u => u.Username == username);
    }

    public async Task<bool> UsernameExists(string username)
    {
        return await context.Users.AnyAsync(u => u.Username == username);
    }

    public async Task<bool> UsernameExistsExcept(Guid userId, string username)
    {
        return await context.Users.AnyAsync(u => u.Username == username && u.Id != userId);
    }

    public async Task<User?> GetByEmail(string email)
    {
        return await context.Users
            .FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<bool> EmailExists(string email)
    {
        return await context.Users.AnyAsync(u => u.Email == email);
    }

    public async Task<bool> EmailExistsExcept(Guid userId, string email)
    {
        return await context.Users.AnyAsync(u => u.Email == email && u.Id != userId);
    }

    public async Task<bool> VerifyPassword(string username, string password)
    {
        var user = await GetByUsername(username);
        if (user == null) return false;

        var passwordParts = user.Password.Split('|');
        if (passwordParts.Length != 2) return false;

        var salt = Convert.FromBase64String(passwordParts[0]);
        var storedHash = passwordParts[1];

        var computedHash = Convert.ToBase64String(KeyDerivation.Pbkdf2(
            password: password,
            salt: salt,
            prf: KeyDerivationPrf.HMACSHA256,
            iterationCount: 100000,
            numBytesRequested: 256 / 8));

        return computedHash == storedHash;
    }

    public async Task<User?> UpdateAsync(User user)
    {
        var existingUser = await context.Users.FirstOrDefaultAsync(u => u.Id == user.Id);
        if (existingUser == null) return null;

        existingUser.Username = user.Username;
        existingUser.FirstName = user.FirstName;
        existingUser.LastName = user.LastName;
        existingUser.Email = user.Email;
        existingUser.TenantId = user.TenantId;
        existingUser.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();
        return existingUser;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user == null) return false;

        context.Users.Remove(user);
        await context.SaveChangesAsync();
        return true;
    }
    
    private string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(128 / 8);

        var hashed = Convert.ToBase64String(KeyDerivation.Pbkdf2(
            password: password,
            salt: salt,
            prf: KeyDerivationPrf.HMACSHA256,
            iterationCount: 100000,
            numBytesRequested: 256 / 8));

        return $"{Convert.ToBase64String(salt)}|{hashed}";
    }
}