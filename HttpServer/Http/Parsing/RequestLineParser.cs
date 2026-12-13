
namespace HttpServer.Http.Parsing;

public static class RequestLineParser
{
    // Extract the HTTP method.
    private static string GetMethod(string line)
    {
        int position = line.IndexOf(' ');

        if (position == -1)
            return "";

        return line.Substring(0, position);
    }

    // Extract the request target.
    private static string GetTarget(string line)
    {
        int firstSpace = line.IndexOf(' ');

        if (firstSpace == -1)
            return "";

        int secondSpace = line.IndexOf(' ', firstSpace + 1);

        if (secondSpace == -1)
            return "";

        return line.Substring(
            firstSpace + 1,
            secondSpace - firstSpace - 1
        );
    }

    // Extract the HTTP version.
    private static string GetVersion(string line)
    {
        int firstSpace = line.IndexOf(' ');

        if (firstSpace == -1)
            return "";

        int secondSpace = line.IndexOf(' ', firstSpace + 1);

        if (secondSpace == -1)
            return "";

        return line.Substring(secondSpace + 1);
    }

    // Check that there are exactly two spaces.
    private static bool CheckSpaces(string line)
    {
        int spaces = 0;

        foreach (char c in line)
        {
            if (c == ' ')
            {
                spaces++;

                if (spaces > 2)
                    return false;
            }
        }

        return spaces == 2;
    }

    // Every method character must be ASCII A-Z.
    private static bool IsUpperCase(string method)
    {
        if (string.IsNullOrEmpty(method))
            return false;

        foreach (char c in method)
        {
            if (c < 'A' || c > 'Z')
                return false;
        }

        return true;
    }

    // Validate the request target.
    private static bool IsValidTarget(
        string target,
        string method)
    {
        if (string.IsNullOrEmpty(target))
            return false;

        if (target != "*" && target[0] != '/')
            return false;

        if (target == "*" && method != "OPTIONS")
            return false;

        foreach (char c in target)
        {
            if (c < 0x21 || c > 0x7e)
                return false;
        }

        return true;
    }

    // Validate the general HTTP version syntax.
    private static bool IsValidVersionFormat(string version)
    {
        return version.Length == 8 &&
               version.StartsWith("HTTP/", StringComparison.Ordinal) &&
               version[5] >= '0' && version[5] <= '9' &&
               version[6] == '.' &&
               version[7] >= '0' && version[7] <= '9';
    }

    // Check whether the method is supported.
    private static bool IsSupportedMethod(string method)
    {
        return method is
            "GET" or
            "HEAD" or
            "POST" or
            "PUT" or
            "DELETE" or
            "OPTIONS" or
            "PATCH";
    }

    // Main validation function.
    public static string Judge(string line)
    {
        // Rule 1: No embedded CR or LF.
        if (line.Contains('\r') || line.Contains('\n'))
            return "400";

        // Rule 2: Exactly two spaces.
        if (!CheckSpaces(line))
            return "400";

        string method = GetMethod(line);
        string target = GetTarget(line);
        string version = GetVersion(line);

        if (string.IsNullOrEmpty(method) ||
            string.IsNullOrEmpty(target) ||
            string.IsNullOrEmpty(version))
        {
            return "400";
        }

        // Rule 3: Validate syntax.
        if (!IsUpperCase(method))
            return "400";

        if (!IsValidTarget(target, method))
            return "400";

        if (!IsValidVersionFormat(version))
            return "400";

        // Rule 4: Supported method.
        if (!IsSupportedMethod(method))
            return "501";

        // Rule 5: Supported HTTP version.
        if (version != "HTTP/1.0" && version != "HTTP/1.1")
            return "505";

        return $"OK {method} {target} {version}";
    }
}
