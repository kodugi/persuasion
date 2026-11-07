using UnityEngine;
using UnityEngine.UI;
using Newtonsoft.Json.Linq;
using System;
using System.Collections;
using System.Collections.Generic;

namespace Investigation
{
    public class InteractionCTRL : Utility, IInteractionObjectLookup
    {
        [SerializeField] private DialogueBox dialogueBoxPrefab;
        [SerializeField] private Transform dialogueCanvas;
        [SerializeField] private GameObject interactionGuide;
        [SerializeField] private List<int> anchorPosition;
        [SerializeField] private GameObject interactables;
        [SerializeField] private GameObject previewMap;
        DialogueBox _dialogueScript;
        public DialogueBox dialogueScript
        {
            get => _dialogueScript;
            set
            {
                _dialogueScript = value;
            }
        }
        PlayerCTRL playerCTRL;
        private Vector2 anchorPos;
        private InvestigationActionExecutor actionExecutor;
        private string activeInteractionName;
        private readonly List<InteractionObj> interactionQueue = new List<InteractionObj>();
        private readonly Queue<string> pendingInteractions = new Queue<string>();
        private bool isInteracting = false;
        public Transform InteractablesRoot => interactables == null ? null : interactables.transform;
        void Start()
        {
            interactionGuide.SetActive(false);
            anchorPos = new Vector2(anchorPosition[0], anchorPosition[1]);
            if (dialogueScript == null) InitializeDialogueBox();
        }
        public void InitializeDialogueBox()
        {
            if (dialogueScript != null) return;
            if (dialogueBoxPrefab == null || dialogueCanvas == null)
            {
                Debug.LogError("InteractionCTRL requires a DialogueBox prefab and Canvas reference.", this);
                return;
            }
            GameObject dialogueObject = Instantiate(dialogueBoxPrefab.gameObject, dialogueCanvas);
            dialogueScript = dialogueObject.GetComponent<DialogueBox>();
            if (dialogueScript == null)
            {
                Debug.LogError("The assigned dialogue prefab has no DialogueBox component.", dialogueObject);
                Destroy(dialogueObject);
                return;
            }
            dialogueScript.ChoiceSelected += OnDialogueChoiceSelected;
            dialogueObject.SetActive(false);
            actionExecutor?.SetDialogueBox(dialogueScript);
        }
        public void SetPlayerController(PlayerCTRL player)
        {
            if (playerCTRL != null) playerCTRL.InteractionZoneChanged -= OnInteractionZoneChanged;
            playerCTRL = player;
            if (playerCTRL != null) playerCTRL.InteractionZoneChanged += OnInteractionZoneChanged;
        }
        public void SetActionExecutor(InvestigationActionExecutor executor) => actionExecutor = executor;
        private void OnDestroy()
        {
            if (playerCTRL != null) playerCTRL.InteractionZoneChanged -= OnInteractionZoneChanged;
            if (dialogueScript != null) dialogueScript.ChoiceSelected -= OnDialogueChoiceSelected;
        }
        private void OnDialogueChoiceSelected(int nextIndex, List<JObject> effects)
        {
            foreach (JObject effect in effects) actionExecutor?.ExecuteJsonEffect(effect);
            if (nextIndex == -1)
            {
                SignalEnding(activeInteractionName);
                EndInteraction();
            }
            else actionExecutor?.DisplayDialogue(nextIndex);
        }
        private void OnInteractionZoneChanged(InteractionObj interactionObj, bool entered)
        {
            if (interactionObj != null) QueueInteraction(interactionObj, entered);
        }
        public string GetLastQueue()
        {
            for(int i = interactionQueue.Count - 1; i >=0; i--)
            {
                InteractionObj interactionObj = interactionQueue[i];
                if (interactionObj == null) continue;
                if (playerCTRL.AlreadyHiding(interactionObj.gameObject))
                {
                    continue;
                }
                return interactionObj.obj_name;
            }
            return null;
        }
        void Update()
        {
            if (!isInteracting && GetLastQueue()!=null && Input.GetKeyDown(KeyCode.X))
            {
                string id = GetLastQueue();
                if(id != null) Interact(id);
            }
        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="name">Object Name</param>
        public void QueueInteraction(InteractionObj interactionObj, bool insertion)
        {
            if (insertion)
            {
                if (!interactionQueue.Contains(interactionObj)) interactionQueue.Add(interactionObj);
            }
            else {
                if (interactionQueue.Contains(interactionObj)) interactionQueue.Remove(interactionObj);
                else Debug.LogWarning("Attempted to remove an interaction that was not in the queue: " + interactionObj.obj_name);
            }
            InteractionGuideUpdate();
        }

        void FixedUpdate()
        {
            ImageBlink();
        }
        [SerializeField] float blinkDuration = 2f;
        [SerializeField] float minOpacity = 0.2f;
        float blinkCurr = 0;
        SpriteRenderer curr_img=null;
        Color original_Color;
        void ImageBlink()
        {
            if(curr_img == null || isInteracting) return;
            blinkCurr+=Time.deltaTime;
            if(blinkCurr >= blinkDuration) blinkCurr = 0;
            float opacity = (Math.Abs(blinkCurr-(blinkDuration/2))/blinkDuration)*(1-minOpacity)+minOpacity;
            Color new_Color = new Color(original_Color.r, original_Color.g, original_Color.b, opacity);
            curr_img.color = new_Color;
        }
        void FinishBlinking()
        {
            if(curr_img != null) curr_img.color = new Color(original_Color.r, original_Color.g, original_Color.b, 1);
        }
        private void InteractionGuideUpdate(string mode = "default")
        {
            string id = GetLastQueue();
            if(id == null) {
                FinishBlinking();
                curr_img = null;
            }
            else {
                GameObject temp_obj = FindInteractableObj(id).gameObject;
                if (temp_obj.GetComponent<InteractionObj>().manuallyTouchable)
                {
                    SpriteRenderer temp_img = temp_obj.GetComponent<SpriteRenderer>();
                    if(curr_img != temp_img) {
                        FinishBlinking();
                    }
                    curr_img = temp_img;
                    original_Color = curr_img.color;
                }
            }
        }
        public void ForceInteraction(string name)
        {
            Interact(name);/*
            if (interactionQueue.Contains(name)) Interact(name);
            else Debug.LogWarning("Attempted to force an interaction that was not in the queue: " + name);*/
        }
        public void ForceInteractionWhenAvailable(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (!isInteracting)
            {
                Interact(name);
                return;
            }
            pendingInteractions.Enqueue(name);
        }
        private void Interact(string name)
        {
            string id = name;
            EndInteraction(isStarting: true);
            isInteracting = true;
            actionExecutor?.SetPlayerMovement(false);
            FinishBlinking();
            //InteractionGuideUpdate("off");

            int state = 0;
            if(FindInteractableObj(id) != null)
            {
                InteractionObj interactingObj = FindInteractableObj(id).GetComponent<InteractionObj>();
                id = interactingObj.StartInteraction();
                state = interactingObj.state;
                if(id.Contains("Hidable")) state = 0;
            }
            string json = InvestigationJsonLoader.LoadDialogue(id, state);
            JObject data = JObject.Parse(json);
            //obj.GetComponent<RectTransform>().anchoredPosition = anchorPos;
            activeInteractionName = name;
            actionExecutor?.BeginDialogue(data);
        }
        public void SignalEnding(string name)
        {
            //print("ending"+name);
            InteractionObj interactingObj = null;
            if(FindInteractableObj(name) != null) interactingObj = FindInteractableObj(name).GetComponent<InteractionObj>();
            if(interactingObj != null) interactingObj.EndInteraction();
        }
        public void InteractionEnd(bool isStarting = false)
        {
            actionExecutor?.CloseDialogue();
            isInteracting = false;
            actionExecutor?.SetPlayerMovement(true);
            InteractionGuideUpdate();
            if (!isStarting && pendingInteractions.Count > 0)
                Interact(pendingInteractions.Dequeue());
        }
        public void EndInteraction(bool isStarting=false)
        {
            InteractionEnd(isStarting);
        }
        public Transform FindInteractableObj(string target)
        {
            if (interactables == null) return null;
            foreach (Transform child in interactables.transform)
            {
                if(child.gameObject.name==target) return child;
            }
            return null;
        }
        public InteractionObj FindInteractionObject(string target)
        {
            Transform found = FindInteractableObj(target);
            return found == null ? null : found.GetComponent<InteractionObj>();
        }
        public void SaveObjPos(string obj_name, Vector3 currPos)
        {
            actionExecutor?.SavePosition(obj_name, currPos);
        }
        public void JumpDialogue(int destination)
        {
            actionExecutor?.DisplayDialogue(destination, true);
        }
    }
}
