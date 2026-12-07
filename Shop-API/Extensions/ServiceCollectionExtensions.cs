using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.Data;
using Shop_API.Handlers;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.IBlogServices;
using Shop_API.Logics.IServices.ISeoServices;
using Shop_API.Logics.IServices.IMediaServices;
using Shop_API.Logics.IServices.IProductServices;
using Shop_API.Logics.IServices.IShopServices;
using Shop_API.Logics.Services.AuthServices;
using Shop_API.Logics.Services.BlogServices;
using Shop_API.Logics.Services.SeoServices;
using Shop_API.Logics.Services.MediaServices;
using Shop_API.Logics.Services.PaymentServices;
using Shop_API.Logics.Services.ProductServices;
using Shop_API.Logics.Services.ShopServices;
using Shop_API.Models.AuthModels;
using Shop_API.Options;
using System.Text;
using System.Threading.RateLimiting;

namespace Shop_API.Extensions;

public static class ServiceCollectionExtensions
{
    private static string PartitionKey(HttpContext httpContext)
    {
        var userId = httpContext.User.FindFirst("sub")?.Value;

        return userId != null
            ? $"user:{userId}"
            : $"ip:{httpContext.Connection.RemoteIpAddress}";
    }

    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        // Controllers & OpenAPI
        services.AddControllers();

        services.AddOpenApi(options =>
            options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

        // Error Handling
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                switch (context.ProblemDetails.Status)
                {
                    case StatusCodes.Status401Unauthorized:
                        context.ProblemDetails.Title = "احراز هویت نشده";
                        context.ProblemDetails.Detail =
                            "برای دسترسی به این بخش باید وارد حساب کاربری شوید.";
                        break;

                    case StatusCodes.Status403Forbidden:
                        context.ProblemDetails.Title = "دسترسی غیرمجاز";
                        context.ProblemDetails.Detail =
                            "شما اجازه‌ی دسترسی به این بخش را ندارید.";
                        break;
                }
            };
        });

        services.AddExceptionHandler<GlobalExceptionHandler>();

        // Database
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection")));

        // Cache
        services.AddMemoryCache();

        // Image Storage Options
        services.Configure<ImageStorageOptions>(
            configuration.GetSection(ImageStorageOptions.SectionName));

        services.PostConfigure<ImageStorageOptions>(options =>
        {
            if (!string.IsNullOrWhiteSpace(options.RootPath) &&
                !Path.IsPathFullyQualified(options.RootPath))
            {
                options.RootPath = Path.GetFullPath(
                    Path.Combine(environment.ContentRootPath, options.RootPath));
            }
        });

        // JWT Options
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Identity
        services.AddIdentityCore<ApplicationUser>(options =>
        {
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;

            options.User.RequireUniqueEmail = false;
            options.User.AllowedUserNameCharacters = "0123456789";

            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddErrorDescriber<PersianIdentityErrorDescriber>();

        // Authentication
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;

                options.MapInboundClaims = false;

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = SessionValidator.ValidateAsync
                };

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,

                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwt.Key)),

                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],

                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        // Authorization
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddSingleton<IUserAccessService, UserAccessService>();

        // Rate Limiting
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode =
                    StatusCodes.Status429TooManyRequests;

                await context.HttpContext.Response.WriteAsJsonAsync(
                    new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "تعداد درخواست بیش از حد",
                        Detail = "تعداد درخواست‌های شما بیش از حد مجاز است. کمی بعد دوباره تلاش کنید."
                    },
                    cancellationToken);
            };

            options.AddPolicy(RateLimitPolicies.Auth, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            options.AddPolicy(RateLimitPolicies.Checkout, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(httpContext),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            options.AddPolicy(RateLimitPolicies.Public, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(httpContext),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 120,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            options.AddPolicy(RateLimitPolicies.Comments, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(httpContext),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            options.AddPolicy(RateLimitPolicies.Returns, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(httpContext),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
        });

        // Application Services
        services.AddSingleton<IImageService, ImageService>();
        services.AddSingleton<ITokenService, TokenService>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IUserService, UserService>();

        services.AddScoped<IMediaService, MediaService>();

        services.AddScoped<IBrandService, BrandService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IAttributeService, AttributeService>();

        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IVariantService, VariantService>();
        services.AddScoped<IVariantImageService, VariantImageService>();
        services.AddScoped<IProductImageService, ProductImageService>();
        services.AddHostedService<MediaDeletionRecoveryService>();

        // Shop
        services.AddOptions<ZarinpalOptions>()
            .Bind(configuration.GetSection(ZarinpalOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient<IPaymentGateway, ZarinpalGateway>(client =>
            client.Timeout = TimeSpan.FromSeconds(15));

        services.AddScoped<ILocationService, LocationService>();
        services.AddScoped<IAddressService, AddressService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<ISettingService, SettingService>();
        services.AddScoped<IReturnService, ReturnService>();
        services.AddScoped<IDiscountService, DiscountService>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<IBlogService, BlogService>();
        services.AddScoped<ISeoService, SeoService>();
        services.AddScoped<IBlogTaxonomyService, BlogTaxonomyService>();
        services.AddScoped<IBlogCommentService, BlogCommentService>();
        services.AddHostedService<OrderExpiryService>();

        // Background Services
        services.AddHostedService<RefreshTokenCleanupService>();

        return services;
    }
}