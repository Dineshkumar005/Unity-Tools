// using UnityEngine;

// namespace Dk_Utils.SceneManagement
// {
//     public class Tracker : MonoBehaviour
//     {
//         public Chunks chunkGroup;

//         void Awake()
//         {
//             chunkGroup = BootStrapper.config.activeSceneGroup as Chunks;
//         }

//         void Update()
//         {
//             if (chunkGroup == null)
//             {
//                 return;
//             }

//             chunkGroup.LoadAt(transform.position);
//         }
//     }
// }