using System;
using System.Reflection;
using System.Text;

namespace Abp.SQLHelper
{
    /// <summary>
    /// 扩展方法类
    /// </summary>
    public static class Extensions
    {
        /// <summary>
        /// 检查类型是否为指定的泛型类型定义或实现了该泛型接口
        /// </summary>
        /// <param name="type">要检查的类型</param>
        /// <param name="genericTypeDefinition">泛型类型定义</param>
        /// <returns>如果类型是指定的泛型类型定义或实现了该泛型接口，则返回 true</returns>
        public static bool IsOrHasGenericInterfaceTypeOf(this Type type, Type genericTypeDefinition)
        {
            return type.GetTypeWithGenericTypeDefinitionOf(genericTypeDefinition) != null;
        }

        /// <summary>
        /// 获取类型中具有指定泛型类型定义的类型
        /// </summary>
        /// <param name="type">要检查的类型</param>
        /// <param name="genericTypeDefinition">泛型类型定义</param>
        /// <returns>如果找到则返回对应的类型，否则返回 null</returns>
        public static Type GetTypeWithGenericTypeDefinitionOf(this Type type, Type genericTypeDefinition)
        {
            foreach (var t in type.GetInterfaces())
            {
                if (t.GetTypeInfo().IsGenericType && t.GetGenericTypeDefinition() == genericTypeDefinition)
                {
                    return t;
                }
            }

            var genericType = type.GetGenericType();
            if (genericType != null && genericType.GetGenericTypeDefinition() == genericTypeDefinition)
            {
                return genericType;
            }

            return null;
        }

        /// <summary>
        /// 获取类型的泛型类型
        /// </summary>
        /// <param name="type">要检查的类型</param>
        /// <returns>如果类型是泛型类型则返回该类型，否则返回 null</returns>
        public static Type GetGenericType(this Type type)
        {
            while (type != null)
            {
                if (type.GetTypeInfo().IsGenericType)
                    return type;

                type = type.GetTypeInfo().BaseType;
            }
            return null;
        }

        /// <summary>
        /// 拼接Like语句
        /// </summary>
        /// <param name="colnames"></param>
        /// <param name="keywords"></param>
        /// <returns></returns>
        public static string BuildLikeCode(this string[] colnames, string keywords)
        {
            var sb = new StringBuilder();

            for (var i = 0; i < colnames.Length; i++)
            {
                if (i != 0)
                    sb.Append(" or ");

                sb.Append(colnames[i]).Append(" like ('%").Append(keywords).Append("%')");
            }

            return sb.ToString();
        }
    }
}
