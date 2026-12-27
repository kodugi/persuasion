using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Investigation
{
    /// <summary>Routes typed cross-owner requests without owning data or UI state.</summary>
    public sealed class InvestigationActionExecutor
    {
        private readonly ProgressManager progress;
        private readonly InteractionCTRL interactions;
        private readonly PlayerCTRL player;
        private readonly GameManager scene;
        private readonly ChiefManager chief;
        private readonly NoteManager notes;
        private readonly InventoryManager inventory;
        private readonly SaveManager saveManager;
        private readonly CutSceneManager cutScenes;
        private readonly AudioManager audio;
        private DialogueBox dialogue;

        public InvestigationActionExecutor(ProgressManager progress, InteractionCTRL interactions,
            PlayerCTRL player, GameManager scene, ChiefManager chief, NoteManager notes,
            InventoryManager inventory, SaveManager saveManager, CutSceneManager cutScenes,
            AudioManager audio)
        {
            this.progress = progress;
            this.interactions = interactions;
            this.player = player;
            this.scene = scene;
            this.chief = chief;
            this.notes = notes;
            this.inventory = inventory;
            this.saveManager = saveManager;
            this.cutScenes = cutScenes;
            this.audio = audio;
        }

        public void SetProgress(string key, object value, bool overwrite = true) => progress?.Add(key, value, overwrite);
        public void ClearOwnerDataForSaveReset()
        {
            progress?.Clear();
            if (notes != null) notes.Clear();
            if (inventory != null) inventory.Clear();
        }
        public void AddItem(string item, bool preview = true) => inventory?.AddItem(item, preview);
        public void RemoveItem(string item, bool preview = true) => inventory?.RemoveItem(item, preview);
        public void AddNote(string title, List<string> content) => notes?.AddNote(title, content);
        public void RemoveNote(string title, string content) => notes?.RemoveNote(title, content);
        public void HideNotes() => notes?.HideUI();
        public void SavePosition(string id, Vector3 position) => progress?.SavePosition(id, position);
        public void SetVariation(string target, List<string> parameters)
        {
            InteractionObj obj = FindObject(target);
            if (obj != null) obj.variation(parameters);
        }
        public void SetObjectState(string target, int state)
        {
            InteractionObj obj = FindObject(target);
            if (obj != null) obj.SetState(state);
        }
        public void FadeObjectImages(string target, int currentImage, int nextImage, float delay, float duration)
        {
            InteractionObj obj = FindObject(target);
            if (obj != null) obj.FadeSwitch(currentImage, nextImage, delay, duration);
        }
        public void SetObjectSpriteVisible(string target, bool visible)
        {
            InteractionObj obj = FindObject(target);
            obj?.SetSpriteVisible(visible);
        }
        public void SetObjectSortingOrder(string target, int order)
        {
            InteractionObj obj = FindObject(target);
            obj?.SetSortingOrder(order);
        }
        public void ForceInteraction(string target) => interactions?.ForceInteraction(target);
        public void ForceInteractionWhenAvailable(string target) => interactions?.ForceInteractionWhenAvailable(target);
        public void SetPlayerMovement(bool enabled) => player?.CanPlayerMove(enabled);
        public void DisablePlayerInput() => player?.DisableInput();
        public void DisableInventoryInput() => inventory?.DisableInput();
        public void CloseInventory(bool doFade = true) => inventory?.CloseInventory(doFade);
        public void SetInventoryInteractionEnabled(bool enabled) => inventory?.SetInteractionEnabled(enabled);
        public void ShowThought(string thought) => player?.Think(thought);
        public void HidePlayer(string target)
        {
            InteractionObj obstacle = FindObject(target);
            player?.Hide(target, obstacle == null ? null : obstacle.transform);
        }
        public Transform GetPlayerTransform() => player == null ? null : player.GetPlayerTransform();
        public GameObject GetPlayerObject() => player == null ? null : player.gameObject;
        public Vector3 GetPlayerPosition() => player == null ? Vector3.zero : player.transform.position;
        public bool IsPlayerHiding() => player != null && player.isHiding;
        public void SetPlayerActive(bool active) => player?.SetPlayerActive(active);
        public void SetPlayerPosition(Vector3 position) => player?.SetPlayerPosition(position);
        public void SetCurrentMapPart(string mapPartID)
        {
            if (player == null) return;
            player.SetCurrentMapPart(mapPartID);
            progress?.SavePlayerLocation(mapPartID, player.transform.position);
        }
        public void SetPlayerSpriteVisible(bool visible) => player?.SetSpriteVisible(visible);
        public void SetPlayerSortingOrder(int sortingOrder) => player?.SetSortingOrder(sortingOrder);
        public Coroutine MovePlayerTo(Vector3 position, float duration = 1f) => player?.MovePlayerTo(position, duration);
        public Coroutine FadePlayer(bool visible, float duration = 0f) => player?.FadePlayer(visible, 0f, duration);
        public void MoveCamera(Transform target, float duration) => scene?.ChangeCamera(target, duration);
        public void StartCutScene(string title) => cutScenes?.CutScene(title);
        public void LoadPersuasion(string title, string autoReturn, string returnMap) => chief?.StartPersuasion(title, autoReturn, returnMap);
        public void LoadInvestigationMap(string title) => chief?.StartInvestigation(title, false);
        public void ChangeInvestigationMap(string title) => chief?.ChangeInvestigationMap(title);
        public void ReturnToStartScene() => chief?.ReturnToStartScene();
        public void GameOver(string reason) => chief?.Inv_GameOver(reason);
        public void PlayBGM(string id, float maximumDuration = -1f) => audio?.PlayBGM(id, maximumDuration);
        public void PlaySound(AudioClip clip) => audio?.PlayOneShot(clip);
        public void ResetAudioAfterGameOver(bool resumeBGM = true) => audio?.ResetAudioAfterGameOver(resumeBGM);
        public void StopBGM() => audio?.StopBGM();
        public void BeginDialogue(string title, IReadOnlyList<string> images) => dialogue?.Begin(title, images);
        public void CloseDialogue() => dialogue?.Close();
        public void ShowDialogueLine(string text, IReadOnlyList<(string id, string text)> choices) =>
            dialogue?.ShowLine(text, choices);
        public void SetDialogueBox(DialogueBox dialogueBox) => dialogue = dialogueBox;
        public void JumpDialogue(string id) => interactions?.JumpDialogue(id);
        public void ChangeDialogueImage(string image, int position) => dialogue?.ChangeImage(image, position);
        public void ChangeDialogueTitle(string title) => dialogue?.ChangeTitle(title);
        public void UseInventoryItemOnObject(string target, string item)
        {
            InteractionObj obj = FindObject(target);
            obj?.InventoryItemDraggedOn(item);
        }
        public void UseInventoryItemOnPlayer(string item) => player?.InventoryItemDraggedOn(item);
        public Coroutine FadeScreen(bool fadeIn, float delay = 0f, float duration = 1f,
            GameObject target = null, float lowOpacity = 0f, float highOpacity = 1f) =>
            cutScenes == null ? null : cutScenes.FadeScreen(fadeIn, delay, duration, target, lowOpacity, highOpacity);

        public void ExecuteJsonEffect(JObject effect, string objectId)
        {
            if (effect == null) return;
            if (!TryValidateEffect(effect, out string effectType))
            {
                Debug.LogWarning("Ignoring malformed Investigation effect: " + effect);
                return;
            }
            string targetId = (string)effect["target"];
            if (targetId == "$self") targetId = objectId;
            switch (effectType)
            {
                case "note":
                    if (saveManager.TryGetGeneralData("noteLock", out object noteLock) && !(bool)noteLock)
                    {
                        var content = effect["content"].ToObject<List<string>>();
                        AddNote((string)effect["topic"], content);
                    }
                    break;
                case "noteRemove":
                    if (saveManager.TryGetGeneralData("noteLock", out object removeLock) && !(bool)removeLock)
                        RemoveNote((string)effect["topic"], (string)effect["content"][0]);
                    break;
                case "variation":
                    SetVariation(targetId, effect["parameters"].ToObject<List<string>>());
                    break;
                case "item":
                    AddItem((string)effect["name"]);
                    break;
                case "item_remove":
                    RemoveItem((string)effect["name"]);
                    break;
                case "persuade":
                    LoadPersuasion((string)effect["title"], (string)effect["autoReturn"], (string)effect["returnMap"]);
                    break;
                case "anotherMap":
                    LoadInvestigationMap((string)effect["title"]);
                    break;
                case "delete":
                    InteractionObj deletionTarget = FindObject(targetId);
                    if (deletionTarget != null) deletionTarget.RemoveFromScene();
                    else Debug.LogWarning("Tried to delete a not-existing object: " + targetId);
                    break;
                case "changeTitle":
                    ChangeDialogueTitle((string)effect["title"]);
                    break;
                case "changeImage":
                    ChangeDialogueImage((string)effect["image"], (int)effect["position"]);
                    break;
                case "playSound":
                    if ((string)effect["source"] == "BGM") PlayBGM((string)effect["clip"]);
                    break;
                case "thought":
                    ShowThought((string)effect["thought"]);
                    break;
                case "progress":
                    SetProgress((string)effect["key"], effect["value"]);
                    break;
                case "cutScene":
                    StartCutScene((string)effect["title"]);
                    break;
                case "changeMap":
                    ChangeInvestigationMap((string)effect["title"]);
                    break;
                case "forceInteraction":
                    ForceInteraction(targetId);
                    break;
                case "hide":
                    HidePlayer((string)effect["name"]);
                    break;
                case "FinalMap":
                    saveManager.AddGeneralData("FinalMap", (string)effect["title"]);
                    break;
                case "changeCamera":
                    Transform target = targetId == "Player" ? GetPlayerTransform() : FindObject(targetId)?.transform;
                    if (target != null) MoveCamera(target, (float)effect["duration"]);
                    break;
                case "shakeCharacter":
                    if (dialogue != null)
                        dialogue.ShakeCharacter((int)effect["position"], (float)effect["strength"]);
                    break;
                default:
                    Debug.LogWarning("Unknown Investigation effect type: " + effectType);
                    break;
            }
        }

        private static bool TryValidateEffect(JObject effect, out string effectType)
        {
            effectType = effect["type"]?.Type == JTokenType.String ? (string)effect["type"] : null;
            if (effectType == null) return false;

            bool HasString(string key) => effect[key]?.Type == JTokenType.String;
            bool HasStringArray(string key) => effect[key] is JArray array && array.All(item => item.Type == JTokenType.String);
            bool HasParameterArray(string key) => effect[key] is JArray array && array.All(item =>
                item.Type == JTokenType.String || item.Type == JTokenType.Integer ||
                item.Type == JTokenType.Float || item.Type == JTokenType.Boolean);
            bool HasNumber(string key) => effect[key]?.Type == JTokenType.Integer || effect[key]?.Type == JTokenType.Float;
            switch (effectType)
            {
                case "note": return HasString("topic") && HasStringArray("content");
                case "noteRemove": return HasString("topic") && HasStringArray("content") && ((JArray)effect["content"]).Count > 0;
                case "variation": return HasString("target") && HasParameterArray("parameters");
                case "item":
                case "item_remove": return HasString("name");
                case "persuade": return HasString("title") &&
                    (!effect.ContainsKey("autoReturn") || HasString("autoReturn")) &&
                    (!effect.ContainsKey("returnMap") || HasString("returnMap"));
                case "anotherMap":
                case "cutScene":
                case "changeMap": return HasString("title");
                case "delete":
                case "forceInteraction": return HasString("target");
                case "changeTitle": return HasString("title");
                case "changeImage": return HasString("image") && HasNumber("position");
                case "playSound": return HasString("source") && HasString("clip");
                case "thought": return HasString("thought");
                case "progress": return HasString("key") && effect.ContainsKey("value");
                case "hide": return HasString("name");
                case "FinalMap": return HasString("title");
                case "changeCamera": return HasString("target") && HasNumber("duration");
                case "shakeCharacter": return HasNumber("position") && HasNumber("strength");
                default: return true;
            }
        }

        public InteractionObj FindObject(string id)
        {
            Transform target = interactions == null ? null : interactions.FindInteractableObj(id);
            return target == null ? null : target.GetComponent<InteractionObj>();
        }

        public void MoveMap(string destinationMapPartID)
        {
            if (player == null || cutScenes == null || scene == null || cutScenes.IsMovingMap) return;
            string originMapPartID = player.CurrentMapPart;
            string mapId = scene.getID();
            if (string.IsNullOrEmpty(originMapPartID) || string.IsNullOrEmpty(destinationMapPartID))
            {
                Debug.LogWarning("MoveMap requires a current and destination map part.");
                return;
            }
            if (destinationMapPartID == originMapPartID) return;

            string arrivalID = $"{mapId}/Point_{destinationMapPartID}_{originMapPartID}";
            Transform arrival = interactions == null ? null : interactions.FindInteractableObj(arrivalID);
            if (arrival == null)
            {
                Debug.LogWarning("MoveMap arrival object not found: " + arrivalID);
                return;
            }
            cutScenes.MoveMap(arrival.position, destinationMapPartID, player.CanMove);
        }

    }
}
