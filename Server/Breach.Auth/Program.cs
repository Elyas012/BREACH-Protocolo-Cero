using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

const string Stage = "breach-stage";
const string Google = "Google";
var builder = WebApplication.CreateBuilder(args);
var publicUrl = new Uri(builder.Configuration["Breach:PublicUrl"] ?? "https://localhost:7443");
if (publicUrl.Scheme != "https" || publicUrl.AbsolutePath != "/" || publicUrl.Query.Length != 0 || publicUrl.UserInfo.Length != 0)
    throw new InvalidOperationException("Breach:PublicUrl debe ser un origen HTTPS.");
byte[] encryptionKey = Convert.FromBase64String(builder.Configuration["Breach:TotpKey"] ??
    throw new InvalidOperationException("Configura Breach__TotpKey con 32 bytes aleatorios en Base64."));
if (encryptionKey.Length != 32) throw new InvalidOperationException("La clave TOTP debe tener 32 bytes.");
string dataDirectory = Path.GetFullPath(builder.Configuration["Breach:DataDirectory"] ?? "data");
Directory.CreateDirectory(dataDirectory);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 16_384);
builder.Services.AddDbContext<OperatorDatabase>(config =>
    config.UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = Path.Combine(dataDirectory, "operators.db") }.ToString()));
builder.Services.AddSingleton(new TotpVault(encryptionKey));
builder.Services.AddSingleton<DeviceFlows>();
builder.Services.AddIdentityCore<Operator>(options =>
{
    options.Password.RequiredLength = 15;
    options.Password.RequiredUniqueChars = 1;
    options.Password.RequireDigit = options.Password.RequireLowercase =
        options.Password.RequireUppercase = options.Password.RequireNonAlphanumeric = false;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_-";
}).AddEntityFrameworkStores<OperatorDatabase>().AddSignInManager();
builder.Services.Configure<PasswordHasherOptions>(options => options.IterationCount = 210_000);
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "__Host-BreachForm";
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.Path = "/";
});
string? clientId = builder.Configuration["Google:ClientId"];
string? clientSecret = builder.Configuration["Google:ClientSecret"];
bool googleEnabled = !string.IsNullOrWhiteSpace(clientId) && !string.IsNullOrWhiteSpace(clientSecret);
var authentication = builder.Services.AddAuthentication(Stage).AddCookie(Stage, options =>
{
    options.Cookie.Name = "__Host-BreachStage";
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.Path = "/";
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
    options.SlidingExpiration = false;
});
if (googleEnabled)
{
    authentication.AddOpenIdConnect(Google, options =>
    {
        options.Authority = "https://accounts.google.com";
        options.ClientId = clientId!;
        options.ClientSecret = clientSecret!;
        options.SignInScheme = Stage;
        options.ResponseType = "code";
        options.UsePkce = true;
        options.CallbackPath = "/signin-google";
        options.MapInboundClaims = false;
        options.SaveTokens = false;
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Events.OnTokenValidated = async context =>
        {
            if (context.Properties == null || !context.Properties.Items.TryGetValue("flow", out string? flow) || flow == null ||
                !context.HttpContext.RequestServices.GetRequiredService<DeviceFlows>().Active(flow))
            {
                context.Fail("El flujo expiró.");
                return;
            }
            string? subject = context.Principal?.FindFirstValue("sub");
            if (string.IsNullOrEmpty(subject)) { context.Fail("Identidad incompleta."); return; }

            var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<Operator>>();
            // Espacio de identidad reservado al emisor y sujeto de Google, separado de los alias locales.
            string key = "oidc_" + Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(subject))).ToLowerInvariant();
            Operator? user = await users.FindByNameAsync(key);
            if (user == null)
            {
                var created = new Operator { UserName = key, Alias = "Operador-" + key[5..13] };
                if ((await users.CreateAsync(created)).Succeeded) user = created;
                else user = await users.FindByNameAsync(key);
            }
            if (user == null) { context.Fail("No se pudo abrir la cuenta."); return; }
            context.Principal = StagePrincipal(user, flow);
        };
        options.Events.OnRemoteFailure = context =>
        {
            context.HandleResponse();
            context.Response.Redirect("/error");
            return Task.CompletedTask;
        };
    });
}

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(Ip(context), _ => Window(150, 60)));
    options.AddPolicy("credential", context =>
        RateLimitPartition.GetFixedWindowLimiter(Ip(context), _ => Window(20, 60)));
    options.AddPolicy("flow", context =>
        RateLimitPartition.GetFixedWindowLimiter(Ip(context), _ => Window(12, 60)));
    options.AddPolicy("totp", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? Ip(context), _ => Window(8, 300)));
});

