using Microsoft.AspNetCore.Mvc;

namespace PrevisaoFaturamento.Api.Licenciamento;

public class LicencaMiddleware
{
    private readonly RequestDelegate _next;

    public LicencaMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, LicencaService licencaService)
    {
        var path = context.Request.Path.Value ?? string.Empty;

        // Só intercepta rotas da API (permite arquivos estáticos do Angular, Swagger, saúde e endpoints de licença)
        if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) &&
            !path.StartsWith("/api/licenca", StringComparison.OrdinalIgnoreCase) &&
            !path.StartsWith("/api/saude", StringComparison.OrdinalIgnoreCase) &&
            !licencaService.EstaLicenciada())
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Licença não ativada",
                Detail = "Este computador ainda não possui uma licença ativa.",
                Type = "LICENCA_NAO_ATIVADA"
            });
            return;
        }

        await _next(context);
    }
}