// Copyright 2004-2021,2026 Castle Project - http://www.castleproject.org/
// 
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// 
//     http://www.apache.org/licenses/LICENSE-2.0
// 
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

namespace Telerik.JustMock.Core.Castle.DynamicProxy.Generators
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;

    internal class MethodSignatureComparer : IEqualityComparer<MethodInfo>
    {
        public static readonly MethodSignatureComparer Instance = new MethodSignatureComparer();

        private static readonly Type preserveBaseOverridesAttribute = Type.GetType("System.Runtime.CompilerServices.PreserveBaseOverridesAttribute", throwOnError: false);

        public bool EqualGenericParameters(MethodInfo x, MethodInfo y)
        {
            if (x.IsGenericMethod != y.IsGenericMethod)
            {
                return false;
            }

            if (x.IsGenericMethod)
            {
                var xArgs = x.GetGenericArguments();
                var yArgs = y.GetGenericArguments();

                if (xArgs.Length != yArgs.Length)
                {
                    return false;
                }

                for (var i = 0; i < xArgs.Length; ++i)
                {
                    if (xArgs[i].IsGenericParameter != yArgs[i].IsGenericParameter)
                    {
                        return false;
                    }

                    if (!xArgs[i].IsGenericParameter && !xArgs[i].Equals(yArgs[i]))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        public bool EqualParameters(MethodInfo x, MethodInfo y)
        {
            var xArgs = x.GetParameters();
            var yArgs = y.GetParameters();

            if (xArgs.Length != yArgs.Length)
            {
                return false;
            }

            for (var i = 0; i < xArgs.Length; ++i)
            {
                if (!EqualSignatureTypes(xArgs[i].ParameterType, yArgs[i].ParameterType))
                {
                    return false;
                }
            }

            return true;
        }

        public bool EqualReturnTypes(MethodInfo x, MethodInfo y)
        {
            if (EqualSignatureTypes(x.ReturnType, y.ReturnType))
            {
                return true;
            }

            // This enables covariant method returns for .NET 5 and newer.
            // No need to check for runtime support, since such methods are marked with a custom attribute;
            // see https://github.com/dotnet/runtime/blob/main/docs/design/features/covariant-return-methods.md.
            if (preserveBaseOverridesAttribute != null)
            {
                return (x.IsDefined(preserveBaseOverridesAttribute, inherit: false) && IsAssignableReturnType(y, x))
                    || (y.IsDefined(preserveBaseOverridesAttribute, inherit: false) && IsAssignableReturnType(x, y));
            }

            return false;
        }

        public bool IsAssignableReturnType(MethodInfo baseMethod, MethodInfo derivedMethod)
        {
            var commonGenericArguments = baseMethod.IsGenericMethod
                ? baseMethod.GetGenericArguments()
                : Type.EmptyTypes;
            var baseReturnType = NormalizeMethodGenericParameters(baseMethod.ReturnType, commonGenericArguments);
            var derivedReturnType = NormalizeMethodGenericParameters(derivedMethod.ReturnType, commonGenericArguments);
            if (baseReturnType == null || derivedReturnType == null)
            {
                return false;
            }

            if (baseReturnType.IsAssignableFrom(derivedReturnType))
            {
                return true;
            }

            for (var candidateType = derivedReturnType; candidateType != null; candidateType = candidateType.BaseType)
            {
                if (EqualSignatureTypes(baseReturnType, candidateType)
                    || candidateType.GetInterfaces().Any(type => EqualSignatureTypes(baseReturnType, type)))
                {
                    return true;
                }
            }
            return false;
        }

        private bool EqualSignatureTypes(Type x, Type y)
        {
            if (x.HasElementType || y.HasElementType)
            {
                if (x.HasElementType != y.HasElementType
                    || x.IsArray != y.IsArray
                    || x.IsByRef != y.IsByRef
                    || x.IsPointer != y.IsPointer
                    || x.IsArray && (x.GetArrayRank() != y.GetArrayRank()
                        || IsVectorArray(x) != IsVectorArray(y)))
                {
                    return false;
                }
                return EqualSignatureTypes(x.GetElementType(), y.GetElementType());
            }

            if (x.IsGenericParameter != y.IsGenericParameter)
            {
                return false;
            }
            else if (x.IsGenericType != y.IsGenericType)
            {
                return false;
            }

            if (x.IsGenericParameter)
            {
                if (x.GenericParameterPosition != y.GenericParameterPosition)
                {
                    return false;
                }
            }
            else if (x.IsGenericType)
            {
                var xGenericTypeDef = x.GetGenericTypeDefinition();
                var yGenericTypeDef = y.GetGenericTypeDefinition();

                if (xGenericTypeDef != yGenericTypeDef)
                {
                    return false;
                }

                var xArgs = x.GetGenericArguments();
                var yArgs = y.GetGenericArguments();

                if (xArgs.Length != yArgs.Length)
                {
                    return false;
                }

                for (var i = 0; i < xArgs.Length; ++i)
                {
                    if(!EqualSignatureTypes(xArgs[i], yArgs[i])) return false;
                }
            }
            else
            {
                if (!x.Equals(y))
                {
                    return false;
                }
            }
            return true;
        }

        private static Type NormalizeMethodGenericParameters(Type type, Type[] genericArguments)
        {
            if (type.IsGenericParameter && type.DeclaringMethod != null)
            {
                return genericArguments[type.GenericParameterPosition];
            }

            if (type.HasElementType)
            {
                var elementType = NormalizeMethodGenericParameters(type.GetElementType(), genericArguments);
                if (elementType == null)
                {
                    return null;
                }

                if (type.IsArray)
                {
                    return IsVectorArray(type)
                        ? elementType.MakeArrayType()
                        : elementType.MakeArrayType(type.GetArrayRank());
                }
                if (type.IsByRef)
                {
                    return elementType.MakeByRefType();
                }
                return elementType.MakePointerType();
            }

            if (type.IsGenericType)
            {
                var genericArgumentsToNormalize = type.GetGenericArguments();
                for (var i = 0; i < genericArgumentsToNormalize.Length; ++i)
                {
                    genericArgumentsToNormalize[i] = NormalizeMethodGenericParameters(
                        genericArgumentsToNormalize[i], genericArguments);
                    if (genericArgumentsToNormalize[i] == null)
                    {
                        return null;
                    }
                }

                var genericTypeDefinition = type.GetGenericTypeDefinition();
                try
                {
                    return genericTypeDefinition.MakeGenericType(genericArgumentsToNormalize);
                }
                catch (ArgumentException)
                {
                    // A substituted method parameter may not satisfy this type's constraints.
                    return null;
                }
            }

            return type;
        }

        private static bool IsVectorArray(Type type)
        {
            return type.IsArray && type == type.GetElementType().MakeArrayType();
        }

        public bool Equals(MethodInfo x, MethodInfo y)
        {
            if (x == null && y == null)
            {
                return true;
            }

            if (x == null || y == null)
            {
                return false;
            }

            return EqualNames(x, y) &&
                   EqualGenericParameters(x, y) &&
                   EqualReturnTypes(x, y) &&
                   EqualParameters(x, y);
        }

        public int GetHashCode(MethodInfo obj)
        {
            return obj.Name.GetHashCode() ^ obj.GetParameters().Length; // everything else would be too cumbersome
        }

        private bool EqualNames(MethodInfo x, MethodInfo y)
        {
            return x.Name == y.Name;
        }
    }
}