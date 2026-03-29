using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Nytrova.Data;

namespace Nytrova;

public static class AuthEndpointsExtensions
{
    public static void MapNytrovaAccountEndpoints(this WebApplication app)
    {
        var account = app.MapGroup("/Account");

        account.MapPost("/SignIn", async Task<IResult> (
            HttpContext http,
            IAntiforgery antiforgery,
            SignInManager<ApplicationUser> signIn) =>
        {
            try
            {
                await antiforgery.ValidateRequestAsync(http);
            }
            catch
            {
                return Results.Redirect("/login?error=session");
            }

            if (!http.Request.HasFormContentType)
            {
                return Results.Redirect("/login?error=badrequest");
            }

            var form = await http.Request.ReadFormAsync();
            var email = form["Email"].ToString();
            var password = form["Password"].ToString();
            var rememberMe = form["RememberMe"].ToString().Equals("true", StringComparison.OrdinalIgnoreCase);
            var returnUrl = form["ReturnUrl"].ToString();

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            {
                return Results.Redirect($"/login?error=missing&ReturnUrl={Uri.EscapeDataString(returnUrl)}");
            }

            var result = await signIn.PasswordSignInAsync(email.Trim(), password, rememberMe, lockoutOnFailure: false);
            if (!result.Succeeded)
            {
                return Results.Redirect($"/login?error=invalid&ReturnUrl={Uri.EscapeDataString(returnUrl)}");
            }

            var target = SanitizeReturnUrl(returnUrl);
            return Results.Redirect(target);
        }).DisableAntiforgery();

        account.MapPost("/RegisterSubmit", async Task<IResult> (
            HttpContext http,
            IAntiforgery antiforgery,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signIn) =>
        {
            try
            {
                await antiforgery.ValidateRequestAsync(http);
            }
            catch
            {
                return Results.Redirect("/register?error=session");
            }

            if (!http.Request.HasFormContentType)
            {
                return Results.Redirect("/register?error=badrequest");
            }

            var form = await http.Request.ReadFormAsync();
            var email = form["Email"].ToString().Trim();
            var password = form["Password"].ToString();
            var confirm = form["ConfirmPassword"].ToString();

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            {
                return Results.Redirect("/register?error=missing");
            }

            if (password.Length < 6)
            {
                return Results.Redirect("/register?error=passwordshort");
            }

            if (!string.Equals(password, confirm, StringComparison.Ordinal))
            {
                return Results.Redirect("/register?error=mismatch");
            }

            var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
            var create = await userManager.CreateAsync(user, password);
            if (!create.Succeeded)
            {
                return Results.Redirect("/register?error=identity");
            }

            await userManager.AddToRoleAsync(user, "User");
            await signIn.SignInAsync(user, isPersistent: false);
            return Results.Redirect("/profile");
        }).DisableAntiforgery();
    }

    public static string SanitizeReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return "/dashboard";
        }

        var t = returnUrl.Trim();
        if (!Uri.IsWellFormedUriString(t, UriKind.Relative)
            || t.StartsWith("//", StringComparison.Ordinal)
            || t.Contains("://", StringComparison.Ordinal))
        {
            return "/dashboard";
        }

        return t;
    }
}
