using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Plugins.Saneject.Editor.Data.BatchInjection;
using Plugins.Saneject.Editor.Data.Errors;
using Plugins.Saneject.Editor.Data.Graph.Nodes;

namespace Plugins.Saneject.Editor.Data.Injection
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class InjectionResults
    {
        private readonly List<InjectionError> errors = new();
        private readonly List<BindingNode> unusedBindingNodes = new();

        public InjectionResults()
        {
        }

        public InjectionResults(
            IReadOnlyCollection<InjectionError> errors,
            IReadOnlyCollection<BindingNode> unusedBindingNodes,
            int injectedFieldCount,
            int injectedPropertyCount,
            int injectedMethodCount,
            int scopesProcessedCount)
        {
            this.errors.AddRange(errors);
            this.unusedBindingNodes.AddRange(unusedBindingNodes);
            InjectedFieldCount = injectedFieldCount;
            InjectedPropertyCount = injectedPropertyCount;
            InjectedMethodCount = injectedMethodCount;
            ScopesProcessedCount = scopesProcessedCount;
        }

        public IReadOnlyCollection<InjectionError> Errors => errors;
        public IReadOnlyCollection<BindingNode> UnusedBindingNodes => unusedBindingNodes;

        public int InjectedFieldCount { get; private set; }
        public int InjectedPropertyCount { get; private set; }
        public int InjectedMethodCount { get; private set; }
        public int ScopesProcessedCount { get; private set; }

        public void AddToResults(InjectionResults results)
        {
            errors.AddRange(results.Errors);
            unusedBindingNodes.AddRange(results.UnusedBindingNodes);
            InjectedFieldCount += results.InjectedFieldCount;
            InjectedPropertyCount += results.InjectedPropertyCount;
            InjectedMethodCount += results.InjectedMethodCount;
            ScopesProcessedCount += results.ScopesProcessedCount;
        }

        public InjectionStatus GetStatus()
        {
            if (errors.Count(error => !error.SuppressError) > 0)
                return InjectionStatus.Error;

            return unusedBindingNodes.Count > 0
                ? InjectionStatus.Warning
                : InjectionStatus.Success;
        }
    }
}