var app = builder.Build();
using (var scope = app.Services.CreateScope())
    await scope.ServiceProvider.GetRequiredService<OperatorDatabase>().Database.EnsureCreatedAsync();
var dummyAccount = new Operator();
string dummyHash = new PasswordHasher<Operator>(Microsoft.Extensions.Options.Options.Create(
    new PasswordHasherOptions { IterationCount = 210_000 })).HashPassword(dummyAccount, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));

app.Use(async (context, next) =>
{
    if (!context.Request.IsHttps || !string.Equals(context.Request.Host.Value, publicUrl.Authority, StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = 400;
        return;
    }
    context.Response.Headers.CacheControl = "no-store";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; style-src 'unsafe-inline'; form-action 'self'; frame-ancestors 'none'; base-uri 'none'";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    await next();
});
app.UseAuthentication();
app.UseRateLimiter();

app.MapPost("/device/start", (DeviceFlows flows) =>
{
    if (flows.Start() is not { } flow) return Results.StatusCode(503);
    return Results.Json(new { flow = flow.Id, proof = flow.Proof, pin = flow.Pin, url = new Uri(publicUrl, "/access?flow=" + flow.Id).AbsoluteUri });
}).RequireRateLimiting("flow");

app.MapPost("/device/poll", (PollRequest request, DeviceFlows flows) =>
{
    if (request.Flow is not { Length: 32 } || request.Proof == null) return Results.BadRequest();
    var result = flows.Poll(request.Flow, request.Proof);
    if (!result.Found) return Results.NotFound();
    return Results.Json(new { ready = result.Alias != null, alias = result.Alias });
});

app.MapGet("/access", (string flow, HttpContext ctx, DeviceFlows flows, IAntiforgery antiforgery) =>
    flows.Active(flow) ? AccessPage(ctx, antiforgery, flow, googleEnabled) : Page("Acceso vencido", "Vuelve al juego y abre el acceso otra vez."));

app.MapPost("/local", async (HttpContext ctx, DeviceFlows flows, IAntiforgery antiforgery,
    UserManager<Operator> users, SignInManager<Operator> signIn, IPasswordHasher<Operator> hasher) =>
{
    if (!await ValidForm(ctx, antiforgery)) return Results.BadRequest();
    var form = await ctx.Request.ReadFormAsync();
    string flow = form["flow"].ToString(), alias = form["alias"].ToString().Trim(), password = form["password"].ToString();
    if (!flows.Active(flow)) return Page("Acceso vencido", "Vuelve al juego.");
    if (!flows.MatchPin(flow, form["pin"].ToString())) return AccessPage(ctx, antiforgery, flow, googleEnabled, "El código de enlace no coincide.");
    if (alias.Length is < 3 or > 20 || alias.StartsWith("oidc_", StringComparison.OrdinalIgnoreCase)
        || !alias.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-') || password.Length is < 15 or > 128)
        return AccessPage(ctx, antiforgery, flow, googleEnabled, "Usa un usuario de 3 a 20 caracteres y una clave de 15 a 128.");
    Operator? user;
    if (form["mode"] == "register")
    {
        user = new Operator { UserName = alias, Alias = alias };
        IdentityResult result;
        try { result = await users.CreateAsync(user, password); }
        catch (DbUpdateException) { result = IdentityResult.Failed(); }
        if (!result.Succeeded) return AccessPage(ctx, antiforgery, flow, googleEnabled, "No se pudo registrar ese usuario.");
    }
    else
    {
        user = await users.FindByNameAsync(alias);
        if (user == null)
            _ = hasher.VerifyHashedPassword(dummyAccount, dummyHash, password);
        if (user == null || !(await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true)).Succeeded)
            return AccessPage(ctx, antiforgery, flow, googleEnabled, "No se pudo iniciar sesión. Comprueba los datos o inténtalo más tarde.");
    }

    await ctx.SignInAsync(Stage, StagePrincipal(user, flow));
    return Results.Redirect("/factor?flow=" + flow);
}).RequireRateLimiting("credential");

app.MapPost("/google", async (HttpContext ctx, DeviceFlows flows, IAntiforgery antiforgery) =>
{
    if (!googleEnabled || !await ValidForm(ctx, antiforgery)) return Results.BadRequest();
    var form = await ctx.Request.ReadFormAsync();
    string flow = form["flow"].ToString();
    if (!flows.MatchPin(flow, form["pin"].ToString()))
        return AccessPage(ctx, antiforgery, flow, googleEnabled, "El código de enlace no coincide.");
    var properties = new AuthenticationProperties { RedirectUri = "/factor?flow=" + flow };
    properties.Items["flow"] = flow;
    return Results.Challenge(properties, [Google]);
}).RequireRateLimiting("credential");

app.MapGet("/factor", async (string flow, HttpContext ctx, DeviceFlows flows, OperatorDatabase db,
    TotpVault vault, IAntiforgery antiforgery) =>
{
    string? userId = StageUser(ctx, flow);
    if (userId == null || !flows.Active(flow)) return Results.Redirect("/access?flow=" + Uri.EscapeDataString(flow));
    var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId);
    if (user == null) return Results.NotFound();
    if (user.TotpSecret == null)
    {
        byte[] encrypted = vault.Encrypt(RandomNumberGenerator.GetBytes(20));
        await db.Users.Where(u => u.Id == userId && u.TotpSecret == null)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.TotpSecret, encrypted));
        user = await db.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
    }
    string? secret = user.LastTotpStep < 0 ? TotpVault.Display(vault.Decrypt(user.TotpSecret!)) : null;
    return FactorPage(ctx, antiforgery, flow, secret);
});

