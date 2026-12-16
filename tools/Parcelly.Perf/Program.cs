// Measures an endpoint of the running API (start it first with: dotnet run --project src/Parcelly.Api).
//   dotnet run --project tools/Parcelly.Perf -- /couriers/42/board?pageSize=50
//   dotnet run --project tools/Parcelly.Perf -- /couriers/42/board --runs 20 --base http://localhost:5080
// Prints server time and SQL query count per request (from the X-Elapsed-Ms and X-Query-Count headers,
// which the API adds in Development), then the median.
using System.Diagnostics;

var path = args.FirstOrDefault(a => a.StartsWith('/')) ?? "/couriers/42/board?pageSize=50";
var runs = int.TryParse(Arg("--runs"), out var r) ? r : 10;
var baseUrl = Arg("--base") ?? "http://localhost:5080";

using var http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(120) };
Console.WriteLine($"GET {baseUrl}{path}  x{runs} (first call is a warm-up and is not counted)");
await http.GetAsync(path);

var server = new List<long>(); var client = new List<long>(); var queries = new List<int>();
for (var i = 1; i <= runs; i++)
{
    var sw = Stopwatch.StartNew();
    using var res = await http.GetAsync(path);
    var body = await res.Content.ReadAsStringAsync();
    sw.Stop();
    long.TryParse(res.Headers.TryGetValues("X-Elapsed-Ms", out var e) ? e.First() : "-1", out var serverMs);
    int.TryParse(res.Headers.TryGetValues("X-Query-Count", out var q) ? q.First() : "-1", out var count);
    server.Add(serverMs); client.Add(sw.ElapsedMilliseconds); queries.Add(count);
    Console.WriteLine($"run {i,2}: status {(int)res.StatusCode}  server {serverMs,6} ms  client {sw.ElapsedMilliseconds,6} ms  queries {count,5}  bytes {body.Length}");
}
Console.WriteLine($"median: server {Median(server)} ms, client {Median(client)} ms, queries {Median(queries.Select(x => (long)x).ToList())}");
if (queries.All(x => x < 0)) Console.WriteLine("No X-Query-Count header: run the API with ASPNETCORE_ENVIRONMENT=Development.");

string? Arg(string name) { var i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
static long Median(List<long> xs) { var s = xs.OrderBy(x => x).ToList(); return s[s.Count / 2]; }
