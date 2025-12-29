using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using UserService.Api.Requests;
using UserService.Api.Services.Interfaces;

namespace UserService.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService authService, IVatValidationService vatValidationService) : ControllerBase
{
    /// <summary>
    /// Register a new customer account
    /// </summary>
    /// <param name="request">The customer registration details</param>
    /// <returns>JWT token for authentication</returns>
    [HttpPost("register/customer")]
    public async Task<IActionResult> RegisterCustomer([FromBody] CustomerRegisterRequest request)
    {
        var response = await authService.RegisterCustomerAsync(request);
        return Ok(response);
    }

    /// <summary>
    /// Register a new provider account with tenant information
    /// </summary>
    /// <param name="request">The provider registration details including business information</param>
    /// <returns>JWT token for authentication</returns>
    [HttpPost("register/provider")]
    public async Task<IActionResult> RegisterProvider([FromBody] ProviderRegisterRequest request)
    {
        var response = await authService.RegisterProviderAsync(request);
        return Ok(response);
    }
    
    /// <summary>
    /// Validate a VAT number and retrieve company information
    /// </summary>
    /// <param name="vatNumber">The VAT number to validate</param>
    /// <returns>Company information if VAT is valid</returns>
    [HttpGet("tenants/check-vat")]
    public async Task<IActionResult> CheckVat([FromQuery] string vatNumber)
    {
        if (string.IsNullOrWhiteSpace(vatNumber))
        {
            return BadRequest(new { message = "VAT number is required" });
        }

        var result = await vatValidationService.ValidateVatAsync(vatNumber);

        if (!result.IsValid)
        {
            return BadRequest(new { message = "Invalid VAT number" });
        }

        return Ok(result);
    }

    /// <summary>
    /// Check if a username already exists
    /// </summary>
    /// <param name="username">The username to check</param>
    /// <returns>True if username exists, false otherwise</returns>
    [HttpGet("check-username")]
    public async Task<IActionResult> CheckUsername([FromQuery] string username)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return BadRequest(new { message = "Username is required" });
        }

        var exists = await authService.CheckUsernameExistsAsync(username);
        return Ok(new { exists });
    }

    /// <summary>
    /// Check if an email already exists
    /// </summary>
    /// <param name="email">The email to check</param>
    /// <returns>True if email exists, false otherwise</returns>
    [HttpGet("check-email")]
    public async Task<IActionResult> CheckEmail([FromQuery] string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return BadRequest(new { message = "Email is required" });
        }

        var exists = await authService.CheckEmailExistsAsync(email);
        return Ok(new { exists });
    }

    /// <summary>
    /// Authenticate user and return JWT token
    /// </summary>
    /// <param name="request">User login credentials</param>
    /// <returns>JWT token for authentication</returns>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var response = await authService.LoginAsync(request);
        return Ok(response);
    }

    /// <summary>
    /// Logout user and invalidate the current session
    /// </summary>
    /// <returns>Success message</returns>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var authorizationHeader = Request.Headers.Authorization.ToString();
        await authService.LogoutAsync(authorizationHeader);
        return Ok(new { message = "Logout successful" });
    }
}