using System;
using System.ComponentModel;
using System.Linq;

namespace Abp.Extensions;

public static class ObjectExtension
{
    /// <summary>
    /// 复制对象的属性值，生成一个新的对象
    /// </summary>
    /// <typeparam name="TConvert"></typeparam>
    /// <param name="entity"></param>
    /// <returns></returns>
    public static TConvert Copy<TConvert>(this object entity) where TConvert : new()
    {
        var convertProperties = TypeDescriptor.GetProperties(typeof(TConvert)).Cast<PropertyDescriptor>();
        var entityProperties = TypeDescriptor.GetProperties(entity).Cast<PropertyDescriptor>();

        var convert = new TConvert();

        foreach (var entityProperty in entityProperties)
        {
            var property = entityProperty;
            var convertProperty = convertProperties.FirstOrDefault(prop => prop.Name == property.Name);
            if (convertProperty != null && entityProperty.GetValue(entity) != null)
            {
                try
                {
                    convertProperty.SetValue(convert, Convert.ChangeType(entityProperty.GetValue(entity), convertProperty.PropertyType));
                }
                catch
                {
                }
            }
        }

        return convert;
    }

    public static TOut TransReflection<TIn, TOut>(TIn tIn)
    {
        TOut tOut = Activator.CreateInstance<TOut>();
        foreach (var itemOut in tOut.GetType().GetProperties())
        {
            var itemIn = tIn.GetType().GetProperties().Where(i => i.Name == itemOut.Name).FirstOrDefault();
            if (itemIn != null)
            {
                itemOut.SetValue(tOut, itemIn.GetValue(tIn));
            }
        }
        return tOut;
    }
}