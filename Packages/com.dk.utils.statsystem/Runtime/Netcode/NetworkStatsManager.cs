#if HAS_NETCODE

using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Dk_Utils.StatSystem.Netcode {

    [RequireComponent(typeof(StatsManager))]
    public class NetworkStatsManager : NetworkBehaviour {

        private StatsManager statsManager;
        private readonly Dictionary<ulong, NetworkSyncModifier> networkSyncModifiersMap = new();
        private readonly Dictionary<Stat, Action<float, float>> handlers = new();

        #region Initialization

        public override void OnNetworkSpawn() {
            statsManager = GetComponent<StatsManager>();
            Initialize();
        }

        private void Initialize() {
            if (IsOwner) {
                InitializeOwnerSynchronization();
            }
            else {
                InitializeRemoteSynchronization();
            }
        }

        private void InitializeOwnerSynchronization() {
            foreach (var stat in statsManager.Stats) {
                if (stat.IsDynamic()) {
                    var dynamicStat = stat;

                    Action<float, float> onDynamicStatValueChange = (_, _) =>
                        BroadcastStatValueRpc(dynamicStat);

                    dynamicStat.OnValueChange += onDynamicStatValueChange;
                    handlers.Add(stat, onDynamicStatValueChange);
                }

                stat.onModifierAdd += OnModifierAddedToOwner;
                stat.onModifierRemove += OnModifierRemovedFromOwner;
            }
        }

        private void OnModifierAddedToOwner(Modifier modifier) {
            if(modifier is NetworkSyncModifier) {
                return;
            }

            BroadcastModifierAddedRpc(new ModifierDataWrapper(modifier.GetModifierData()));
        }

        private void OnModifierRemovedFromOwner(Modifier modifier) {
            if(modifier is NetworkSyncModifier) {
                return;
            }

            BroadcastModifierRemovedRpc(new ModifierDataWrapper(modifier.GetModifierData()));
        }

        private void InitializeRemoteSynchronization() {
            foreach (var stat in statsManager.Stats) {
                if (stat.IsDynamic()) {
                    var networkSyncModifier = new NetworkSyncModifier() {
                        name = "NetworkSync",
                        statsName = stat.Name
                    };
                    stat.AddModifier(networkSyncModifier);
                    networkSyncModifiersMap[stat.ID] = networkSyncModifier;
                }
            }
        }

        #endregion

        #region owner

        [Rpc(SendTo.NotMe)]
        public void BroadcastStatValueRpc(DynamicStatSyncData statSyncData) {
            networkSyncModifiersMap[statSyncData.id].SetLastValue(statSyncData.currentValue);
        }

        [Rpc(SendTo.NotMe)]
        public void BroadcastModifierAddedRpc(ModifierDataWrapper wrappedData) {
            statsManager.ApplyEffect(wrappedData.GetModifier());
        }


        [Rpc(SendTo.NotMe)]
        public void BroadcastModifierRemovedRpc(ModifierDataWrapper wrappedData) {
            if (!IsSpawned) {
                return;
            }

            statsManager.RemoveEffect(wrappedData.GetModifier());
        }

        #endregion

        #region dispode

        public override void OnNetworkDespawn() {
            UnsubscribeFromStats();
            DisposeModifiers();
            DisposeHandlers();
        }


        private void UnsubscribeFromStats() {
            if (!IsOwner) {
                return;
            }

            foreach(var stat in statsManager.Stats) {
                stat.onModifierAdd -= OnModifierAddedToOwner;
                stat.onModifierRemove -= OnModifierRemovedFromOwner;
            }
        }

        private void DisposeHandlers() {
            foreach (var handle in handlers) {
                handle.Key.OnValueChange -= handle.Value;
            }

            handlers.Clear();
        }

        private void DisposeModifiers() {
            foreach (var modifier in networkSyncModifiersMap) {
                modifier.Value.Disable();
            }

            networkSyncModifiersMap.Clear();
        }

        #endregion

        #region modifers-helpers

        public void AddModifiers(params Modifier[] modifiers) {
            if (IsOwner) {
                statsManager.ApplyEffect(modifiers);
            }
            else {
                foreach (var modifier in modifiers) {
                    RequestAddModifierRpc(ModifierDataWrapper.WrapData(modifier));
                }
            }
        }

        public void RemoveModifiers(params Modifier[] modifiers) {
            if (IsOwner) {
                statsManager.RemoveEffect(modifiers);
            }
            else {
                foreach (var modifier in modifiers) {
                    RequestRemoveModifierRpc(ModifierDataWrapper.WrapData(modifier));
                }
            }
        }

        #endregion

        #region non-onwers

        [Rpc(SendTo.Owner)]
        private void RequestAddModifierRpc(ModifierDataWrapper wrappedData) {
            var modifier = StatsDatabase.GetModifier(wrappedData.id);
            modifier.ApplyData(wrappedData.modifierData);

            statsManager.ApplyEffect(modifier);
        }

        [Rpc(SendTo.Owner)]
        private void RequestRemoveModifierRpc(ModifierDataWrapper wrappedData) {
            var modifier = StatsDatabase.GetModifier(wrappedData.id);
            modifier.ApplyData(wrappedData.modifierData);

            statsManager.RemoveEffect(modifier);
        }

        #endregion

    }
}

#endif