using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Investigation
{
    /// <summary>Owns map policy, map data loading, and dynamic map object construction.</summary>
    public sealed class MapBuilder : Utility
    {
        [Serializable] private sealed class Vector2D { public float x; public float y; }
        [Serializable] private sealed class MapObject
        {
            public string title;
            public Vector2D position;
            public Vector2D size;
            public string colliderShape;
            public Vector2D colliderSize;
            public Vector2D colliderOffset;
            public Vector2D triggerSize;
            public Vector2D triggerOffset;
            public float hideCriteria;
            public int sortingOrder;
            public List<string> image;
            public string script;
            public bool manually_touchable;
        }

        private GameObject interactablePrefab;
        private GameObject backgroundPrefab;
        private ProgressManager progress;
        private InvestigationActionExecutor actions;
        private InteractionCTRL interactions;
        private PlayerCTRL player;
        private ChiefManager chief;

        public void Configure(GameObject interactable, GameObject background, ProgressManager progressManager,
            InvestigationActionExecutor executor, InteractionCTRL interactionCTRL, PlayerCTRL playerCTRL,
            ChiefManager chiefManager)
        {
            interactablePrefab = interactable;
            backgroundPrefab = background;
            progress = progressManager;
            actions = executor;
            interactions = interactionCTRL;
            player = playerCTRL;
            chief = chiefManager;
        }

        public IEnumerator InitializeMap(string mapId)
        {
            foreach (InteractionObj placed in FindObjectsByType<InteractionObj>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                placed.Initialize(progress, actions, interactions, player);

            string json = InvestigationJsonLoader.LoadMap(mapId);
            JObject data = JObject.Parse(json);
            List<MapObject> objects = JsonConvert.DeserializeObject<List<MapObject>>(data["interactables"].ToString());

            bool playerPositionSet = false;
            BoxCollider2D footCollider = null;
            if (player != null)
            {
                Transform foot = player.transform.Find("FootCollider");
                if (foot != null) footCollider = foot.GetComponent<BoxCollider2D>();
                if (progress.TryLoadPosition("Player", out Vector3 savedPlayerPosition))
                {
                    actions.SetPlayerPosition(savedPlayerPosition);
                    playerPositionSet = true;
                }
            }

            Transform parent = interactions.InteractablesRoot;
            if (parent == null)
            {
                Debug.LogError("MapBuilder is missing the Interactables root.", this);
                yield break;
            }
            foreach (MapObject mapObject in objects)
            {
                if (!playerPositionSet && mapObject.title == mapId + "/Player")
                {
                    actions.SetPlayerPosition(ToVector3(mapObject.position));
                    playerPositionSet = true;
                }
                Vector2 position = ToVector2(mapObject.position);
                if (progress.TryLoadPosition(mapObject.title, out Vector3 savedPosition)) position = savedPosition;

                GameObject instance = Instantiate(
                    mapObject.title == "background" ? backgroundPrefab : interactablePrefab,
                    position, Quaternion.identity, parent);
                instance.name = mapObject.title;
                instance.GetComponent<SpriteRenderer>().sortingOrder = mapObject.sortingOrder;
                instance.transform.localScale = ToVector3(mapObject.size);

                if (mapObject.title == "background")
                {
                    if (mapId == "Map_House") instance.GetComponent<SpriteRenderer>().color = Color.black;
                    continue;
                }
                string objectName = mapObject.title.Substring(mapObject.title.IndexOf('/') + 1);
                bool isGate = objectName.StartsWith("Gate_", StringComparison.Ordinal);
                if (isGate)
                {
                    instance.tag = "MapGate";
                }
                else if (objectName.StartsWith("Point_", StringComparison.Ordinal))
                {
                    instance.tag = "MapGatePoint";
                    foreach (Collider2D collider in instance.GetComponentsInChildren<Collider2D>(true))
                    {
                        collider.enabled = false;
                        Destroy(collider);
                    }
                    continue;
                }

                BoxCollider2D trigger = instance.GetComponent<BoxCollider2D>();
                if (isGate)
                {
                    trigger.isTrigger = true;
                    bool hasTriggerSize = mapObject.triggerSize.x > 0f && mapObject.triggerSize.y > 0f;
                    Vector2 gateSize = ToVector2(hasTriggerSize ? mapObject.triggerSize : mapObject.colliderSize);
                    trigger.size = gateSize.x > 0f && gateSize.y > 0f ? gateSize : Vector2.one;
                    trigger.offset = ToVector2(hasTriggerSize ? mapObject.triggerOffset : mapObject.colliderOffset);
                }
                else
                {
                    trigger.size = ToVector2(mapObject.triggerSize);
                    trigger.offset = ToVector2(mapObject.triggerOffset);
                }

                bool hasPhysicalCollider = !isGate &&
                    Mathf.Abs(mapObject.colliderSize.x) + Mathf.Abs(mapObject.colliderSize.y) > 0.00001f &&
                    mapObject.colliderShape == "box";
                if (hasPhysicalCollider)
                {
                    GameObject physicalCollider = new GameObject("Collider");
                    physicalCollider.transform.SetParent(instance.transform);
                    physicalCollider.transform.localPosition = Vector3.zero;
                    physicalCollider.transform.localRotation = Quaternion.identity;
                    physicalCollider.transform.localScale = Vector3.one;
                    BoxCollider2D box = physicalCollider.AddComponent<BoxCollider2D>();
                    box.size = ToVector2(mapObject.colliderSize);
                    box.offset = ToVector2(mapObject.colliderOffset);
                    box.isTrigger = false;
                }

                if (mapObject.script == "Hidable")
                {
                    InteractionObj_Hidable hidable = instance.AddComponent<InteractionObj_Hidable>();
                    hidable.SetName(mapObject.title);
                }
                else if (!string.IsNullOrEmpty(mapObject.script))
                {
                    Type type = Type.GetType("Investigation." + mapObject.script);
                    if (type == null || type.IsAbstract || !typeof(InteractionObj).IsAssignableFrom(type))
                    {
                        Debug.LogError("Cannot initialize map '" + mapId + "': object '" + mapObject.title +
                            "' references an invalid InteractionObj script: Investigation." + mapObject.script, this);
                        Destroy(instance);
                        yield break;
                    }
                    instance.AddComponent(type);
                }
                else instance.AddComponent<InteractionObj>();

                InteractionObj interaction = instance.GetComponent<InteractionObj>();
                if (interaction == null)
                {
                    Debug.LogError("Cannot initialize map '" + mapId + "': failed to add an InteractionObj to '" +
                        mapObject.title + "' (script: '" + mapObject.script + "').", this);
                    Destroy(instance);
                    yield break;
                }
                interaction.state = -1;
                interaction.hideCriteria = mapObject.hideCriteria;
                interaction.manuallyTouchable = mapObject.manually_touchable;
                interaction.images = mapObject.image;
                if (mapObject.image != null && mapObject.image.Count > 0 && mapObject.image[0] == "fullblack")
                {
                    instance.GetComponent<SpriteRenderer>().sortingOrder = -200;
                    instance.GetComponent<SpriteRenderer>().enabled = false;
                }
                if (hasPhysicalCollider && footCollider != null)
                {
                    interaction.hideCriteria = mapObject.colliderOffset.y - mapObject.colliderSize.y / 2f -
                                               footCollider.offset.y - footCollider.size.y / 2f;
                }
                interaction.Initialize(progress, actions, interactions, player);
            }

            InitializeMapPart(mapId, parent);

            string automaticInteraction = null;
            bool dialogueOnly = false;
            if (mapId == "Map_House")
            {
                dialogueOnly = true;
                if (chief == null || !chief.HasPendingAutoInteractionOnReturn)
                    automaticInteraction = "Map_House/Cutscene";
                Camera.main.backgroundColor = Color.black;
            }
            else if (mapId == "Map1_Intro")
            {
                dialogueOnly = true;
                automaticInteraction = "Map1_Intro/Cutscene";
                Camera.main.backgroundColor = Color.black;
            }
            else if (mapId == "Map_Dream")
            {
                automaticInteraction = "Map_Dream/Intro";
                Camera.main.backgroundColor = new Color32(233, 183, 223, 255);
            }

            if (dialogueOnly)
            {
                actions.SetPlayerMovement(false);
                actions.SetPlayerSpriteVisible(false);
                actions.CloseInventory(false);
                actions.SetInventoryInteractionEnabled(false);
                actions.HideNotes();
            }

            if (!string.IsNullOrEmpty(automaticInteraction))
            {
                yield return null;
                actions.ForceInteraction(automaticInteraction);
            }
        }

        private void InitializeMapPart(string mapId, Transform mapObjects)
        {
            if (progress.TryLoadMapPart(out string savedMapPart))
            {
                actions.SetCurrentMapPart(savedMapPart);
                return;
            }
            string prefix = mapId + "/Origin_";
            string initialMapPart = null;
            foreach (Transform mapObject in mapObjects)
            {
                if (!mapObject.name.StartsWith(prefix, StringComparison.Ordinal) || mapObject.name.Length == prefix.Length)
                    continue;
                if (initialMapPart != null)
                {
                    Debug.LogWarning("Multiple map part origins found for " + mapId + ". Use a single " + prefix + "(name) object.", this);
                    actions.SetCurrentMapPart(null);
                    return;
                }
                initialMapPart = mapObject.name.Substring(prefix.Length);
            }
            actions.SetCurrentMapPart(initialMapPart);
        }

        private static Vector2 ToVector2(Vector2D value) => new Vector2(value.x, value.y);
        private static Vector3 ToVector3(Vector2D value) => new Vector3(value.x, value.y, 1f);
    }
}
