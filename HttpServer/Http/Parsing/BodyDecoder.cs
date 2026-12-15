
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace HttpServer.Http.Parsing;

public static class BodyDecoder
{
    private static string Esc(string s)
    {
        StringBuilder output = new StringBuilder();

        for (int i = 0; i < s.Length; i++)
        {
            byte c = (byte)s[i];

            if (c == '\\')
                output.Append("\\\\");
            else if (c == '\r')
                output.Append("\\r");
            else if (c == '\n')
                output.Append("\\n");
            else if (c == '\t')
                output.Append("\\t");
            else if (c < 0x20 || c > 0x7e)
                output.Append($"\\x{c:x2}");
            else
                output.Append((char)c);
        }

        return output.ToString();
    }

    private static string Lower(string s)
    {
        char[] chars = s.ToCharArray();

        for (int i = 0; i < chars.Length; i++)
        {
            if (chars[i] >= 'A' && chars[i] <= 'Z')
                chars[i] = (char)(chars[i] - 'A' + 'a');
        }

        return new string(chars);
    }

    // Value of a hex string of 1..8 digits, or -1 if it is empty, too long or not hex.
    private static long HexVal(string s)
    {
        if (s.Length == 0 || s.Length > 8)
            return -1;

        long value = 0;

        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            int digit;

            if (c >= '0' && c <= '9')
                digit = c - '0';
            else if (c >= 'a' && c <= 'f')
                digit = c - 'a' + 10;
            else if (c >= 'A' && c <= 'F')
                digit = c - 'A' + 10;
            else
                return -1;

            value = value * 16 + digit;
        }

        return value;
    }

   
public static string Decode(string data)
{
    List<string> cl = new List<string>();
    List<string> te = new List<string>();

    int pos = 0;

    // Read headers
    for (;;)
    {
        int end = data.IndexOf("\r\n", pos, StringComparison.Ordinal);

        if (end == -1)
            return "400 truncated";

        string line = data.Substring(pos, end - pos);
        pos = end + 2;

        if (line.Length == 0)
            break;

        int colon = line.IndexOf(':');

        if (colon == -1)
            continue;

        string name = Lower(line.Substring(0, colon));

        int vs = colon + 1;
        int ve = line.Length;

        while (vs < ve && (line[vs] == ' ' || line[vs] == '\t'))
            vs++;

        while (ve > vs && (line[ve - 1] == ' ' || line[ve - 1] == '\t'))
            ve--;

        string value = line.Substring(vs, ve - vs);

        if (name == "content-length")
            cl.Add(value);
        else if (name == "transfer-encoding")
            te.Add(value);
    }

    // TODO 1: Both headers
    if (cl.Count > 0 && te.Count > 0)
        return "400 both";

    // TODO 2: Chunked
    if (te.Count > 0)
    {
        if (te.Count != 1 || Lower(te[0]) != "chunked")
            return "400 bad-encoding";

        StringBuilder body = new StringBuilder();

        while (true)
        {
            // Read chunk size line
            int end = data.IndexOf("\r\n", pos, StringComparison.Ordinal);

            if (end == -1)
                return "400 truncated";

            string sizeLine = data.Substring(pos, end - pos);

            // Ignore chunk extension
            int semi = sizeLine.IndexOf(';');

            if (semi != -1)
                sizeLine = sizeLine.Substring(0, semi);

            // Convert hexadecimal size
            long size = HexVal(sizeLine);

            if (size == -1)
                return "400 bad-chunk";

            pos = end + 2;

            // Zero chunk: consume trailers
            if (size == 0)
            {
                while (true)
                {
                    int trailerEnd = data.IndexOf("\r\n", pos, StringComparison.Ordinal);

                    if (trailerEnd == -1)
                        return "400 truncated";

                    // Empty trailer line means end of message
                    if (trailerEnd == pos)
                    {
                        pos += 2;

                        return "framing: chunked\nbody: \"" + Esc(body.ToString()) +
                               "\"\nrest: " + (data.Length - pos);
                    }

                    pos = trailerEnd + 2;
                }
            }

            // Check whether enough chunk data exists
            if (size > data.Length - pos)
                return "400 truncated";

            // Extract chunk data
            string chunk = data.Substring(pos, (int)size);

            body.Append(chunk);

            pos += (int)size;

            // Check CRLF after chunk data
            if (data.Length - pos < 2)
                return "400 truncated";

            if (data[pos] != '\r' || data[pos + 1] != '\n')
                return "400 bad-chunk";

            pos += 2;
        }
    }

    // TODO 3: Content-Length
    if (cl.Count > 0)
    {
        // Validate that every value contains digits only
        foreach (var value in cl)
        {
            if (value.Length == 0)
                return "400 bad-length";

            foreach (var c in value)
            {
                if (c < '0' || c > '9')
                    return "400 bad-length";
            }
        }

        // Convert first value safely
        if (!long.TryParse(cl[0],  out long expected))
            return "400 bad-length";

        // Check that all values are numerically equal
        for (int i = 1; i < cl.Count; i++)
        {
            if (!long.TryParse(cl[i], 
                     out long current))
                return "400 bad-length";

            if (current != expected)
                return "400 bad-length";
        }

        // Check available body bytes
        if (expected > data.Length - pos)
            return "400 truncated";

        // Extract body
        string body = data.Substring(pos, (int)expected);

        pos += (int)expected;

        return "framing: content-length\nbody: \"" + Esc(body) +
               "\"\nrest: " + (data.Length - pos);
    }

    // TODO 4: Neither
    return "framing: none\nbody: \"\"\nrest: " + (data.Length - pos);
}

}
