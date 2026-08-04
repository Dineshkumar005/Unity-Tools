using System;
using Unity.Properties;

namespace Dk_Utils.Inventory {
    public class ItemDataFactory : PropertyVisitor {
        private static readonly ItemDataFactory instance = new ItemDataFactory();

        private object source;

        protected override void VisitProperty<TContainer, TValue>(
            Property<TContainer, TValue> property,
            ref TContainer container,
            ref TValue value) {

            if (source is TContainer src) {
                var sourceValue = property.GetValue(ref src);

                value = sourceValue;
                property.SetValue(ref container, sourceValue);
            }
        }

        public static ItemData CloneData(ItemData source) {
            if (source == null) return null;

            var data = (ItemData)Activator.CreateInstance(source.GetType(), source.itemID);

            instance.source = source;
            PropertyContainer.Accept(instance, ref data);
            instance.source = null;

            return data;
        }

        public static void CopyData(ItemData source, ItemData target) {
            if (source == null || target == null) return;

            instance.source = source;
            PropertyContainer.Accept(instance, ref target);
            instance.source = null;
        }
    }
}