using Core;
using Global;
using System;
using System.Linq;

namespace HorizontDrilling
{
    /// <summary>
    /// Логический "клей" между моделью и VM-документом.
    /// </summary>
    public static class ProjectLinker
    {
        public static void Link(FileReference? node)
        {
            if (node?.Model == null) return;

            if (node.Model is ModelAbstract model)
                LinkModelToViewModel(node, model);

            if (node.Children == null) return;
            foreach (var child in node.Children)
                Link(child);
        }

        private static void LinkModelToViewModel(FileReference node, ModelAbstract model)
        {
            var vmDocs = node.Children?
                .Where(child => child.Model is IVMDoc)
                .Select(child => (IVMDoc)child.Model!)
                .ToArray() ?? Array.Empty<IVMDoc>();

            if (vmDocs.Length != 1)
                throw new InvalidOperationException(
                    $"FileReference '{node.FullPath ?? node.ModelType?.Name ?? "<unknown>"}' must contain exactly one child IVMDoc, found {vmDocs.Length}.");

            var vmDoc = vmDocs[0];
            var delay = (vmDoc as ISuppressDirtyDoc)?.DelayDirty();
            try
            {
                vmDoc.SetModel(model);
                vmDoc.SyncWithModel();
            }
            finally
            {
                delay?.Dispose();
            }
        }
    }
}
