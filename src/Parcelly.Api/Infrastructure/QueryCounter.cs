using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Parcelly.Api.Infrastructure;

/// <summary>
/// Development-only measurement aid: counts SQL commands per request and reports them in the
/// X-Query-Count and X-Elapsed-Ms response headers (see tools/Parcelly.Perf).
/// </summary>
public class QueryCounter
{
    private static readonly AsyncLocal<StrongBox> Current = new();
    public static void Begin() => Current.Value = new StrongBox();
    public static int Count => Current.Value?.Value ?? 0;
    internal static void Increment() { if (Current.Value is { } box) Interlocked.Increment(ref box.Value); }
    private sealed class StrongBox { public int Value; }
}

public class QueryCountingInterceptor : DbCommandInterceptor
{
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    { QueryCounter.Increment(); return base.ReaderExecutingAsync(command, eventData, result, cancellationToken); }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<object> result, CancellationToken cancellationToken = default)
    { QueryCounter.Increment(); return base.ScalarExecutingAsync(command, eventData, result, cancellationToken); }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    { QueryCounter.Increment(); return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken); }
}

public static class QueryCountMiddleware
{
    public static IApplicationBuilder UseQueryCountHeaders(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        QueryCounter.Begin();
        var sw = Stopwatch.StartNew();
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-Query-Count"] = QueryCounter.Count.ToString();
            context.Response.Headers["X-Elapsed-Ms"] = sw.ElapsedMilliseconds.ToString();
            return Task.CompletedTask;
        });
        await next();
    });
}
