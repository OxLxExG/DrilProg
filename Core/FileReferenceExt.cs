using Global;
using System;
using System.Collections.Generic;
using System.Text;

namespace Core
{
    public static class FileReferenceExtensions
    {
        public static FileReference? FindByPath(this FileReference? root, string? path)
        {
            if (root == null || string.IsNullOrWhiteSpace(path))
                return null;

            // Проверяем текущий узел
            // Используем OrdinalIgnoreCase, так как пути в Windows обычно регистронезависимы
            if (string.Equals(root.FullPath, path, StringComparison.OrdinalIgnoreCase))
                return root;

            // Если есть дети, ищем в них рекурсивно
            if (root.Children != null)
            {
                foreach (var child in root.Children)
                {
                    var found = child.FindByPath(path);
                    if (found != null)
                        return found;
                }
            }

            return null;
        }
        public static FileReference FindIVM(this FileReference root)
        {
            if (root.Children == null)
                throw new InvalidOperationException($"FileReference '{root.FullPath ?? root.ModelType?.Name ?? "<unknown>"}' has no children to find IVMDoc.");
            var vmDocs = root.Children
                .Where(child => child.Model is IVMDoc)
                .ToArray();
            if (vmDocs.Length != 1)
                throw new InvalidOperationException(
                    $"FileReference '{root.FullPath ?? root.ModelType?.Name ?? "<unknown>"}' must contain exactly one child IVMDoc, found {vmDocs.Length}.");
            return vmDocs[0];
        }
        public static FileReference Dispose(this FileReference root)
        {
            (root.Model as IDisposable)?.Dispose();
            if (root.Children != null)
            {
                foreach (var child in root.Children)
                {
                    child.Dispose();
                }
            }
            return root;
        }
    }
}
