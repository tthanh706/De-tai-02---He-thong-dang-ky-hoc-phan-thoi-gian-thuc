using System.Net.Http.Headers;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Notification.Service.Hubs;
using Notification.Service.Messaging;

var builder = WebApplication.CreateBuilder(args);


// =====================================
// CAU HINH JWT
// =====================================

var jwtIssuer =
    builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException(
        "Chua cau hinh JWT Issuer");

var jwtAudience =
    builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException(
        "Chua cau hinh JWT Audience");

var jwtKey = Convert.FromBase64String(
    builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "Chua cau hinh khoa JWT"));

var signingKey = new SymmetricSecurityKey(jwtKey);

// Dang ky HTTP Client kiem tra tai khoan
builder.Services.AddHttpClient("RegistrationApi", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["RegistrationApi:BaseUrl"]
        ?? throw new InvalidOperationException(
            "Chua cau hinh Registration API"));

    client.Timeout = TimeSpan.FromSeconds(5);
})
.ConfigurePrimaryHttpMessageHandler(() =>
    new HttpClientHandler
    {
        AllowAutoRedirect = false
    });

// DANG KY XAC THUC JWT

builder.Services
    .AddAuthentication(
        JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtIssuer,

                ValidateAudience = true,
                ValidAudience = jwtAudience,

                ValidateLifetime = true,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = signingKey,

                ValidAlgorithms = new[]
                {
                    SecurityAlgorithms.HmacSha256
                },

                NameClaimType = "name",
                RoleClaimType = "role",

                ClockSkew = TimeSpan.Zero
            };

        options.Events = new JwtBearerEvents
{
    OnMessageReceived = context =>
    {
        var accessToken =
            context.Request.Query["access_token"];

        var path =
            context.HttpContext.Request.Path;

        if (!string.IsNullOrEmpty(accessToken) &&
            path.StartsWithSegments("/hubs/courses"))
        {
            context.Token = accessToken;
        }

        return Task.CompletedTask;
    },

    // Kiem tra trang thai tai khoan sau khi xac thuc JWT
    OnTokenValidated = async context =>
    {
        if (context.Principal?.IsInRole("Student") != true)
        {
            context.Fail("Tai khoan khong co quyen sinh vien");
            return;
        }

        if (context.SecurityToken is not JsonWebToken jwt)
        {
            context.Fail("Token khong hop le");
            return;
        }

        var factory = context.HttpContext.RequestServices
            .GetRequiredService<IHttpClientFactory>();

        var client = factory.CreateClient("RegistrationApi");

        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get, "/auth/me");

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer", jwt.EncodedToken);

            using var response = await client.SendAsync(
                request,
                context.HttpContext.RequestAborted);

            if (response.StatusCode != System.Net.HttpStatusCode.OK)
            {
                context.Fail(
                    "Tai khoan khong hop le hoac da bi khoa");
            }
        }
        catch (HttpRequestException)
        {
            context.Fail(
                "Khong the ket noi Registration API");
        }
        catch (OperationCanceledException)
        {
            context.Fail(
                "Khong the xac minh trang thai tai khoan");
        }
    }
};
    });


// PHAN QUYEN

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("StudentOnly", policy =>
    {
        policy.RequireAuthenticatedUser();

        policy.RequireRole("Student");

        policy.RequireAssertion(context =>
            int.TryParse(
                context.User.FindFirst("studentId")?.Value,
                out int studentId)
            && studentId > 0);
    });
});


// DANG KY SIGNALR

builder.Services.AddSignalR();


// DANG KY NOTIFICATION CONSUMER

builder.Services.AddHostedService<NotificationConsumer>();


// CAU HINH CORS

builder.Services.AddCors(options =>
{
    options.AddPolicy("WebClient", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:8089",
                "http://127.0.0.1:8089")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});


var app = builder.Build();

app.UseCors("WebClient");

app.UseAuthentication();

app.UseAuthorization();


app.MapGet("/", () => new
{
    service = "Notification Service",
    status = "Running"
});

app.MapGet("/health", () => Results.Ok(new
{
    service = "Notification Service",
    status = "Healthy"
}));

// DANG KY HUB VA BAO VE BANG JWT

app.MapHub<CourseHub>(
    "/hubs/courses",
    options =>
    {
        options.CloseOnAuthenticationExpiration = true;
    })
    .RequireAuthorization("StudentOnly");

app.Run();
