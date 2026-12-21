using System.Collections.Generic;
using System.IO;
using Plantita.Game.Rooms;
using Plantita.Game.Sales;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Plantita.Editor.Rooms
{
    /// <summary>
    /// Builds the stock room and the plant shop into the Greenhouse scene: the shop behind the glasshouse's back wall
    /// and the stock room against its right wall, lined up with the back. Both are square, about as long as the
    /// glasshouse is wide. Each room is a floor, walls on its outer sides (tall at the far side, low where the camera
    /// looks in), furniture from the Kenney Furniture Kit (cubes stand in for any model the kit doesn't have) and tray
    /// anchors, with a RoomView and a collider on the benches' layer so taps reach it. Running it again replaces the
    /// rooms. Run from Plantita > Build stock room and shop, or in batch mode with
    /// -executeMethod Plantita.Editor.Rooms.RoomsSceneBuilder.BuildAndSave.
    /// </summary>
    public static class RoomsSceneBuilder
    {
        private const string ScenePath = "Assets/Plantita/Scenes/Greenhouse.unity";
        private const string KenneyFolder = "Assets/ThirdParty/Kenney/FurnitureKit";
        private const string MaterialFolder = "Assets/Plantita/Content/Greenhouse/Materials";
        private const string RootName = "Rooms";

        private const float RoomSizeShare = 0.95f;
        private const float WallHeight = 0.9f;
        // Lower where the camera looks in, so it sees over them into the room.
        private const float LowWallHeight = 0.3f;
        private const float WallThickness = 0.08f;
        private const float TrayScale = 0.55f;

        /// <summary>Which sides of a room have a wall, and how tall: none on the side that meets the glasshouse.</summary>
        private enum Wall
        {
            None,
            Low,
            Tall,
        }

        [MenuItem("Plantita/Build stock room and shop")]
        public static void BuildInOpenScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath);
            Build();
            EditorSceneManager.MarkSceneDirty(scene);
        }

        public static void BuildAndSave()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            Build();
            EditorSceneManager.SaveScene(scene);
        }

        private static void Build()
        {
            var old = GameObject.Find(RootName);
            if (old != null)
                Object.DestroyImmediate(old);

            var floor = GameObject.Find("Floor");
            var shell = GameObject.Find("GreenhouseShell");
            var board = Object.FindAnyObjectByType<OrderBoardProp>();
            if (floor == null || shell == null || board == null)
            {
                Debug.LogError("RoomsSceneBuilder: the scene needs a Floor, a GreenhouseShell and an OrderBoard.");
                return;
            }

            // The rooms meet the outside of the glasshouse's walls, so no grass shows between them.
            var bounds = BoundsOf(shell.transform);
            var layer = board.gameObject.layer;
            var root = new GameObject(RootName);
            var parent = GameObject.Find("Environment");
            if (parent != null)
                root.transform.SetParent(parent.transform, false);

            // Each room is a square this many metres a side.
            var roomSize = bounds.size.x * RoomSizeShare;
            var y = floor.GetComponent<Renderer>().bounds.max.y;
            var half = roomSize / 2;
            BuildShop(root.transform, new Vector3(bounds.center.x, y, bounds.max.z + half), roomSize, layer);
            BuildStockRoom(root.transform, new Vector3(bounds.max.x + half, y, bounds.max.z - half), roomSize, layer);
        }

        // ---- Rooms ----

        private static void BuildStockRoom(Transform parent, Vector3 centre, float roomSize, int layer)
        {
            // Open on its left, where it meets the glasshouse; the far right and back walls are tall.
            var room = Shell("StockRoom", parent, centre, roomSize, layer, back: Wall.Tall, left: Wall.None, right: Wall.Tall, front: Wall.Low);
            var anchors = new List<Transform>();
            var half = roomSize / 2;

            // Three open shelving units against the back wall, two trays each: room for the shelving upgrade.
            // The footprint keeps each unit about a metre tall, near the back wall's height.
            for (var unit = 0; unit < 3; unit++)
            {
                var x = (unit - 1) * roomSize * 0.3f;
                var z = half - 0.45f;
                var shelf = Furniture(room, $"Shelf_{unit + 1}", new Vector3(x, 0, z), 180,
                    new Vector3(1.0f, 1.0f, 0.9f), "Wood", "bookcaseOpenLow", "bookcaseOpen");
                var top = TopOf(shelf, room);
                var width = WidthOf(shelf);
                for (var i = 0; i < 2; i++)
                    anchors.Add(Anchor(room, $"Tray_{anchors.Count + 1}", new Vector3(x + (i - 0.5f) * width / 2, top, z)));
            }

            Furniture(room, "Boxes", new Vector3(half - 0.6f, 0, -half + 0.7f), 20,
                new Vector3(0.6f, 0.5f, 0.6f), "Paper", "cardboardBoxClosed");
            Furniture(room, "Boxes_2", new Vector3(half - 0.65f, 0, -half + 1.5f), -10,
                new Vector3(0.5f, 0.4f, 0.5f), "Paper", "cardboardBoxOpen");
            Furniture(room, "Boxes_3", new Vector3(half - 1.4f, 0, -half + 0.65f), 5,
                new Vector3(0.5f, 0.4f, 0.5f), "Paper", "cardboardBoxClosed");

            Bind(room.gameObject, RoomKind.StockRoom, anchors, null, null);
        }

        private static void BuildShop(Transform parent, Vector3 centre, float roomSize, int layer)
        {
            // Open at the front, where it meets the glasshouse's back wall.
            var room = Shell("PlantShop", parent, centre, roomSize, layer, back: Wall.Tall, left: Wall.Low, right: Wall.Low, front: Wall.None);
            var anchors = new List<Transform>();
            var half = roomSize / 2;

            // Dust sheets over the display tables while the shop is shut.
            var closed = new GameObject("Closed").transform;
            closed.SetParent(room, false);

            // Two display tables of two trays each, the shop's four shelf places.
            for (var table = 0; table < 2; table++)
            {
                var x = (table - 0.5f) * roomSize * 0.45f;
                var display = Furniture(room, $"Display_{table + 1}", new Vector3(x, 0, 0), 0,
                    new Vector3(1.8f, 0.45f, 1.0f), "Wood", "tableCoffee", "table");
                var top = TopOf(display, room);
                var width = WidthOf(display);
                var depth = DepthOf(display);
                for (var i = 0; i < 2; i++)
                    anchors.Add(Anchor(room, $"Tray_{anchors.Count + 1}", new Vector3(x + (i - 0.5f) * width / 2, top, 0)));
                Block(closed, $"DustSheet_{table + 1}", new Vector3(x, top + 0.04f, 0), new Vector3(width * 1.05f, 0.08f, depth * 1.05f), "Paper");
            }

            var open = new GameObject("Open").transform;
            open.SetParent(room, false);
            Furniture(open, "Counter", new Vector3(half - 1.2f, 0, half - 0.6f), 180,
                new Vector3(1.8f, 0.9f, 0.7f), "Wood", "kitchenBar", "desk");
            Furniture(open, "Rug", new Vector3(0, 0, -half + 1.2f), 0,
                new Vector3(roomSize * 0.45f, 0.02f, 1.4f), "Cork", "rugRectangle");

            Bind(room.gameObject, RoomKind.PlantShop, anchors, open.gameObject, closed.gameObject);
        }

        /// <summary>A square room's floor and walls, with a collider for taps.</summary>
        private static Transform Shell(string name, Transform parent, Vector3 centre, float roomSize, int layer,
            Wall back, Wall left, Wall right, Wall front)
        {
            var room = new GameObject(name).transform;
            room.SetParent(parent, false);
            room.position = centre;
            room.gameObject.layer = layer;
            var half = roomSize / 2;

            Block(room, "Floor", new Vector3(0, -0.025f, 0), new Vector3(roomSize, 0.05f, roomSize), "Floor");
            AddWall(room, "Wall_Back", back, new Vector3(0, 0, half), new Vector3(roomSize, 0, WallThickness));
            AddWall(room, "Wall_Front", front, new Vector3(0, 0, -half), new Vector3(roomSize, 0, WallThickness));
            AddWall(room, "Wall_L", left, new Vector3(-half, 0, 0), new Vector3(WallThickness, 0, roomSize));
            AddWall(room, "Wall_R", right, new Vector3(half, 0, 0), new Vector3(WallThickness, 0, roomSize));

            var collider = room.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, WallHeight / 2, 0);
            collider.size = new Vector3(roomSize, WallHeight, roomSize);
            return room;
        }

        private static void AddWall(Transform room, string name, Wall wall, Vector3 position, Vector3 footprint)
        {
            if (wall == Wall.None)
                return;
            var height = wall == Wall.Tall ? WallHeight : LowWallHeight;
            Block(room, name, position + Vector3.up * height / 2, new Vector3(footprint.x, height, footprint.z), "Frame");
        }

        private static void Bind(GameObject room, RoomKind kind, List<Transform> anchors, GameObject open, GameObject closed)
        {
            var view = room.AddComponent<RoomView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("kind").enumValueIndex = (int)kind;
            var list = serialized.FindProperty("trayAnchors");
            list.arraySize = anchors.Count;
            for (var i = 0; i < anchors.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = anchors[i];
            serialized.FindProperty("openDressing").objectReferenceValue = open;
            serialized.FindProperty("closedDressing").objectReferenceValue = closed;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- Pieces ----

        private static Transform Anchor(Transform parent, string name, Vector3 localPosition)
        {
            var anchor = new GameObject(name).transform;
            anchor.SetParent(parent, false);
            anchor.localPosition = localPosition;
            anchor.localScale = Vector3.one * TrayScale;
            return anchor;
        }

        /// <summary>
        /// The first Kenney model found by name, scaled to fit size, standing on the floor at localPosition and turned
        /// by yaw degrees. Without the kit, a block of that size in the fallback material.
        /// </summary>
        private static Transform Furniture(Transform parent, string name, Vector3 localPosition, float yaw, Vector3 size,
            string fallbackMaterial, params string[] modelNames)
        {
            var model = FindModel(modelNames);
            if (model == null)
                return Block(parent, name, localPosition + Vector3.up * size.y / 2, size, fallbackMaterial);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            instance.name = name;
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            FitTo(instance, size);
            CentreOn(instance.transform, parent.TransformPoint(localPosition));
            foreach (var collider in instance.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(collider);
            return instance.transform;
        }

        /// <summary>
        /// Moves a model sideways so its footprint is centred on point: the kit's models aren't all centred on their
        /// pivots, and trays are placed from the centre.
        /// </summary>
        private static void CentreOn(Transform model, Vector3 point)
        {
            var centre = BoundsOf(model).center;
            model.position += new Vector3(point.x - centre.x, 0, point.z - centre.z);
        }

        /// <summary>A piece of furniture's width along the room's x axis, as fitted, so trays are spaced along what's there.</summary>
        private static float WidthOf(Transform furniture) => BoundsOf(furniture).size.x;

        /// <summary>A piece of furniture's depth along the room's z axis, as fitted.</summary>
        private static float DepthOf(Transform furniture) => BoundsOf(furniture).size.z;

        private static Bounds BoundsOf(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(root.position, Vector3.zero);
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            return bounds;
        }

        /// <summary>The height of a piece of furniture's top above the room's floor, where trays stand on it.</summary>
        private static float TopOf(Transform furniture, Transform room)
        {
            var top = float.MinValue;
            foreach (var renderer in furniture.GetComponentsInChildren<Renderer>())
                top = Mathf.Max(top, renderer.bounds.max.y);
            return top == float.MinValue ? 0 : top - room.position.y;
        }

        private static GameObject FindModel(IEnumerable<string> names)
        {
            if (!AssetDatabase.IsValidFolder(KenneyFolder))
                return null;
            foreach (var name in names)
                foreach (var guid in AssetDatabase.FindAssets($"{name} t:Model", new[] { KenneyFolder }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileNameWithoutExtension(path) == name)
                        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
                }
            return null;
        }

        /// <summary>Scales a model evenly so its footprint fits size, keeping its base on the floor.</summary>
        private static void FitTo(GameObject instance, Vector3 size)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return;
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            var scale = Mathf.Min(size.x / Mathf.Max(0.01f, bounds.size.x), size.z / Mathf.Max(0.01f, bounds.size.z));
            if (Mathf.Abs(instance.transform.localEulerAngles.y % 180 - 90) < 1)
                scale = Mathf.Min(size.x / Mathf.Max(0.01f, bounds.size.z), size.z / Mathf.Max(0.01f, bounds.size.x));
            instance.transform.localScale *= scale;
        }

        private static Transform Block(Transform parent, string name, Vector3 localPosition, Vector3 size, string material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            Object.DestroyImmediate(block.GetComponent<Collider>());
            block.transform.SetParent(parent, false);
            block.transform.localPosition = localPosition;
            block.transform.localScale = size;
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{material}.mat");
            if (mat != null)
                block.GetComponent<Renderer>().sharedMaterial = mat;
            return block.transform;
        }
    }
}
