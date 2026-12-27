using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace Investigation
{
    [DisallowMultipleComponent]
    public sealed class InvestigationCameraBounds : CinemachineExtension
    {
        [SerializeField] private float TopHeadroom = 0.6f;
        private readonly List<Bounds> walls = new();
        private readonly Dictionary<string, Vector2> markers = new();
        private PlayerCTRL player;
        private string currentPart;
        private Vector2 minCorner, maxCorner;
        private float upper = float.NegativeInfinity;
        private float lower = float.PositiveInfinity;

        public void Initialize(PlayerCTRL target, Transform mapObjects)
        {
            player = target;
            walls.Clear();
            markers.Clear();
            upper = float.NegativeInfinity;
            lower = float.PositiveInfinity;
            foreach (Transform obj in mapObjects)
            {
                string id = obj.name;
                string name = id.Substring(id.IndexOf('/') + 1);
                if (name.StartsWith("Origin_") || name.StartsWith("Point_"))
                {
                    markers[name] = obj.position;
                    continue;
                }

                if (!name.StartsWith("Wall") && !name.StartsWith("Barrier")) continue;
                Transform physical = obj.Find("Collider");
                if (physical == null || !physical.TryGetComponent(out BoxCollider2D box)) continue;

                // The dream map's stepped walls describe a path within one continuous backdrop.
                Bounds wall = box.bounds;
                if (name.StartsWith("Wall/Upper")) upper = Mathf.Max(upper, wall.min.y);
                else if (name.StartsWith("Wall/Lower")) lower = Mathf.Min(lower, wall.max.y);
                else walls.Add(wall);
            }
            UpdateRoom();
        }

        private Vector2 RoomAnchor()
        {
            // Use a fixed point inside the room so moving past an opening cannot switch walls.
            if (!string.IsNullOrEmpty(currentPart))
            {
                if (markers.TryGetValue("Origin_" + currentPart, out Vector2 origin)) return origin;
                string prefix = "Point_" + currentPart + "_";
                foreach (var marker in markers)
                    if (marker.Key.StartsWith(prefix)) return marker.Value;
            }
            return player.transform.position;
        }

        private void UpdateRoom()
        {
            currentPart = player.CurrentMapPart;
            Vector2 point = RoomAnchor();
            float left = float.NegativeInfinity, right = float.PositiveInfinity;
            float bottom = float.IsPositiveInfinity(lower) ? float.NegativeInfinity : lower;
            float top = float.IsNegativeInfinity(upper) ? float.PositiveInfinity : upper;

            foreach (Bounds wall in walls)
            {
                Vector3 min = wall.min, max = wall.max;
                if (min.y <= point.y && point.y <= max.y)
                {
                    if (max.x <= point.x) left = Mathf.Max(left, max.x);
                    if (min.x >= point.x) right = Mathf.Min(right, min.x);
                }
                if (min.x <= point.x && point.x <= max.x)
                {
                    if (max.y <= point.y) bottom = Mathf.Max(bottom, max.y);
                    if (min.y >= point.y) top = Mathf.Min(top, min.y);
                }
            }
            minCorner = new Vector2(left, bottom);
            maxCorner = new Vector2(right, top + TopHeadroom);
        }

        public override void PrePipelineMutateCameraStateCallback(
            CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime)
        {
            if (player == null || currentPart == player.CurrentMapPart) return;
            UpdateRoom();
            // A gate teleports the player. Discard the previous room's lookahead velocity.
            vcam.PreviousStateIsValid = false;
        }

        private static float ClampAxis(float position, float min, float max, float halfExtent)
        {
            // Keep the lens unchanged when the room is smaller than the viewport.
            if (max - min <= 2f * halfExtent) return (min + max) * 0.5f;
            return Mathf.Clamp(position, min + halfExtent, max - halfExtent);
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize || player == null || !state.Lens.Orthographic) return;

            float halfHeight = state.Lens.OrthographicSize;
            float halfWidth = halfHeight * state.Lens.Aspect;
            Vector3 position = state.GetCorrectedPosition();
            float x = ClampAxis(position.x, minCorner.x, maxCorner.x, halfWidth);
            float y = ClampAxis(position.y, minCorner.y, maxCorner.y, halfHeight);
            state.PositionCorrection += new Vector3(x - position.x, y - position.y, 0f);
        }
    }
}
