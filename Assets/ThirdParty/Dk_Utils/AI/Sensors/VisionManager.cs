using Dk_Utils.Tools;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace Dk_Utils.AI.Sensors {
    public class VisionManager : ComponentSingleton<VisionManager> {

        #region struct/job def

        public struct EyeCastInfo {
            public int eyeID;

            public bool useOrigin;
            public bool multiCast;
            public float3 origin;
            public float3 leftOrigin;
            public float3 rightOrigin;
            public LayerMask layerMask;

            public float sphereRadius;

            public float multiCastSpreadRatio;
            public float multiCastSpacing;
            public float maxDistance;


            public EyeCastInfo(Eye eye) {
                useOrigin = eye.useOrigin;
                multiCast = eye.useMultiCast;
                origin = eye.origin;
                leftOrigin = eye.leftEye;
                rightOrigin = eye.rightEye;
                sphereRadius = eye.sphereRadius;
                layerMask = eye.blockMask | eye.targetMask;
                multiCastSpacing = eye.multiCastSpacing;
                multiCastSpreadRatio = eye.multiCastSpreadRatio;
                maxDistance = eye.maxDistance;

                this.eyeID = eye.Id;
            }

            public void UpdateEyeInfo(int id, Eye eye) {
                useOrigin = eye.useOrigin;
                multiCast = eye.useMultiCast;
                origin = eye.origin;
                leftOrigin = eye.leftEye;
                rightOrigin = eye.rightEye;
                sphereRadius = eye.sphereRadius;
                layerMask = eye.blockMask | eye.targetMask;
                multiCastSpacing = eye.multiCastSpacing;
                multiCastSpreadRatio = eye.multiCastSpreadRatio;
                maxDistance = eye.maxDistance;

                this.eyeID = id;
            }
        }
        
        public struct SimpleBounds {
            public float3 center;
            public float3 size;

            public SimpleBounds(Collider collider) {
                center = collider.bounds.center;
                size = collider.bounds.size;
            }
        }

        public struct TargetBuildData {
            public SimpleBounds Target;
            public EyeCastInfo Info;
            public int rayStartIndex;
            public int rayCount;
            public int steps;
        }


        [BurstCompile]
        public struct BuildCastCommandsJob : IJobFor {

            [ReadOnly] public NativeArray<TargetBuildData> BuildDataArray;

            [NativeDisableParallelForRestriction]
            public NativeArray<SpherecastCommand> SphereCastCommands;

            public void Execute(int index) {
                TargetBuildData data = BuildDataArray[index];
                StartBuild(data);
            }

            private void StartBuild(TargetBuildData data) {
                var info = data.Info;
                var bounds = data.Target;

                QueryParameters parameters = new QueryParameters(info.layerMask);

                if (!info.multiCast) {
                    AddCastCommand(data.rayStartIndex, info, bounds.center, info.origin, parameters, false);
                    return;
                }

                if (info.useOrigin) {
                    BuildCastCommands(data, info.origin, parameters);
                }
                else {
                    BuildCastCommands(data, info.leftOrigin, parameters);
                    BuildCastCommands(data, info.rightOrigin, parameters);
                }
            }

            private void BuildCastCommands(TargetBuildData data, float3 origin , QueryParameters parameters) {
                int writeIndex = data.rayStartIndex;
                var info = data.Info;
                var bounds = data.Target;
                var steps = data.steps;

                float3 normal = math.normalize(bounds.center - origin);  //math.normalize(origin - bounds.center);
                float maxLength = math.max(math.max(bounds.size.x, bounds.size.y), bounds.size.z);
                //int steps = (int)math.ceil(maxLength * info.multiCastSpreadRatio / info.multiCastSpacing);

                float3 axisA = math.cross(normal, math.up());
                if (math.lengthsq(axisA) < 0.001f)
                    axisA = math.cross(normal, math.right());

                axisA = math.normalize(axisA);
                float3 axisB = math.normalize(math.cross(normal, axisA));

                float halfSize = (steps -1) * info.multiCastSpacing * 0.5f;

                float3 planeOrigin =
                    bounds.center
                    - axisA * halfSize
                    - axisB * halfSize;


                for (int i = 0; i < steps; i++) {
                    for (int j = 0; j < steps; j++) {
                        var point = planeOrigin
                            + axisA * (i * info.multiCastSpacing)
                            + axisB * (j * info.multiCastSpacing);

                        AddCastCommand(writeIndex++, info, point, origin, parameters, info.useOrigin);
                    }

                }
            }

            private void AddCastCommand(int index, EyeCastInfo info, float3 point, float3 origin, QueryParameters parameters, bool validateDistance = true) {
                float3 direction = point - origin;
                float distance = math.length(direction);

                if (validateDistance && distance <= 0.001f)
                    return;

                direction /= distance;

                SphereCastCommands[index] = new SpherecastCommand(origin, info.sphereRadius, direction, parameters, info.maxDistance);
            }
        }

        #endregion

        [AutoStaticsCleanup] private static int eyeIdCounter = 0;
        [AutoStaticsCleanup] private static readonly Dictionary<int, Eye> eyes = new Dictionary<int, Eye>();

        [AutoStaticsCleanup] private static readonly List<Eye> _eyeBuffer = new List<Eye>();

        private NativeArray<TargetBuildData> TargetBuildDataArray;
        private NativeArray<SpherecastCommand> spherecastCommands;
        private NativeArray<RaycastHit> hits;

        private JobHandle buildHandle;
        private JobHandle castHandle;

        private bool jobInFlight = false;

        protected override void OnAwake() {
            hits = new NativeArray<RaycastHit>(350, Allocator.Persistent);
        }

        public void Register(Eye eye) {
            if (eye.Id > 0) {
                if (eyes.ContainsKey(eye.Id)) {
                    return;
                }
            }

            eyes.Add(++eyeIdCounter, eye);
            eye.Id = eyeIdCounter;
        }

        private void ResizeArray<T>(ref NativeArray<T> array, int size, Allocator allocator) where T: struct {
            if (!array.IsCreated) {
                array = new NativeArray<T>(size, allocator);
                return;
            }

            if(array.Length < size) {
                array.Dispose();
                array = new NativeArray<T>(size, allocator);
            }
        }

        private void ResizeList<T>(ref NativeList<T> list, int size, Allocator allocator) where T: unmanaged {
            if (!list.IsCreated) {
                list = new NativeList<T>(size, allocator);
                return;
            }

            if(list.Length < size) {
                list.Dispose();
                list = new NativeList<T>(size, allocator);
            }
        }


        private void Update() {
            // If previous frame job finished → process it
            if (jobInFlight && castHandle.IsCompleted) {
                castHandle.Complete();
                UpdateTargets();
                jobInFlight = false;
            }

            // If nothing running → schedule new frame
            if (!jobInFlight) {
                ScheduleVisionJobs();
            }
        }

        private void ScheduleVisionJobs() {
            _eyeBuffer.Clear();

            foreach (var kvp in eyes) {
                var eye = kvp.Value;
                if (eye != null && eye.gameObject.activeInHierarchy)
                    _eyeBuffer.Add(eye);
            }

            int activeRayCount = PrepareBuildData();
            if(activeRayCount <= 0) {
                return;
            }
            

            var buildJob = new BuildCastCommandsJob {
                BuildDataArray = TargetBuildDataArray,
                SphereCastCommands = spherecastCommands
            };

            buildHandle = buildJob.ScheduleParallel(
                TargetBuildDataArray.Length,
                32,
                default);

            castHandle = SpherecastCommand.ScheduleBatch(
                spherecastCommands.GetSubArray(0, activeRayCount),
                hits,
                64,
                buildHandle);

            jobInFlight = true;
        }

        private int PrepareBuildData() {
            int targetsCount = 0;
            int totalRayCount = 0;
            int index = 0;


            foreach(var eye in _eyeBuffer) {
                targetsCount += eye.GetTargetCount();
            }

            if(targetsCount == 0) {
                return 0;
            }

            ResizeArray(ref TargetBuildDataArray, targetsCount, Allocator.Persistent);



            foreach (var eye in _eyeBuffer) {
                var targets = eye.GetTargetColliders();
                var info = new EyeCastInfo(eye);

                foreach (var col in targets) {
                    var bounds = col.bounds;

                    int rays;
                    int steps = 1;

                    if (!eye.useMultiCast) {
                        rays = 1;
                        continue;
                    }
                    else {
                        float maxLength = math.max(bounds.size.x,
                            math.max(bounds.size.y, bounds.size.z));

                        steps = math.max(1,
                            (int)math.ceil(maxLength *
                                eye.multiCastSpreadRatio /
                                eye.multiCastSpacing));

                        int raysPerOrigin = steps * steps;
                        rays = eye.useOrigin ? raysPerOrigin : raysPerOrigin * 2;
                    }

                    TargetBuildDataArray[index++] = new TargetBuildData {
                        Info = info,
                        Target = new SimpleBounds(col),
                        rayStartIndex = totalRayCount,
                        rayCount = rays,
                        steps = steps
                    };

                    totalRayCount += rays;
                }
            }

            // Resize containers once
            ResizeArray(ref spherecastCommands, totalRayCount, Allocator.Persistent);
            ResizeArray(ref hits, totalRayCount, Allocator.Persistent);

            return totalRayCount;    
        }

        private void UpdateTargets() {

            for (int i = 0; i < TargetBuildDataArray.Length; i++) {
                var data = TargetBuildDataArray[i];
                var eye = eyes[data.Info.eyeID];

                int start = data.rayStartIndex;
                int end = start + data.rayCount;

                for (int j = start; j < end; j++) {
                    var hit = hits[j];

                    if (hit.collider == null)
                        continue;

                    //Debug.DrawLine(eye.origin, hit.point, Color.gold, 2f);
                    eye.ProcessHit(hit);
                }
            }
        }

        private void OnDestroy() {
            castHandle.Complete();
            if (hits.IsCreated) hits.Dispose();
            if (TargetBuildDataArray.IsCreated) TargetBuildDataArray.Dispose();
            if (spherecastCommands.IsCreated) spherecastCommands.Dispose();
        }
    }
}
