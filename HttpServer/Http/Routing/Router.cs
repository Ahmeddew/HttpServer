using System.Text;
using HttpServer.Http.Models;

namespace HttpServer.Http.Routing;

public class Router
{
    // Path -> (Method -> Handler)
    private readonly Dictionary<string, Dictionary<string, string>> _routes = new();

    // Register a new route.
    // Returns false if the route already exists.
    public bool Register(string method, string path, string handler)
    {
        if (!_routes.TryGetValue(path, out var methods))
        {
            methods = new Dictionary<string, string>(
                StringComparer.Ordinal);

            _routes[path] = methods;
        }

        if (methods.ContainsKey(method))
            return false;

        methods[method] = handler;

        return true;
    }

    // Resolve a request into an HttpResponse.
    public HttpResponse Resolve(string method, string target)
    {
        // Validate and normalize the request target.
        if (!TryCleanPath(target, out string path))
            return CreateResponse(400);

        // Check whether the path exists.
        if (!_routes.TryGetValue(path, out var methods))
            return CreateResponse(404);

        // Exact method match.
        if (methods.TryGetValue(method, out string? handler))
            return CreateResponse(200, handler);

        // HEAD falls back to GET.
        if (method == "HEAD" &&
            methods.TryGetValue("GET", out handler))
        {
            return CreateResponse(200, handler);
        }

        // Build the Allow header.
        List<string> allowedMethods = methods.Keys.ToList();

        // GET implicitly allows HEAD.
        // Avoid adding HEAD twice.
        if (methods.ContainsKey("GET") &&
            !methods.ContainsKey("HEAD"))
        {
            allowedMethods.Add("HEAD");
        }

        allowedMethods.Sort(StringComparer.Ordinal);

        HttpResponse response = CreateResponse(405);

        response.Headers.Add(
            "Allow: " + string.Join(", ", allowedMethods));

        return response;
    }

    private static HttpResponse CreateResponse(
        int statusCode,
        string? handler = null)
    {
        HttpResponse response = new()
        {
            StatusCode = statusCode
        };

        // Temporary representation of the selected handler.
        // The actual handler execution will be implemented later.
        if (handler != null)
        {
            response.Body = Encoding.UTF8.GetBytes(handler);
        }

        return response;
    }

    // Remove query string, percent-decode once,
    // and remove one trailing slash.
    private static bool TryCleanPath(
        string target,
        out string path)
    {
        // Step 1: Remove query string.
        int queryIndex = target.IndexOf('?');

        path = queryIndex >= 0
            ? target.Substring(0, queryIndex)
            : target;

        // Step 2: Percent-decode.
        StringBuilder decoded = new();

        for (int i = 0; i < path.Length; i++)
        {
            if (path[i] != '%')
            {
                decoded.Append(path[i]);
                continue;
            }

            // Ensure two characters exist after '%'.
            if (i + 2 >= path.Length)
                return false;

            int high = HexDigit(path[i + 1]);
            int low = HexDigit(path[i + 2]);

            if (high == -1 || low == -1)
                return false;

            int value = high * 16 + low;

            // Reject decoded NUL.
            if (value == 0)
                return false;

            decoded.Append((char)value);

            // Skip the two hexadecimal digits.
            i += 2;
        }

        path = decoded.ToString();

        // Step 3: Remove one trailing slash.
        if (path.Length > 1 && path.EndsWith('/'))
        {
            path = path.Substring(0, path.Length - 1);
        }

        return true;
    }

    private static int HexDigit(char c)
    {
        if (c >= '0' && c <= '9')
            return c - '0';

        if (c >= 'a' && c <= 'f')
            return c - 'a' + 10;

        if (c >= 'A' && c <= 'F')
            return c - 'A' + 10;

        return -1;
    }
}
