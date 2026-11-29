using System;
using System.Collections.Generic;
using System.Reflection.Metadata;
using System.Text;

namespace Kowalski.Helpers
{
    public static class ClipboardHelper
    {
        public const string DictFormatName = "FireBlade-Kowalski.PList.Dict";
        public const string ArrayFormatName = "FireBlade-Kowalski.PList.Array";
        public const string SetFormatName = "FireBlade-Kowalski.PList.Set";
        public const string PropFormatName = "FireBlade-Kowalski.PList.Property";

        public struct ClipboardData
        {
            public string Key { get; set; }
            public object Value { get; set; }

            public readonly override string ToString() => $"[{Key}]: {StringHelper.ConvertToString(Value)}";
        }

        //public static Func<TypeName, Type?> CreateTypeResolver(Type type)
        //    => Type? (TypeName name) => type;

        //public static Func<TypeName, Type?> CreateTypeResolver<T>() => CreateTypeResolver(typeof(T));

        public static Type? ResolveType<T>(TypeName name) => typeof(T);
    }
}
