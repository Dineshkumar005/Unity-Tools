using Dk_Utils.StatSystem;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace Dk_Utils.StatSystem.Editor {
    public class StatIDUtils {
        private static readonly RandomNumberGenerator Rng = RandomNumberGenerator.Create();
        
        public static void GenerateID(object noneIDObject, HashSet<ulong> idList) {
            if (noneIDObject is Stat stat) {
                stat.SetID(Generate(idList));
            }
            else if (noneIDObject is Modifier modifier) {
                modifier.SetID(Generate(idList));
            }
        }


        public static ulong Generate(HashSet<ulong> existingIds) {
            Span<byte> buffer = stackalloc byte[8];

            while (true) {
                Rng.GetBytes(buffer);

                ulong id = BitConverter.ToUInt64(buffer);

                // Reserve 0 as "Invalid"
                if (id == 0)
                    continue;

                // HashSet.Add returns false if already exists
                if (existingIds.Add(id))
                    return id;
            }
        }
    }
}
