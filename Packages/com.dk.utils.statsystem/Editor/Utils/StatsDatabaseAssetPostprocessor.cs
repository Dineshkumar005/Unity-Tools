using UnityEditor;
using UnityEngine;
using Dk_Utils.Editor;
using Dk_Utils.StatSystem;
using System.Collections.Generic;

namespace Dk_Utils.StatSystem.Editor
{
    public sealed class DatabaseAssetPostprocessor : AssetPostprocessor {
        private static Dictionary<ulong, HashSet<string>> assetMap = new();
        private static HashSet<object> noneIdObjects = new();
        private static HashSet<ulong> idList = new();

        private static HashSet<StatsList> modifiedLists = new();
        private static HashSet<StatsDatabase> modifiedDBs = new();
        private static HashSet<StatsList> overrideOrNoDBLists = new();

        static void OnPostprocessAllAssets(
            string[] imported,
            string[] deleted,
            string[] moved,
            string[] movedFrom) {

            modifiedLists.Clear();

            foreach (var path in imported) {
                var asset = AssetDatabase.LoadAssetAtPath<StatsList>(path);

                if (asset == null)
                    continue;

                modifiedLists.Add(asset);
            }

            GetAssociatedDB();
            if (modifiedDBs.Count > 0) {
                foreach (var db in modifiedDBs) {
                    BuildIDList(db);
                }
            }

            if (overrideOrNoDBLists.Count > 0) {
                foreach (var list in overrideOrNoDBLists) {
                    CheckCollisionInList(list);
                }
            }
        }

        private static HashSet<StatsDatabase> GetAssociatedDB() {
            modifiedDBs.Clear();
            overrideOrNoDBLists.Clear();

            var dbLists = AssetUtility.LoadAllAssets<StatsDatabase>();
            foreach(var list in modifiedLists) {
                overrideOrNoDBLists.Add(list);
            }


            foreach (var db in dbLists) {
                foreach (var list in modifiedLists) {
                    if (db.statLists.Contains(list)) {
                        if (!list.isOverride) {
                            overrideOrNoDBLists.Remove(list);
                            modifiedDBs.Add(db);
                        }
                    }
                }
            }

            return modifiedDBs;
        }

        private static void BuildIDList(StatsDatabase statsDatabase) {
            assetMap.Clear();
            noneIdObjects.Clear();

            foreach (var statsList in statsDatabase.statLists) {
                for (int i = 0; i < statsList.stats.Count; i++) {
                    var stat = statsList.stats[i];
                    if (stat.ID == 0) {
                        noneIdObjects.Add(stat);
                        continue;
                    }

                    var duplicateList = assetMap.GetValueOrDefault(stat.ID, new HashSet<string>());
                    duplicateList.Add($"Stat:{stat.Name}\nIndex: {i}\n\nid: {stat.ID} \n{AssetDatabase.GetAssetPath(statsList)}");
                    assetMap[stat.ID] = duplicateList;
                }
                for (int i = 0; i < statsList.statModifiers.Count; i++) {
                    var statModifier = statsList.statModifiers[i];
                    if (statModifier.ID == 0) {
                        noneIdObjects.Add(statModifier);
                        continue;
                    }

                    var duplicateList = assetMap.GetValueOrDefault(statModifier.ID, new HashSet<string>());
                    duplicateList.Add($"StatModifier:{statModifier.name}\nIndex: {i}\n\nid: {statModifier.ID} \n{AssetDatabase.GetAssetPath(statsList)}");
                    assetMap[statModifier.ID] = duplicateList;
                }

                for (int i = 0; i < statsList.valueProcessors.Count; i++) {
                    var valueProcessor = statsList.valueProcessors[i];
                    if (valueProcessor.ID == 0) {
                        noneIdObjects.Add(valueProcessor);
                        continue;
                    }

                    var duplicateList = assetMap.GetValueOrDefault(valueProcessor.ID, new HashSet<string>());
                    duplicateList.Add($"ValueProcessor:{valueProcessor.name}\nIndex: {i}\n\nid: {valueProcessor.ID} \n{AssetDatabase.GetAssetPath(statsList)}");
                    assetMap[valueProcessor.ID] = duplicateList;
                }
            }

            idList = new HashSet<ulong>(assetMap.Keys);

            foreach(var noneIDObject in noneIdObjects) {
                StatIDUtils.GenerateID(noneIDObject, idList);
            }

            foreach (var map in assetMap) {
                if(map.Value.Count < 2) {
                    continue;
                }

                foreach (var duplicate in map.Value) {
                    Debug.LogWarning($"Duplicate Found! {duplicate}");
                }
            }

            AssetDatabase.SaveAssets();
        }

        private static void CheckCollisionInList(StatsList statsList, bool autoGenerateNewIDs = true) {
            assetMap.Clear();
            noneIdObjects.Clear();

            for(int i = 0; i < statsList.stats.Count; i++) {
                var stat = statsList.stats[i];

                if (stat.ID == 0) {
                    noneIdObjects.Add(stat);
                    continue;
                }

                var duplicateList = assetMap.GetValueOrDefault(stat.ID, new HashSet<string>());
                duplicateList.Add($"Stat: {stat.Name}\nIndex: {i}\nid: {stat.ID}\n{AssetDatabase.GetAssetPath(statsList)}");
                assetMap[stat.ID] = duplicateList;
            }

            for (int i = 0; i < statsList.statModifiers.Count; i++) {
                var statModifier = statsList.statModifiers[i];
                if (statModifier.ID == 0) {
                    noneIdObjects.Add(statModifier);
                    continue;
                }

                var duplicateList = assetMap.GetValueOrDefault(statModifier.ID, new HashSet<string>());
                duplicateList.Add($"StatModifier:{statModifier.name}\nIndex: {i}\n\nid:{statModifier.ID}\n{AssetDatabase.GetAssetPath(statsList)}");
                assetMap[statModifier.ID] = duplicateList;
            }

            for (int i = 0; i < statsList.valueProcessors.Count; i++) {
                var valueProcessor = statsList.valueProcessors[i];
                if (valueProcessor.ID == 0) {
                    noneIdObjects.Add(valueProcessor);
                    continue;
                }

                var duplicateList = assetMap.GetValueOrDefault(valueProcessor.ID, new HashSet<string>());
                duplicateList.Add($"ValueProcessor:{valueProcessor.name}\nIndex: {i}\n\nid:{valueProcessor.ID}\n{AssetDatabase.GetAssetPath(statsList)}");
                assetMap[valueProcessor.ID] = duplicateList;
            }

            idList = new HashSet<ulong>(assetMap.Keys);

            foreach (var noneIDObject in noneIdObjects) {
                StatIDUtils.GenerateID(noneIDObject, idList);
            }

            foreach (var map in assetMap) {
                if (map.Value.Count < 2) {
                    continue;
                }

                foreach (var duplicate in map.Value) {
                    Debug.LogWarning($"Duplicate Found! {duplicate}");
                }
            }
        }

    }
}