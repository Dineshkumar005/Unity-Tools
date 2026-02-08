using System.Collections.Generic;
using System.Linq;

namespace Dk_Utils.EditorTools {
    public sealed class NavigationTree<T> {
        public sealed class Node {
            public string Name;
            public string FullPath;
            public Node Parent;
            public Dictionary<string, Node> Children = new();
            public T Item;

            public bool IsFolder => EqualityComparer<T>.Default.Equals(Item, default);

            public Node(string name, Node parent) {
                Name = name;
                Parent = parent;
                FullPath = parent == null ? "/" : parent.FullPath + name + "/";
            }
        }

        public Node Root { get; private set; }

        #region Build / Insert
        public void Build(IEnumerable<(string path, T item)> items) {
            Root = new Node("", null);
            foreach (var (path, item) in items)
                Insert(path, item);
        }

        private void Insert(string fullPath, T item) {
            var node = Root;
            int i = 1;
            Node last = null;

            while (i < fullPath.Length) {
                int slash = fullPath.IndexOf('/', i);
                if (slash < 0) break;

                string part = fullPath.Substring(i, slash - i);

                if (!string.IsNullOrEmpty(part)) {
                    if (!node.Children.TryGetValue(part, out var child)) {
                        child = new Node(part, node);
                        node.Children.Add(part, child);
                    }

                    node = child;
                    last = child;
                }

                i = slash + 1;
            }

            if (last != null)
                last.Item = item;
        }
        #endregion

        #region Find
        public Node Find(string path) {
            if (string.IsNullOrEmpty(path) || path == "/")
                return Root;

            var node = Root;
            int i = 1;

            while (i < path.Length) {
                int slash = path.IndexOf('/', i);
                if (slash < 0) return null;

                string part = path.Substring(i, slash - i);
                if (!node.Children.TryGetValue(part, out node))
                    return null;

                i = slash + 1;
            }

            return node;
        }
        #endregion
    }
}
