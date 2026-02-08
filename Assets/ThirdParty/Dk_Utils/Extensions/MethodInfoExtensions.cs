using System;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace Dk_Utils.Extensions {
    public static class MethodInfoExtensions {
        public static string GetMethodId(this MethodInfo method) {
            if (method == null)
                throw new ArgumentNullException(nameof(method));

            // Build a unique signature string
            var declaringType = method.DeclaringType?.FullName ?? "<global>";
            var parameters = string.Join(",", method.GetParameters()
                .Select(p => p.ParameterType.FullName));
            var returnType = method.ReturnType.FullName;

            // Include generic arguments if any
            string genericArgs = method.IsGenericMethod
                ? $"<{string.Join(",", method.GetGenericArguments().Select(a => a.FullName))}>"
                : "";

            string signature = $"{declaringType}.{method.Name}{genericArgs}({parameters})->{returnType}";

            // Compute a stable SHA256 hash of the signature
            using (var sha = SHA256.Create()) {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(signature));
                // Convert to compact hex string
                return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
            }
        }
    }

}