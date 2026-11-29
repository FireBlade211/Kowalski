using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace Kowalski.Helpers
{
    public static class ControlHelper
    {
        public static IEnumerable<GridItem> EnumGridItems(this PropertyGrid grid)
        {
            GridItem? root = grid.SelectedGridItem;

            if (root == null)
                yield break;

            while (root.Parent != null)
                root = root.Parent;

            yield return root;

            foreach (GridItem item in EnumerateChildren(root))
                yield return item;
        }

        private static IEnumerable<GridItem> EnumerateChildren(GridItem parent)
        {
            foreach (GridItem child in parent.GridItems)
            {
                yield return child;

                foreach (GridItem descendant in EnumerateChildren(child))
                    yield return descendant;
            }
        }

        public static IEnumerable<string> EnumTreeStrings(this TreeNodeCollection col)
        {
            foreach (var node in col.Cast<TreeNode>())
            {
                yield return node.Text;

                foreach (var child in EnumTreeStrings(node.Nodes))
                    yield return child;
            }
        }
    }
}
