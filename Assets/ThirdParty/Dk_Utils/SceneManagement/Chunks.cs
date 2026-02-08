// using System.Collections.Generic;
// using System.Linq;
// using UnityEngine;

// namespace Dk_Utils.SceneManagement
// {
//     [CreateAssetMenu(order = 5)]
//     public class Chunks : SceneGroup
//     {
//         public List<Chunk> chunks;
//         public Vector3 chunkSize;
//         public float loadDistance;
//         public float unloadDistance;

//         private Dictionary<Vector3, Chunk> chunkDictionary;

//         public override void Initialize()
//         {
//             base.Initialize();
//             if (chunkDictionary == null)
//             {
//                 foreach (Chunk chunk in chunks)
//                 {
//                     chunkDictionary.Add(chunk.position, chunk);
//                 }
//             }
//         }

//         public override void Load(SceneGroup current)
//         {
//             base.Load(current);

//         }

//         public void LoadAt(Vector3 position)
//         {
//             Vector2[] loadBounds = new Vector2[3];
//             loadBounds[0] = new Vector2(position.x - chunkSize.x * loadDistance, position.x + chunkSize.x * loadDistance);
//             loadBounds[1] = new Vector2(position.y - chunkSize.y * loadDistance, position.y + chunkSize.y * loadDistance);
//             loadBounds[2] = new Vector2(position.z - chunkSize.z * loadDistance, position.z + chunkSize.z * loadDistance);

//             Vector2[] unloadBounds = new Vector2[3];
//             loadBounds[0] = new Vector2(position.x - chunkSize.x * unloadDistance, position.x + chunkSize.x * unloadDistance);
//             loadBounds[1] = new Vector2(position.y - chunkSize.y * unloadDistance, position.y + chunkSize.y * unloadDistance);
//             loadBounds[2] = new Vector2(position.z - chunkSize.z * unloadDistance, position.z + chunkSize.z * unloadDistance);


//             foreach (var chunkPos in chunkDictionary.Keys)
//             {
//                 if (chunkPos.x >= loadBounds[0].x && chunkPos.x <= loadBounds[0].y &&
//                     chunkPos.y >= loadBounds[1].x && chunkPos.y <= loadBounds[1].y &&
//                     chunkPos.z >= loadBounds[2].x && chunkPos.z <= loadBounds[2].y)
//                 {

//                     if (!chunkDictionary[chunkPos].IsLoaded())
//                         chunkDictionary[chunkPos].InternalLoad();
//                 }
//                 else if (chunkPos.x >= unloadBounds[0].x && chunkPos.x <= unloadBounds[0].y &&
//                     chunkPos.y >= unloadBounds[1].x && chunkPos.y <= unloadBounds[1].y &&
//                     chunkPos.z >= unloadBounds[2].x && chunkPos.z <= unloadBounds[2].y)

//                 {
//                     if (chunkDictionary[chunkPos].IsLoaded())
//                         chunkDictionary[chunkPos].Unload();
//                 }
//             }
//         }
//     }
// }