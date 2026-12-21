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
    /// Builds the stock room and the plant shop into the Greenhouse scene, behind the glasshouse's back wall: the
    /// stock room behind the right half and the shop behind the left. Each room is a floor, low cutaway walls,
    /// furniture from the Kenney Furniture Kit (cubes stand in for any model the kit doesn't have) and tray anchors,
    /// with a RoomView and a collider on the benches' layer so taps reach it. Running it again replaces the rooms.
    /// Run from Plantita > Build stock room and shop, or in batch mode with
    /// -executeMethod Plantita.Editor.Rooms.RoomsSceneBuilder.BuildAndSave.
    /// </summary>
    public static class RoomsSceneBuilder
    {
        private const string ScenePath = "Assets/Plantita/Scenes/Greenhouse.unity";
        private const string KenneyFolder = "Assets/ThirdParty/Kenney/FurnitureKit";
        private const string MaterialFolder = "Assets/Plantita/Content/Greenhouse/Materials";
        private const string RootName = "Rooms";

        private const float MaxRoomWidth = 3.2f;
        private const float GapBetweenRooms = 0.1f;
        private const float RoomDepth = 2.4f;
        private const float WallHeight = 0.9f;
        // Lower than the back wall so the camera, looking in past one room's side, still sees into the next room.
        private const float SideWallHeight = 0.3f;
        private const float WallThickness = 0.08f;
        private const float GapFromGlasshouse = 0.15f;
        private const float TrayScale = 0.55f;

        // Set by Build from the glasshouse floor, so the two rooms side by side are never wider than the glasshouse.
        private static float roomWidth = MaxRoomWidth;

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
            var board = Object.FindAnyObjectByType<OrderBoardProp>();
            if (floor == null || board == null)
            {
                Debug.LogError("RoomsSceneBuilder: the scene needs a Floor and an OrderBoard.");
                return;
            }

            var bounds = floor.GetComponent<Renderer>().bounds;
            var layer = board.gameObject.layer;
            var root = new GameObject(RootName);
            var parent = GameObject.Find("Environment");
            if (parent != null)
                root.transform.SetParent(parent.transform, false);

            roomWidth = Mathf.Min(MaxRoomWidth, (bounds.size.x - GapBetweenRooms) / 2);
            var offset = (roomWidth + GapBetweenRooms) / 2;
            var z = bounds.max.z + GapFromGlasshouse + RoomDepth / 2;
            var y = bounds.max.y;
            BuildStockRoom(root.transform, new Vector3(bounds.center.x + offset, y, z), layer);
            BuildShop(root.transform, new Vector3(bounds.center.x - offset, y, z), layer);
        }

        // ---- Rooms ----

        private static void BuildStockRoom(Transform parent, Vector3 centre, int layer)
        {
            var room = Shell("StockRoom", parent, centre, layer);
            var anchors = new List<Transform>();

            // Two open shelving units against the back wall, three trays each: room for the shelving upgrade.
            for (var unit = 0; unit < 2; unit++)
            {
                var x = (unit - 0.5f) * roomWidth * 0.5f;
                var width = roomWidth * 0.44f;
                var shelf = Furniture(room, $"Shelf_{unit + 1}", new Vector3(x, 0, RoomDepth / 2 - 0.35f), 180,
                    new Vector3(width, 1.0f, 0.4f), "Wood", "bookcaseOpenLow", "bookcaseOpen");
                var top = TopOf(shelf, room);
                for (var i = 0; i < 3; i++)
                    anchors.Add(Anchor(room, $"Tray_{anchors.Count + 1}",
                        new Vector3(x + (i - 1) * width / 3, top, RoomDepth / 2 - 0.35f)));
            }

            Furniture(room, "Boxes", new Vector3(-roomWidth / 2 + 0.35f, 0, -RoomDepth / 2 + 0.4f), 20,
                new Vector3(0.4f, 0.35f, 0.4f), "Paper", "cardboardBoxClosed");
            Furniture(room, "Boxes_2", new Vector3(-roomWidth / 2 + 0.75f, 0, -RoomDepth / 2 + 0.35f), -10,
                new Vector3(0.35f, 0.3f, 0.35f), "Paper", "cardboardBoxOpen");

            Bind(room.gameObject, RoomKind.StockRoom, anchors, null, null);
        }

        private static void BuildShop(Transform parent, Vector3 centre, int layer)
        {
            var room = Shell("PlantShop", parent, centre, layer);
            var anchors = new List<Transform>();

            // Dust sheets over the display tables while the shop is shut.
            var closed = new GameObject("Closed").transform;
            closed.SetParent(room, false);

            // Two display tables of two trays each, the shop's four shelf places.
            for (var table = 0; table < 2; table++)
            {
                var x = (table - 0.5f) * roomWidth * 0.45f;
                var width = roomWidth * 0.36f;
                var display = Furniture(room, $"Display_{table + 1}", new Vector3(x, 0, 0.25f), 0,
                    new Vector3(width, 0.45f, 0.6f), "Wood", "tableCoffee", "table");
                var top = TopOf(display, room);
                for (var i = 0; i < 2; i++)
                    anchors.Add(Anchor(room, $"Tray_{anchors.Count + 1}", new Vector3(x + (i - 0.5f) * width / 2, top, 0.25f)));
                Block(closed, $"DustSheet_{table + 1}", new Vector3(x, top + 0.04f, 0.25f), new Vector3(width * 1.05f, 0.08f, 0.65f), "Paper");
            }

            var open = new GameObject("Open").transform;
            open.SetParent(room, false);
            Furniture(open, "Counter", new Vector3(roomWidth / 2 - 0.6f, 0, RoomDepth / 2 - 0.45f), 180,
                new Vector3(0.9f, 0.9f, 0.45f), "Wood", "kitchenBar", "desk");
            Furniture(open, "Rug", new Vector3(0, 0, -RoomDepth / 2 + 0.45f), 0,
                new Vector3(1.4f, 0.02f, 0.6f), "Cork", "rugRectangle");

            Bind(room.gameObject, RoomKind.PlantShop, anchors, open.gameObject, closed.gameObject);
        }

        /// <summary>A room's floor and its back and side walls, low enough to see over, with a collider for taps.</summary>
        private static Transform Shell(string name, Transform parent, Vector3 centre, int layer)
        {
            var room = new GameObject(name).transform;
            room.SetParent(parent, false);
            room.position = centre;
            room.gameObject.layer = layer;

            Block(room, "Floor", new Vector3(0, -0.025f, 0), new Vector3(roomWidth, 0.05f, RoomDepth), "Floor");
            Block(room, "Wall_Back", new Vector3(0, WallHeight / 2, RoomDepth / 2), new Vector3(roomWidth, WallHeight, WallThickness), "Frame");
            Block(room, "Wall_L", new Vector3(-roomWidth / 2, SideWallHeight / 2, 0), new Vector3(WallThickness, SideWallHeight, RoomDepth), "Frame");
            Block(room, "Wall_R", new Vector3(roomWidth / 2, SideWallHeight / 2, 0), new Vector3(WallThickness, SideWallHeight, RoomDepth), "Frame");

            var collider = room.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, WallHeight / 2, 0);
            collider.size = new Vector3(roomWidth, WallHeight, RoomDepth);
            return room;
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
            foreach (var collider in instance.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(collider);
            return instance.transform;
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
