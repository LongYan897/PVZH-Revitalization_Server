using System.Text.Json;

namespace PVZH_Server.Data;
public static class StringExtension
{

    public static bool IsJson(this string value)
    {
        if (string.IsNullOrEmpty(value))
            return false;

        value = value.Trim();
        if ((!value.StartsWith("{") || !value.EndsWith("}")) && (!value.StartsWith("[") || !value.EndsWith("]")))
            return false;

        try
        {
            var obj = JsonDocument.Parse(value);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
