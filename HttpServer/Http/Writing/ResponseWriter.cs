
using System.Text;
using HttpServer.Http.Models;

namespace HttpServer.Http.Writing;

public class ResponseWriter
{
    private static readonly Dictionary<int, string> ReasonPhrases = new()
    {
        { 200, "OK" },
        { 201, "Created" },
        { 204, "No Content" },
        { 301, "Moved Permanently" },
        { 302, "Found" },
        { 400, "Bad Request" },
        { 401, "Unauthorized" },
        { 403, "Forbidden" },
        { 404, "Not Found" },
        { 405, "Method Not Allowed" },
        { 500, "Internal Server Error" },
        { 501, "Not Implemented" },
        { 502, "Bad Gateway" },
        { 503, "Service Unavailable" }
    };

    private static string GetReasonPhrase(int statusCode)
    {
        return ReasonPhrases.TryGetValue(statusCode, out var phrase)
            ? phrase
            : "Unknown";
    }

    public byte[] Serialize(HttpResponse response, string method)
    {
        using var stream = new MemoryStream();

        bool noBodyStatus =
            (response.StatusCode >= 100 && response.StatusCode < 200) ||
            response.StatusCode == 204 ||
            response.StatusCode == 304;

        bool isHeadRequest = method == "HEAD";

        // 1. Status line
        string statusLine =
            $"HTTP/1.1 {response.StatusCode} {GetReasonPhrase(response.StatusCode)}\r\n";

        byte[] statusBytes = Encoding.UTF8.GetBytes(statusLine);
        stream.Write(statusBytes);

        // 2. Filter existing Content-Length headers
        foreach (string header in response.Headers)
        {
            int colonIndex = header.IndexOf(':');

            if (colonIndex == -1)
                continue;

            string headerName = header[..colonIndex].Trim();

            if (headerName.Equals(
                    "Content-Length",
                    StringComparison.OrdinalIgnoreCase))
                continue;

            byte[] headerBytes = Encoding.UTF8.GetBytes(header + "\r\n");
            stream.Write(headerBytes);
        }

        // 3. Add calculated Content-Length
        if (!noBodyStatus)
        {
            string contentLength = $"Content-Length: {response.Body.Length}\r\n";
            byte[] lengthBytes = Encoding.UTF8.GetBytes(contentLength);
            stream.Write(lengthBytes);
        }

        // 4. End headers
        stream.Write(Encoding.UTF8.GetBytes("\r\n"));

        // 5. Write body if allowed
        if (!noBodyStatus && !isHeadRequest)
        {
            stream.Write(response.Body);
        }

        return stream.ToArray();
    }
}
