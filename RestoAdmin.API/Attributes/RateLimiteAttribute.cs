using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Collections.Concurrent;

namespace RestoAdmin.API.Attributes;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class RateLimitAttribute : ActionFilterAttribute
{
    private readonly int _maxRequests;
    private readonly TimeSpan _window;
    private static readonly ConcurrentDictionary<string, (int Count, DateTime Expires)> _clients = new();

    public RateLimitAttribute(int maxRequests, int seconds)
    {
        _maxRequests = maxRequests;
        _window = TimeSpan.FromSeconds(seconds);
    }

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var apiKey = context.HttpContext.Request.Headers["X-Api-Key"].ToString();
        if (string.IsNullOrEmpty(apiKey))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var key = $"rate:{apiKey}";
        var now = DateTime.UtcNow;
        var entry = _clients.GetOrAdd(key, _ => (0, now.Add(_window)));

        if (now > entry.Expires)
        {
            _clients.TryUpdate(key, (1, now.Add(_window)), entry);
        }
        else if (entry.Count >= _maxRequests)
        {
            context.Result = new StatusCodeResult(429);
            return;
        }
        else
        {
            _clients.TryUpdate(key, (entry.Count + 1, entry.Expires), entry);
        }

        await next();
    }
}