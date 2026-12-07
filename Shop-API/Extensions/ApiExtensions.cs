using Shop_API.Handlers;

namespace Shop_API.Extensions;

public static class ApiExtensions
{
    public static IServiceCollection AddApiServices(this IServiceCollection services)
    {
        services.AddControllers();

        services.AddOpenApi(options =>
            options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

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

        return services;
    }
}