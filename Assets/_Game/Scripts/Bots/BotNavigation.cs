using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Bots
{
    /// <summary>
    /// Finds routes for bots. When a practice game starts it scans the arena and works out where a
    /// player can walk (Unity calls this a NavMesh). Nothing is saved, so when you change the map
    /// there is nothing to update.
    /// </summary>
    public static class BotNavigation
    {
        const float ScanSize = 200f;

        static NavMeshDataInstance current;

        public static void Build()
        {
            Clear();

            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.5f;
            settings.agentHeight = 1.9f;
            settings.agentSlope = 45f;
            settings.agentClimb = 0.3f;

            var area = new Bounds(Vector3.zero, Vector3.one * ScanSize);
            int layers = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player");
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(area, layers, NavMeshCollectGeometry.PhysicsColliders, 0,
                                          new List<NavMeshBuildMarkup>(), sources);

            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, area, Vector3.zero, Quaternion.identity);
            current = NavMesh.AddNavMeshData(data);
        }

        public static void Clear()
        {
            if (current.valid) current.Remove();
        }

        /// <summary>The closest place to stand near a point. Returns the point itself if there is none.</summary>
        public static Vector3 ClosestStandingPoint(Vector3 point) =>
            NavMesh.SamplePosition(point, out NavMeshHit hit, 3f, NavMesh.AllAreas) ? hit.position : point;

        /// <summary>Fills path with the corners to walk through. False if there is no complete route.</summary>
        public static bool FindPath(Vector3 from, Vector3 to, NavMeshPath path) =>
            NavMesh.CalculatePath(ClosestStandingPoint(from), to, NavMesh.AllAreas, path)
            && path.status == NavMeshPathStatus.PathComplete;
    }
}
