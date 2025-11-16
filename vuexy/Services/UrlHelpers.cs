using System;
namespace vuexy.Services
{
    public static class UrlHelpers
    {
        public static bool TryGetQueryParam(string query, string key, out string value)
        {
            value = string.Empty;
            if (string.IsNullOrEmpty(query)) return false;
            if (query.StartsWith("?")) query = query.Substring(1);
            var parts = query.Split('&', StringSplitOptions.RemoveEmptyEntries);
            foreach (var p in parts)
            {
                var kv = p.Split('=', 2);
                if (kv.Length == 2 && Uri.UnescapeDataString(kv[0]) == key)
                {
                    value = Uri.UnescapeDataString(kv[1]);
                    return true;
                }
            }
            return false;
        }
    }
}