app.MapPost("/factor", async (HttpContext ctx, DeviceFlows flows, OperatorDatabase db, TotpVault vault, IAntiforgery antiforgery) =>
{
    if (!await ValidForm(ctx, antiforgery)) return Results.BadRequest();
    var form = await ctx.Request.ReadFormAsync();
    string flow = form["flow"].ToString();
    string? userId = StageUser(ctx, flow);
    if (userId == null || !flows.TrySecondFactor(flow)) return Page("Acceso vencido", "Vuelve al juego y abre otro acceso.");
    var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId);
    if (user?.TotpSecret == null) return Results.NotFound();

    byte[] secret = vault.Decrypt(user.TotpSecret);
    long? matched = TotpVault.Match(secret, form["code"].ToString().Trim(), DateTimeOffset.UtcNow);
    if (matched is { } step && await db.Users.Where(u => u.Id == userId && u.LastTotpStep < step)
        .ExecuteUpdateAsync(set => set.SetProperty(u => u.LastTotpStep, step)) == 1 && flows.Complete(flow, user.Alias))
    {
        await ctx.SignOutAsync(Stage);
        return Page("Identidad verificada", "Ya puedes volver a BREACH.");
    }

    return FactorPage(ctx, antiforgery, flow, user.LastTotpStep < 0 ? TotpVault.Display(secret) : null,
        "Código incorrecto o ya utilizado. Espera al código siguiente si acabas de usarlo.");
}).RequireRateLimiting("totp");

app.MapGet("/error", () => Page("Acceso externo interrumpido", "Vuelve al juego para iniciar un nuevo acceso."));
await app.RunAsync();

