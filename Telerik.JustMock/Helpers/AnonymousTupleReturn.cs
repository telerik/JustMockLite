/*
 JustMock Lite
 Copyright © 2026 Progress Software Corporation

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

   http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Telerik.JustMock.Core;
using Telerik.JustMock.Core.MatcherTree;

namespace Telerik.JustMock.Helpers
{
    internal static class AnonymousTupleReturn
    {
        internal static bool TryConvert(MethodInfo method, object value, bool canSetInitialReturn, out object converted)
        {
            converted = null;
            var returnType = method.ReturnType;
            if (value == null || !returnType.IsGenericType || returnType.ContainsGenericParameters
                || !IsSupportedTupleDefinition(returnType.GetGenericTypeDefinition()))
                return false;

            var elementTypes = returnType.GetGenericArguments();
            if (elementTypes.Any(ContainsValueTuple))
                return false;

            var sourceType = value.GetType();
            if (!sourceType.IsClass || !sourceType.IsSealed || sourceType.IsVisible
                || !sourceType.Name.StartsWith("<>f__AnonymousType", StringComparison.Ordinal)
                || !ValueMatcher.IsAnonymousType(sourceType))
                return false;

            var attributes = method.ReturnParameter.GetCustomAttributes(typeof(TupleElementNamesAttribute), false);
            if (attributes.Length != 1)
                return false;

            var names = ((TupleElementNamesAttribute)attributes[0]).TransformNames;
            if (names.Count != elementTypes.Length)
                return false;

            var nameSet = new HashSet<string>(StringComparer.Ordinal);
            foreach (var name in names)
            {
                if (String.IsNullOrEmpty(name) || !nameSet.Add(name))
                    return false;
            }

            if (!canSetInitialReturn)
                throw new MockException("An anonymous constant can only configure the first return of an unordered arrangement. Use a typed tuple for chained or ordered returns.");

            var properties = new Dictionary<string, PropertyInfo>(StringComparer.Ordinal);
            foreach (var property in sourceType.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                if (property.GetGetMethod() == null || property.GetSetMethod(true) != null
                    || property.GetIndexParameters().Length != 0 || properties.ContainsKey(property.Name))
                    throw ShapeError(elementTypes, names, "malformed anonymous type property metadata");

                properties.Add(property.Name, property);
            }

            var orderedProperties = new PropertyInfo[elementTypes.Length];
            for (int i = 0; i < elementTypes.Length; i++)
            {
                var name = names[i];
                PropertyInfo property;
                if (!properties.TryGetValue(name, out property))
                {
                    var reason = $"missing property '{name}'";
                    var caseMatch = properties.Keys
                        .Where(key => String.Equals(key, name, StringComparison.OrdinalIgnoreCase))
                        .OrderBy(key => key, StringComparer.Ordinal)
                        .FirstOrDefault();
                    if (caseMatch != null)
                        reason += $" (found '{caseMatch}'; names are case-sensitive)";

                    throw ShapeError(elementTypes, names, reason);
                }

                if (property.PropertyType != elementTypes[i])
                    throw ShapeError(elementTypes, names,
                        $"property '{name}' has type '{property.PropertyType}'; expected '{elementTypes[i]}'");

                orderedProperties[i] = property;
            }

            var extraName = properties.Keys.Where(name => !nameSet.Contains(name))
                .OrderBy(name => name, StringComparer.Ordinal)
                .FirstOrDefault();
            if (extraName != null)
                throw ShapeError(elementTypes, names, $"unexpected property '{extraName}'");

            var constructor = returnType.GetConstructor(elementTypes);
            if (constructor == null)
                throw ShapeError(elementTypes, names, "declared tuple constructor not found");

            var arguments = new object[elementTypes.Length];
            for (int i = 0; i < arguments.Length; i++)
                arguments[i] = orderedProperties[i].GetValue(value, null);

            converted = constructor.Invoke(arguments);
            return true;
        }

        private static bool IsSupportedTupleDefinition(Type type)
        {
            return type == typeof(ValueTuple<,>) || type == typeof(ValueTuple<,,>)
                || type == typeof(ValueTuple<,,,>) || type == typeof(ValueTuple<,,,,>)
                || type == typeof(ValueTuple<,,,,,>) || type == typeof(ValueTuple<,,,,,,>);
        }

        private static bool ContainsValueTuple(Type type)
        {
            if (type == typeof(ValueTuple))
                return true;

            if (type.HasElementType)
                return ContainsValueTuple(type.GetElementType());

            if (!type.IsGenericType)
                return false;

            var definition = type.GetGenericTypeDefinition();
            return IsSupportedTupleDefinition(definition) || definition == typeof(ValueTuple<>)
                || definition == typeof(ValueTuple<,,,,,,,>) || type.GetGenericArguments().Any(ContainsValueTuple);
        }

        private static MockException ShapeError(Type[] elementTypes, IList<string> names, string reason)
        {
            var shape = String.Join(", ", elementTypes.Select((type, index) => $"{type} {names[index]}"));
            return new MockException($"Cannot use an anonymous constant as return value. Expected tuple ({shape}): {reason}.");
        }
    }
}
