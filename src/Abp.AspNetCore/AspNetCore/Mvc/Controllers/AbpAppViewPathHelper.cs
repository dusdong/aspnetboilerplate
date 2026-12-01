using System;
using System.Collections.Generic;
using System.Linq;

namespace Abp.AspNetCore.Mvc.Controllers;

internal static class AbpAppViewPathHelper
{
    private const string ViewExtension = ".cshtml";

    internal static bool TryNormalize(string viewUrl, IReadOnlyList<string> allowedPathPrefixes, out string viewPath)
    {
        viewPath = null;

        if (string.IsNullOrWhiteSpace(viewUrl) ||
            !viewUrl.EndsWith(ViewExtension, StringComparison.OrdinalIgnoreCase) ||
            viewUrl.Any(character => character == '\\' || char.IsControl(character)))
        {
            return false;
        }

        var path = EnsureLeadingSlash(RemoveApplicationRootMarker(viewUrl));
        if (path.Split('/').Any(segment => segment == "." || segment == ".."))
        {
            return false;
        }

        if (allowedPathPrefixes.Count > 0 &&
            !allowedPathPrefixes
                .Where(prefix => !string.IsNullOrWhiteSpace(prefix))
                .Any(prefix => path.StartsWith(NormalizePrefix(prefix), StringComparison.Ordinal)))
        {
            return false;
        }

        viewPath = "~" + path;
        return true;
    }

    private static string NormalizePrefix(string prefix)
    {
        var path = EnsureLeadingSlash(RemoveApplicationRootMarker(prefix.Trim().Replace('\\', '/')));
        return path.EndsWith("/", StringComparison.Ordinal) ? path : path + "/";
    }

    private static string RemoveApplicationRootMarker(string path)
    {
        return path.StartsWith("~", StringComparison.Ordinal) ? path.Substring(1) : path;
    }

    private static string EnsureLeadingSlash(string path)
    {
        return path.StartsWith("/", StringComparison.Ordinal) ? path : "/" + path;
    }
}
