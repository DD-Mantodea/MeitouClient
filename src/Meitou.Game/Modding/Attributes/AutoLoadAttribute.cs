using System;
using System.Collections.Generic;
using System.Linq;
using Meitou.Game.Modding;
using Meitou.Game.Modding.Interfaces;

namespace Meitou.Game.Modding.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Interface, AllowMultiple = true, Inherited = true)]
public sealed class AutoLoadAttribute : Attribute
{
    private static readonly AutoLoadAttribute Default = new();

    public bool Value { get; }

    public ModSide Side { get; set; } = ModSide.Both;

    public bool NeedsAutoLoad => Value && ModLoader.IsSideActive(Side);

    public AutoLoadAttribute(bool value = true)
    {
        Value = value;
    }

    public static AutoLoadAttribute GetValue(Type type)
    {
        object[] all = type.GetCustomAttributes(typeof(AutoLoadAttribute), true);

        return (AutoLoadAttribute?)all.FirstOrDefault() ?? Default;
    }
}
