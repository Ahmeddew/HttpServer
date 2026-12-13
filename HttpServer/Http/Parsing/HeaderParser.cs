
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HttpServer.Http.Parsing;

public static class HeaderParser
{
    public static bool ParseHeaders(
        byte[] data,
        out List<Hdr> headers,
        out string error)
    {
        headers = new List<Hdr>();
        error = "";

        int pos = 0;

        for (;;)
        {
            int end = FindLineEnd(data, pos);

            if (end == -1)
            {
                error = "400 incomplete";
                return false;
            }

            string line = Encoding.Latin1.GetString(
                data,
                pos,
                end - pos
            );

            pos = end + 2;

            // Empty line marks the end of headers.
            // Everything after it is ignored.
            if (line.Length == 0)
                break;

            if (!ParseHeaderLine(line, headers, out error))
                return false;
        }

        if (!ValidateHost(headers))
        {
            error = "400 host";
            return false;
        }

        return true;
    }

    private static int FindLineEnd(byte[] data, int pos)
    {
        for (int i = pos; i < data.Length - 1; i++)
        {
            if (data[i] == '\r' && data[i + 1] == '\n')
                return i;
        }

        return -1;
    }

    private static bool IsToken(byte c)
    {
        if (c == 0)
            return false;

        const string punctuation = "!#$%&'*+-.^_`|~";

        return (c >= '0' && c <= '9') ||
               (c >= 'A' && c <= 'Z') ||
               (c >= 'a' && c <= 'z') ||
               punctuation.Contains((char)c);
    }

    private static bool ParseHeaderLine(
        string line,
        List<Hdr> headers,
        out string error)
    {
        error = "";

        // TODO 1: CR or LF inside the line.
        if (line.Contains('\r') || line.Contains('\n'))
        {
            error = "400 line-ending";
            return false;
        }

        // TODO 2: Reject folded headers.
        if (line[0] == ' ' || line[0] == '\t')
        {
            error = "400 fold";
            return false;
        }

        // TODO 3: Find the first colon.
        int colonIndex = line.IndexOf(':');

        if (colonIndex == -1)
        {
            error = "400 no-colon";
            return false;
        }

        // TODO 4: Validate the header name.
        string name = line.Substring(0, colonIndex);

        if (name.Length == 0)
        {
            error = "400 bad-name";
            return false;
        }

        foreach (char c in name)
        {
            if (!IsToken((byte)c))
            {
                error = "400 bad-name";
                return false;
            }
        }

        // TODO 5: Normalize name and value.
        string updatedName = name.ToLowerInvariant();

        string updatedValue = line
            .Substring(colonIndex + 1)
            .Trim(' ', '\t');

        // Merge duplicate headers.
        Hdr? existing = headers.FirstOrDefault(
            h => h.Name == updatedName
        );

        if (existing != null)
        {
            existing.Value += ", " + updatedValue;
            existing.Count++;
        }
        else
        {
            headers.Add(new Hdr
            {
                Name = updatedName,
                Value = updatedValue,
                Count = 1
            });
        }

        return true;
    }

    private static bool ValidateHost(List<Hdr> headers)
    {
        Hdr? host = headers.FirstOrDefault(
            h => h.Name == "host"
        );

        return host != null && host.Count == 1;
    }
}
