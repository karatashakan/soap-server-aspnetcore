namespace SoapServer.AspNetCore.Extensions;

internal static class ReflectionExtensions
{
    internal static object? GetPropertyOrFieldValue(this MemberInfo memberInfo, object obj) => memberInfo switch
    {
        FieldInfo field => field.GetValue(obj),
        PropertyInfo property when property.GetIndexParameters().Length == 0 => property.GetValue(obj),
        _ => throw new NotSupportedException($"Unable to get value out of member with type {memberInfo.GetType()}")
    };

    internal static Type GetPropertyOrFieldType(this MemberInfo memberInfo) => memberInfo switch
    {
        FieldInfo field => field.FieldType,
        PropertyInfo property when property.GetIndexParameters().Length == 0 => property.PropertyType,
        _ => throw new NotSupportedException($"Unable to get type out of member with type {memberInfo.GetType()}")
    };

    public static IEnumerable<MemberInfo> GetPropertyOrFieldMembers(this Type type) =>
        type.GetFields()
        .Cast<MemberInfo>()
        .Concat(type.GetProperties());

    public static IEnumerable<MemberInfo> GetMembersWithAttribute<TAttribute>(this Type type) where TAttribute : Attribute
    {
        return type.GetPropertyOrFieldMembers().Where(x => x.GetCustomAttribute<TAttribute>() != null);
    }
}
