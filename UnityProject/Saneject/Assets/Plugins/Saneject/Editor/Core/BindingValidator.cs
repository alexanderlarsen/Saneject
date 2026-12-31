using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Plugins.Saneject.Editor.Data.Errors;
using Plugins.Saneject.Editor.Data.Graph.Nodes;
using Plugins.Saneject.Editor.Data.Injection;
using Plugins.Saneject.Editor.Utilities;
using UnityEditor;
using Component = UnityEngine.Component;

namespace Plugins.Saneject.Editor.Core
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static class BindingValidator
    {
        public static void ValidateBindings(
            InjectionContext context,
            InjectionProgressTracker progressTracker)
        {
            progressTracker.BeginSegment(stepCount: context.ActiveBindingNodes.Count);

            HashSet<BindingNode> existingBindings = new();

            foreach (BindingNode binding in context.ActiveBindingNodes)
            {
                progressTracker.UpdateInfoText($"Validating binding: {SignatureUtility.GetBindingSignature(binding)}");
                ValidateBinding(binding, context, existingBindings);
                progressTracker.NextStep();
            }
        }

        private static void ValidateBinding(
            BindingNode bindingNode,
            InjectionContext context,
            HashSet<BindingNode> existingBindings)
        {
            List<InjectionError> errors = new();

            if (!existingBindings.Add(bindingNode))
                errors.Add
                (
                    new InvalidBindingError
                    (
                        bindingNode: bindingNode,
                        reason: "Duplicate or ambiguous binding within same Scope detected"
                    )
                );

            switch (bindingNode)
            {
                case ComponentBindingNode componentBinding:
                {
                    if (componentBinding.ConcreteType != null && !typeof(Component).IsAssignableFrom(componentBinding.ConcreteType))
                        errors.Add
                        (
                            new InvalidBindingError
                            (
                                bindingNode: bindingNode,
                                reason: $"Component binding type '{componentBinding.ConcreteType.Name}' is not a Unity Component. Component bindings must resolve UnityEngine.Component types."
                            )
                        );

                    break;
                }

                case AssetBindingNode assetBinding:
                {
                    if (assetBinding.ConcreteType != null && typeof(Component).IsAssignableFrom(assetBinding.ConcreteType))
                        errors.Add
                        (
                            new InvalidBindingError
                            (
                                bindingNode: bindingNode,
                                reason: $"Asset binding type '{assetBinding.ConcreteType.Name}' derives from Component. Assets must be ScriptableObjects, prefabs, or other UnityEngine.Object assets."
                            )
                        );
                    else if (assetBinding.ResolveFromInstances != null && assetBinding.ResolveFromInstances.Any(x => x != null && !EditorUtility.IsPersistent(x)))
                        errors.Add
                        (
                            new InvalidBindingError
                            (
                                bindingNode: bindingNode,
                                reason: "Asset binding configured with non-asset objects."
                            )
                        );

                    break;
                }
            }

            if (bindingNode.FromMethodException != null)
                errors.Add
                (
                    new InvalidBindingError
                    (
                        bindingNode: bindingNode,
                        reason: "FromMethod(...) threw an exception.",
                        exception: bindingNode.FromMethodException
                    )
                );

            if (bindingNode.InterfaceType is { IsInterface: false })
                errors.Add
                (
                    new InvalidBindingError
                    (
                        bindingNode: bindingNode,
                        reason: $"Binding interface type '{bindingNode.InterfaceType.FullName}' is not an interface."
                    )
                );

            if (bindingNode.InterfaceType != null &&
                bindingNode.ConcreteType != null &&
                bindingNode.InterfaceType.IsInterface &&
                !bindingNode.InterfaceType.IsAssignableFrom(bindingNode.ConcreteType))
                errors.Add
                (
                    new InvalidBindingError
                    (
                        bindingNode: bindingNode,
                        reason: $"Concrete type '{bindingNode.ConcreteType.Name}' does not implement interface '{bindingNode.InterfaceType.Name}'."
                    )
                );

            if (!bindingNode.LocatorStrategySpecified)
                errors.Add
                (
                    new InvalidBindingError
                    (
                        bindingNode: bindingNode,
                        reason: "Binding has no locator strategy (e.g. FromScopeSelf, FromAnywhere)."
                    )
                );

            context.RegisterErrors(errors);

            if (errors.Count == 0)
                context.RegisterValidBinding(bindingNode);
        }
    }
}