namespace Dk_Utils.StatSystem {

    [System.Serializable]
    public partial class PassiveStatModifier : StatModifier {

        #region ctors

        public PassiveStatModifier() : base(false) { }

        public PassiveStatModifier(string name, string statName, ValueType valueType, StatusType category, int order, object source) : base(false) {
            this.name = name;
            this.statsName = statName;
            this.valueType = valueType;
            this.category = category;
            this.source = source;
            this.order = order;
        }

        public PassiveStatModifier(string name, string statName, ValueType valueType, StatusType category, object source) :
            this(name, statName, valueType, category, (int)valueType, source) {
        }

        #endregion

        #region life-cycle

        public override void Enable() {
            base.Enable();
            SetDirty();
        }

        #endregion

        #region data

        [System.Serializable]
        public partial struct PassiveModifierData : IModifierData {
            public ulong id;

            public ulong GetID() {
                return id;
            }
        }

        public override IModifierData GetModifierData() {
            return new PassiveModifierData() {
                id = ID,
            };
        }

        public override IModifierData GetEmptyData() {
            return new PassiveModifierData();
        }

        public override void ApplyData(IModifierData modifierData) {}

        #endregion

    }
}