using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Dk_Utils.Inventory.Editor {
    internal class ItemDatabaseUtility {

        private static readonly List<string> nameBuffer = new List<string>();

        public static ItemCategory GetCategory(ItemDatabase itemDatabase, int categoryId) {
            foreach (var category in itemDatabase.itemCategories) {
                if (category.ID == categoryId) {
                    return category;
                }
            }
            return null;
        }

        public static bool HaveDuplicateItemNames(ItemDatabase itemDatabase, int index) {
            if (index < 0 || itemDatabase.items.Count <= index) {
                return false;
            }

            var item = itemDatabase.items[index].item;
            if (item == null) {
                return false;
            }

            return HaveDuplicateItemNames(itemDatabase, index, item.name);
        }

        public static bool HaveDuplicateItemNames(ItemDatabase itemDatabase, int index, string itemName) {
            for (int i = 0; i < itemDatabase.items.Count; i++) {
                var checkItem = itemDatabase.items[i].item;
                if (i == index || checkItem == null) {
                    continue;
                }

                if (string.Equals(itemName, checkItem.name, StringComparison.OrdinalIgnoreCase)) {
                    return true;
                }
            }

            return false;
        }

        public static string GetUniqueName(string baseName, IEnumerable<string> existingNames) {
            int index = 0;
            string name = baseName;

            while (existingNames.Contains(name)) {
                index++;
                name = $"{baseName} {index}";
            }

            return name;
        }

        public static string GetUniqueCategoryName(ItemDatabase itemDatabase) {
            nameBuffer.Clear();

            foreach (var category in itemDatabase.itemCategories) {
                nameBuffer.Add(category.name);
            }

            return GetUniqueName("Category", nameBuffer);
        }

        public static string GetUniqueGroupName(ItemDatabase itemDatabase) {
            nameBuffer.Clear();

            foreach (var group in itemDatabase.itemGroups) {
                nameBuffer.Add(group.name);
            }

            return GetUniqueName("Group", nameBuffer);
        }

        public static bool HaveDuplicateCategoryNames(ItemDatabase itemDatabase, string name) {
            bool nameFound = false;

            foreach (var category in itemDatabase.itemCategories) {
                if (category.name == name) {
                    if (nameFound) {
                        return true;
                    }
                    nameFound = true;
                }
            }

            return false;
        }

        public static bool HaveDuplicateGroupNames(ItemDatabase itemDatabase, string name) {
            bool nameFound = false;

            foreach (var group in itemDatabase.itemGroups) {
                if (group.name == name) {
                    if (nameFound) {
                        return true;
                    }
                    nameFound = true;
                }
            }
            return false;
        }
    }
}
