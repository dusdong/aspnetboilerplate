using Newtonsoft.Json.Linq;

namespace Abp.Extensions;

public static class JObjectExtension
{

    public static bool TryGetValue<T>(this JObject jObject, string propertyName, out T value)
    {
        JToken token;


        if (jObject.TryGetValue(propertyName, out token))
        {
            try
            {
                value = token.ToObject<T>();
                return true;
            }
            catch
            {
                value = default(T);
                return false;
            }
        }
        else
        {
            value = default(T);
            return false;
        }
    }
}