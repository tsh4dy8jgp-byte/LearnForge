using System.Collections;
using NUnit.Framework;
using NUnit.Framework.Interfaces;

public static class Shop
{
    public static string[] Roles = ["guest", "admin"];
}

[AttributeUsage(AttributeTargets.Parameter)]
public sealed class RolesAttribute : NUnitAttribute, IParameterDataSource
{
    public IEnumerable GetData(IParameterInfo parameter)
    {
        // lab:begin Step 6: the roles that the shop has today.
        return Shop.Roles;
        // lab:end
    }
}
