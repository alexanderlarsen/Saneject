using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Plugins.Saneject.Editor.Data.Errors;
using Plugins.Saneject.Editor.Data.Graph.Nodes;
using Plugins.Saneject.Editor.Extensions;

// ReSharper disable LoopCanBePartlyConvertedToQuery

namespace Plugins.Saneject.Editor.Data.Injection
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class InjectionContext
    {
        private readonly HashSet<BindingNode> usedBindings = new();
        private readonly HashSet<BindingNode> unusedBindingNodes = new();
        private readonly HashSet<BindingNode> validBindingNodes = new();
        private readonly Dictionary<FieldNode, object> fieldNodeResolutionMap = new();
        private readonly Dictionary<MethodNode, IReadOnlyList<object>> methodNodeResolutionMap = new();
        private readonly List<InjectionError> errors = new();

        public InjectionContext(
            IReadOnlyCollection<TransformNode> activeTransformNodes,
            InjectionProgressTracker progressTracker)
        {
            progressTracker.BeginSegment(stepCount: 4);
            progressTracker.UpdateInfoText("Creating injection context: Finding transforms");

            ActiveTransformNodes = activeTransformNodes;

            progressTracker.NextStep();
            progressTracker.UpdateInfoText("Creating injection context: Filtering transforms");

            ActiveComponentNodes = ActiveTransformNodes
                .EnumerateAllComponentNodes()
                .ToList();

            progressTracker.NextStep();
            progressTracker.UpdateInfoText("Creating injection context: Filtering scopes");

            ActiveScopeNodes = ActiveTransformNodes
                .EnumerateAllScopeNodes()
                .ToList();

            progressTracker.NextStep();
            progressTracker.UpdateInfoText("Creating injection context: Filtering bindings");

            ActiveBindingNodes = ActiveScopeNodes
                .EnumerateAllBindingNodes()
                .ToList();

            progressTracker.NextStep();
        }

        public IReadOnlyCollection<TransformNode> ActiveTransformNodes { get; }
        public IReadOnlyCollection<ComponentNode> ActiveComponentNodes { get; }
        public IReadOnlyCollection<ScopeNode> ActiveScopeNodes { get; }
        public IReadOnlyCollection<BindingNode> ActiveBindingNodes { get; }
        public IReadOnlyCollection<BindingNode> ValidBindingNodes => validBindingNodes;
        public IReadOnlyCollection<BindingNode> UsedBindings => usedBindings;
        public IReadOnlyCollection<BindingNode> UnusedBindingNodes => unusedBindingNodes;
        public IReadOnlyDictionary<FieldNode, object> FieldNodeResolutionMap => fieldNodeResolutionMap;
        public IReadOnlyDictionary<MethodNode, IReadOnlyList<object>> MethodNodeResolutionMap => methodNodeResolutionMap;
        public IReadOnlyCollection<InjectionError> Errors => errors;

        public void RegisterValidBinding(BindingNode bindingNode)
        {
            validBindingNodes.Add(bindingNode);
        }

        public void RegisterUsedBinding(BindingNode bindingNode)
        {
            usedBindings.Add(bindingNode);
        }

        public void RegisterError(InjectionError error)
        {
            errors.Add(error);
        }

        public void RegisterErrors(IEnumerable<InjectionError> errors)
        {
            this.errors.AddRange(errors);
        }

        public void RegisterFieldDependency(
            FieldNode fieldNode,
            object dependency)
        {
            fieldNodeResolutionMap[fieldNode] = dependency;
        }

        public void RegisterMethodDependencies(
            MethodNode methodNode,
            IEnumerable<object> dependencies)
        {
            methodNodeResolutionMap[methodNode] = dependencies.ToList();
        }

        public InjectionResults GetResults()
        {
            unusedBindingNodes.Clear();

            foreach (BindingNode bindingNode in ActiveBindingNodes)
                if (!usedBindings.Contains(bindingNode))
                    unusedBindingNodes.Add(bindingNode);

            return new InjectionResults
            (
                errors: errors,
                unusedBindingNodes: unusedBindingNodes.Where(b => validBindingNodes.Contains(b)).ToList().AsReadOnly(),
                injectedFieldCount: fieldNodeResolutionMap
                    .Keys
                    .Count(field => !field.IsPropertyBackingField),
                injectedPropertyCount: fieldNodeResolutionMap
                    .Keys
                    .Count(field => field.IsPropertyBackingField),
                injectedMethodCount: methodNodeResolutionMap.Count,
                scopesProcessedCount: ActiveScopeNodes.Count
            );
        }
    }
}