static string Ip(HttpContext context) => context.Connection.RemoteIpAddress?.MapToIPv6().ToString() ?? "unknown";
static FixedWindowRateLimiterOptions Window(int limit, int seconds) => new()
{
    PermitLimit = limit, Window = TimeSpan.FromSeconds(seconds), QueueLimit = 0, AutoReplenishment = true
};

static ClaimsPrincipal StagePrincipal(Operator user, string flow) => new(new ClaimsIdentity(
    [new Claim(ClaimTypes.NameIdentifier, user.Id), new Claim("breach-flow", flow)], Stage));

static string? StageUser(HttpContext context, string flow) =>
    context.User.FindFirstValue("breach-flow") == flow ? context.User.FindFirstValue(ClaimTypes.NameIdentifier) : null;

static async Task<bool> ValidForm(HttpContext ctx, IAntiforgery antiforgery)
    => ctx.Request.HasFormContentType && await antiforgery.IsRequestValidAsync(ctx);

static string E(string value) => WebUtility.HtmlEncode(value);
static string Hidden(HttpContext ctx, IAntiforgery antiforgery, string flow)
{
    var token = antiforgery.GetAndStoreTokens(ctx);
    return $"""<input type="hidden" name="{E(token.FormFieldName)}" value="{E(token.RequestToken!)}"><input type="hidden" name="flow" value="{E(flow)}">""";
}

static IResult AccessPage(HttpContext ctx, IAntiforgery antiforgery, string flow, bool google, string message = "")
{
    string fields = Hidden(ctx, antiforgery, flow);
    const string pin = """<label>Código de enlace que muestra tu juego<input name="pin" inputmode="numeric" minlength="6" maxlength="6" required></label>""";
    string external = google ? $"""<form method="post" action="/google">{fields}{pin}<button>Entrar con Google</button></form>""" : "";
    return Page("Acceso de operador", $"""
        <p class="notice">{E(message)}</p>
        <form method="post" action="/local">{fields}
        {pin}<label>Usuario<input name="alias" autocomplete="username" minlength="3" maxlength="20" required></label>
        <label>Contraseña<input type="password" name="password" minlength="15" maxlength="128" required></label>
        <button name="mode" value="login">Entrar</button> <button name="mode" value="register">Crear cuenta</button>
        </form>{external}
        """);
}

static IResult FactorPage(HttpContext ctx, IAntiforgery antiforgery, string flow, string? secret, string message = "")
{
    string enrollment = secret == null ? "" : $"""
        <p>En tu aplicación autenticadora, agrega una cuenta manual con el nombre BREACH, tipo basado en tiempo y esta clave:</p>
        <code>{E(secret)}</code><p>Esta clave permite generar tus códigos. Guárdala en un lugar privado.</p>
        """;
    return Page("Verificación en dos pasos", $"""
        {enrollment}<p class="notice">{E(message)}</p><form method="post" action="/factor">
        {Hidden(ctx, antiforgery, flow)}
        <label>Código de seis dígitos<input name="code" inputmode="numeric" autocomplete="one-time-code" pattern="[0-9][0-9][0-9][0-9][0-9][0-9]" required></label>
        <button>Verificar</button></form>
        """);
}

static IResult Page(string title, string content) => Results.Content($$"""
    <!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
    <title>{{E(title)}} · BREACH</title>
    <style>
    body{margin:0;background:#050b15;color:#e4f7ff;font:1rem system-ui}main{max-width:28rem;margin:9vh auto;padding:2rem;border:1px solid #39e1ed;background:#101c2b}
    h1{margin:0 0 1.5rem;color:#86f4ff}label{display:block;margin-bottom:1rem}input:not([type=hidden]){box-sizing:border-box;display:block;width:100%;margin-top:.35rem;padding:.75rem;border:1px solid #427286;background:#050b15;color:white}
    button{margin:.4rem 0;padding:.75rem;background:#80f2f7;border:0;color:#091820;font-weight:700}code{overflow-wrap:anywhere;color:#accaff}.notice{color:#ffadac}
    </style><main><h1>{{E(title)}}</h1>{{content}}</main></html>
    """, "text/html; charset=utf-8");

sealed record PollRequest(string? Flow, string? Proof);
