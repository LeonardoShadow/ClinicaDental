using System.Globalization;
using System.Security.Claims;
using ClinicaDental.Application.Abstractions.Security;
using ClinicaDental.Application.Security;
using ClinicaDental.Domain.Common;
using ClinicaDental.Domain.Enums;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;

namespace ClinicaDental.Web.Security;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthAndCultureEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapPost("/auth/login", HandleLoginAsync)
            .WithOrder(-1)
            .AllowAnonymous()
            .DisableAntiforgery(); // Validado explícitamente con IAntiforgery para respuesta 400 limpia.

        endpoints.MapPost("/auth/register", HandleRegisterAsync)
            .WithOrder(-1)
            .AllowAnonymous()
            .DisableAntiforgery();

        endpoints.MapPost("/auth/logout", HandleLogoutAsync)
            .WithOrder(-1)
            .AllowAnonymous()
            .DisableAntiforgery();

        endpoints.MapPost("/auth/switch-role", HandleSwitchRoleAsync)
            .WithOrder(-1)
            .RequireAuthorization()
            .DisableAntiforgery();

        endpoints.MapPost("/culture/set", HandleSetCultureAsync)
            .WithOrder(-1)
            .AllowAnonymous()
            .DisableAntiforgery();

        return endpoints;
    }

    private static async Task<IResult> HandleLoginAsync(
        HttpContext httpContext,
        IAntiforgery antiforgery,
        IAuthService authService,
        CancellationToken cancellationToken)
    {
        if (!await TryValidateAntiforgeryAsync(httpContext, antiforgery))
        {
            return Results.BadRequest("Token antifalsificación inválido o ausente.");
        }

        IFormCollection form = await httpContext.Request.ReadFormAsync(cancellationToken);
        string email = form["email"].ToString();
        string password = form["password"].ToString();
        string? returnUrl = form["returnUrl"].ToString();
        bool rememberMe = string.Equals(form["rememberMe"].ToString(), "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(form["rememberMe"].ToString(), "on", StringComparison.OrdinalIgnoreCase);

        RolCodigo? preferredRole = AuthClaimsPrincipalFactory.TryParseRoleDbValue(
            form["preferredRole"].ToString(),
            out RolCodigo parsedPreferred)
            ? parsedPreferred
            : null;

        OperationResult<AuthUserSession> result = await authService.LoginAsync(
            new LoginRequest(email, password, preferredRole),
            BuildAuditContext(httpContext),
            cancellationToken);

        string safeReturnUrl = IsSafeLocalUrl(returnUrl) ? returnUrl! : string.Empty;

        if (!result.Exitoso || result.Valor is null)
        {
            string code = Uri.EscapeDataString(result.CodigoError ?? "AUTH_INVALID_CREDENTIALS");
            string redirect = string.IsNullOrEmpty(safeReturnUrl)
                ? $"/auth/login?error={code}"
                : $"/auth/login?error={code}&returnUrl={Uri.EscapeDataString(safeReturnUrl)}";
            return Results.LocalRedirect(redirect);
        }

        await SignInSessionAsync(httpContext, result.Valor, rememberMe);
        AppendCultureCookie(httpContext, result.Valor.IdiomaPreferido);

        string targetUrl = !string.IsNullOrEmpty(safeReturnUrl) && !string.Equals(safeReturnUrl, "/", StringComparison.Ordinal)
            ? safeReturnUrl
            : SupportedCultures.GetDefaultHomeRoute(result.Valor.RolActivo);

        return Results.LocalRedirect(targetUrl);
    }

    private static async Task<IResult> HandleRegisterAsync(
        HttpContext httpContext,
        IAntiforgery antiforgery,
        IAuthService authService,
        CancellationToken cancellationToken)
    {
        if (!await TryValidateAntiforgeryAsync(httpContext, antiforgery))
        {
            return Results.BadRequest("Token antifalsificación inválido o ausente.");
        }

        IFormCollection form = await httpContext.Request.ReadFormAsync(cancellationToken);
        string email = form["email"].ToString();
        string password = form["password"].ToString();
        string confirmPassword = form["confirmPassword"].ToString();
        string nombres = form["nombres"].ToString();
        string apellidos = form["apellidos"].ToString();
        string fechaNacRaw = form["fechaNacimiento"].ToString();
        string? telefono = form["telefono"].ToString();
        string? documento = form["documentoIdentidad"].ToString();
        string? returnUrl = form["returnUrl"].ToString();

        string safeReturnUrl = IsSafeLocalUrl(returnUrl) ? returnUrl! : string.Empty;

        if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
        {
            return RedirectRegisterError("VALIDATION_PASSWORD_MISMATCH", safeReturnUrl);
        }

        if (!DateOnly.TryParseExact(fechaNacRaw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly fechaNacimiento))
        {
            return RedirectRegisterError("VALIDATION_BIRTHDATE", safeReturnUrl);
        }

        string currentCulture = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

        OperationResult<AuthUserSession> result = await authService.RegisterPacienteAsync(
            new RegisterPacienteRequest(
                Email: email,
                Password: password,
                Nombres: nombres,
                Apellidos: apellidos,
                FechaNacimiento: fechaNacimiento,
                Telefono: telefono,
                DocumentoIdentidad: documento,
                IdiomaPreferido: currentCulture),
            BuildAuditContext(httpContext),
            cancellationToken);

        if (!result.Exitoso || result.Valor is null)
        {
            return RedirectRegisterError(result.CodigoError ?? "REGISTER_FAILED", safeReturnUrl);
        }

        await SignInSessionAsync(httpContext, result.Valor, rememberMe: false);
        AppendCultureCookie(httpContext, result.Valor.IdiomaPreferido);

        string targetUrl = !string.IsNullOrEmpty(safeReturnUrl)
            ? safeReturnUrl
            : SupportedCultures.GetDefaultHomeRoute(result.Valor.RolActivo);

        return Results.LocalRedirect(targetUrl);
    }

    private static async Task<IResult> HandleLogoutAsync(
        HttpContext httpContext,
        IAntiforgery antiforgery,
        IAuthService authService,
        CancellationToken cancellationToken)
    {
        if (!await TryValidateAntiforgeryAsync(httpContext, antiforgery))
        {
            return Results.BadRequest("Token antifalsificación inválido o ausente.");
        }

        Guid? usuarioId = httpContext.User.GetUsuarioId();
        string? activeRole = httpContext.User.GetActiveRoleDbValue();

        if (usuarioId.HasValue)
        {
            await authService.LogoutAsync(
                usuarioId.Value,
                activeRole,
                BuildAuditContext(httpContext),
                cancellationToken);
        }

        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Results.LocalRedirect("/");
    }

    private static async Task<IResult> HandleSwitchRoleAsync(
        HttpContext httpContext,
        IAntiforgery antiforgery,
        IAuthService authService,
        CancellationToken cancellationToken)
    {
        if (!await TryValidateAntiforgeryAsync(httpContext, antiforgery))
        {
            return Results.BadRequest("Token antifalsificación inválido o ausente.");
        }

        Guid? usuarioId = httpContext.User.GetUsuarioId();
        if (!usuarioId.HasValue)
        {
            return Results.Challenge();
        }

        IFormCollection form = await httpContext.Request.ReadFormAsync(cancellationToken);
        string rawTargetRole = form["targetRole"].ToString();
        if (!AuthClaimsPrincipalFactory.TryParseRoleDbValue(rawTargetRole, out RolCodigo targetRole))
        {
            return Results.BadRequest("Rol destino inválido.");
        }

        OperationResult<AuthUserSession> result = await authService.SwitchActiveRoleAsync(
            usuarioId.Value,
            targetRole,
            BuildAuditContext(httpContext),
            cancellationToken);

        if (!result.Exitoso || result.Valor is null)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        await SignInSessionAsync(httpContext, result.Valor, rememberMe: false);
        string targetHome = SupportedCultures.GetDefaultHomeRoute(result.Valor.RolActivo);
        return Results.LocalRedirect(targetHome);
    }

    private static async Task<IResult> HandleSetCultureAsync(
        HttpContext httpContext,
        IAntiforgery antiforgery,
        IAuthService authService,
        CancellationToken cancellationToken)
    {
        if (!await TryValidateAntiforgeryAsync(httpContext, antiforgery))
        {
            return Results.BadRequest("Token antifalsificación inválido o ausente.");
        }

        IFormCollection form = await httpContext.Request.ReadFormAsync(cancellationToken);
        string culture = form["culture"].ToString();
        string? returnUrl = form["returnUrl"].ToString();

        if (!SupportedCultures.IsSupported(culture))
        {
            return Results.BadRequest("Idioma no soportado.");
        }

        string normalized = SupportedCultures.NormalizeOrDefault(culture);
        AppendCultureCookie(httpContext, normalized);

        Guid? usuarioId = httpContext.User.GetUsuarioId();
        if (usuarioId.HasValue)
        {
            await authService.UpdatePreferredLanguageAsync(
                usuarioId.Value,
                normalized,
                BuildAuditContext(httpContext),
                cancellationToken);
        }

        string safeReturnUrl = IsSafeLocalUrl(returnUrl) ? returnUrl! : "/";
        return Results.LocalRedirect(safeReturnUrl);
    }

    private static async Task<bool> TryValidateAntiforgeryAsync(
        HttpContext httpContext,
        IAntiforgery antiforgery)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(httpContext);
            return true;
        }
        catch (AntiforgeryValidationException)
        {
            return false;
        }
    }

    private static Task SignInSessionAsync(
        HttpContext httpContext,
        AuthUserSession session,
        bool rememberMe)
    {
        ClaimsPrincipal principal = AuthClaimsPrincipalFactory.CreatePrincipal(session);
        var properties = new AuthenticationProperties
        {
            IsPersistent = rememberMe,
            AllowRefresh = true,
            IssuedUtc = DateTimeOffset.UtcNow,
            ExpiresUtc = rememberMe
                ? DateTimeOffset.UtcNow.AddDays(7)
                : DateTimeOffset.UtcNow.AddHours(8)
        };

        return httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            properties);
    }

    private static void AppendCultureCookie(HttpContext httpContext, string normalizedCulture)
    {
        string cookieValue = CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(normalizedCulture));
        httpContext.Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            cookieValue,
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                Secure = httpContext.Request.IsHttps,
                IsEssential = true,
                Path = "/"
            });
    }

    private static AuditContext BuildAuditContext(HttpContext httpContext)
    {
        string? ip = httpContext.Connection.RemoteIpAddress?.ToString();
        string? userAgent = httpContext.Request.Headers.UserAgent.ToString();
        Guid correlationId = Guid.TryParse(httpContext.TraceIdentifier, out Guid parsed)
            ? parsed
            : Guid.NewGuid();

        return new AuditContext(
            UsuarioId: httpContext.User.GetUsuarioId(),
            RolActivo: httpContext.User.GetActiveRoleDbValue(),
            IpOrigen: ip,
            UserAgent: userAgent,
            CorrelacionId: correlationId);
    }

    private static IResult RedirectRegisterError(string errorCode, string safeReturnUrl)
    {
        string code = Uri.EscapeDataString(errorCode);
        string redirect = string.IsNullOrEmpty(safeReturnUrl)
            ? $"/auth/registro?error={code}"
            : $"/auth/registro?error={code}&returnUrl={Uri.EscapeDataString(safeReturnUrl)}";
        return Results.LocalRedirect(redirect);
    }

    public static bool IsSafeLocalUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        if (url[0] != '/')
        {
            return false;
        }

        if (url.Length > 1 && (url[1] == '/' || url[1] == '\\'))
        {
            return false;
        }

        return !url.Contains('\r', StringComparison.Ordinal)
            && !url.Contains('\n', StringComparison.Ordinal);
    }
}
