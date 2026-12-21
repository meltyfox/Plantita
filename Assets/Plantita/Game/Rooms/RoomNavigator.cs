using System;
using System.Collections.Generic;
using Plantita.Game.Greenhouse;
using UnityEngine;

namespace Plantita.Game.Rooms
{
    /// <summary>Where the camera is looking: the glasshouse or one of the rooms beside it.</summary>
    public enum NurseryView
    {
        Glasshouse,
        StockRoom,
        PlantShop,
    }

    /// <summary>
    /// Pans the camera between the glasshouse and the rooms beside it. Each room's view centres on the middle of its
    /// floor, at the height the camera was framed for, so every view has the same angle and distance.
    /// </summary>
    public sealed class RoomNavigator
    {
        private readonly GreenhouseCameraFit camera;
        private readonly Dictionary<NurseryView, Vector3> points = new Dictionary<NurseryView, Vector3>();

        public RoomNavigator(GreenhouseCameraFit camera, IEnumerable<RoomView> rooms)
        {
            this.camera = camera;
            if (camera == null)
                return;
            points[NurseryView.Glasshouse] = camera.HomeFocus;
            foreach (var room in rooms)
            {
                var collider = room.GetComponent<Collider>();
                var centre = collider != null ? collider.bounds.center : room.transform.position;
                points[ViewOf(room.Kind)] = new Vector3(centre.x, camera.HomeFocus.y, centre.z);
            }
        }

        public NurseryView Current { get; private set; } = NurseryView.Glasshouse;

        /// <summary>Raised when a pan to another view starts.</summary>
        public event Action<NurseryView> Changed;

        public bool Has(NurseryView view) => points.ContainsKey(view);

        public Vector3 PointOf(NurseryView view) => points.TryGetValue(view, out var point) ? point : Vector3.zero;

        public static NurseryView ViewOf(RoomKind kind) => kind == RoomKind.StockRoom ? NurseryView.StockRoom : NurseryView.PlantShop;

        public void GoTo(NurseryView view)
        {
            if (camera == null || !points.TryGetValue(view, out var point) || view == Current)
                return;
            Current = view;
            camera.PanTo(point);
            Changed?.Invoke(view);
        }
    }
}
