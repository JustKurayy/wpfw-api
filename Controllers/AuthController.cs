using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WpfwApi.Data;
using WpfwApi.Dtos.Auth;
using WpfwApi.Security;

namespace WpfwApi.Controllers;

[ApiController]
[AllowAnonymous]
[Consumes("application/json")]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signIn,
    PortfolioDbContext database) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(CredentialsRequest request, CancellationToken cancellationToken)
    {
        var user = new IdentityUser { Email = request.Email, UserName = request.Email };
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        IdentityResult registration;
        try
        {
            registration = await users.CreateAsync(user, request.Password);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            ModelState.AddModelError(nameof(request.Email), "Er bestaat al een account met dit e-mailadres.");
            return ValidationProblem(ModelState);
        }

        if (!registration.Succeeded)
        {
            foreach (var error in registration.Errors)
            {
                ModelState.AddModelError(error.Code, error.Description);
            }

            return ValidationProblem(ModelState);
        }

        var assignment = await users.AddToRoleAsync(user, PortfolioAccess.Gast);
        if (!assignment.Succeeded)
        {
            return Problem("De gastrol kon niet worden toegekend.");
        }

        await transaction.CommitAsync(cancellationToken);
        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(CredentialsRequest request)
    {
        var result = await signIn.PasswordSignInAsync(
            request.Email, request.Password, isPersistent: false, lockoutOnFailure: true);

        return result.Succeeded ? Ok() : Unauthorized();
    }
}
