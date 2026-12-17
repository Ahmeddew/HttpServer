namespace HttpServer.Http.Models;

public class HttpResponse
{
    public int StatusCode { get; set; }

    public List<string> Headers { get; set; } = new();

    public byte[] Body { get; set; } = Array.Empty<byte>();
}