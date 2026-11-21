using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.Collections;
using System.Collections.Generic;
 
namespace Investigation
{
    public class PlayerCTRL : Utility
    {
        public event Action<InteractionObj, bool> InteractionZoneChanged;
        public InputActions inputAction;
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private GameObject thoughtObj;
        [SerializeField] GameObject footCollider;
        [SerializeField] AudioClip footstepSound1;
        [SerializeField] AudioClip footstepSound2;
        private string currentMapPart;
        public string CurrentMapPart => currentMapPart;
        public bool CanMove => playerCanMove;
        bool isFootStepLeft;
        private InvestigationActionExecutor actionExecutor;
        private Vector2 movementInput;
        Rigidbody2D rigidbody_my;
        bool playerCanMove = true;
        Animator animator_my;

        List<GameObject> layer_consideredObjs = new List<GameObject>();
        int layer_maxBehind;
        public bool isHiding = false;
        public bool canHide = false;
        string hidingBehind="";
        bool isThinking = false;
        Queue<string> thoughtQueue = new Queue<string>();
        Coroutine thoughtCoroutine;

        void Awake()
        {
            inputAction = new InputActions();
            inputAction.Player.Enable();
        }
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            rigidbody_my = GetComponent<Rigidbody2D>();
            animator_my = GetComponent<Animator>();
        }
        private void OnDestroy()
        {
            if (inputAction != null)
            {
                inputAction.Player.Disable();
                inputAction.Dispose();
                inputAction = null;
            }
        }
        Vector2 prevPosition = new Vector2();
        float speedThreshold = 0.1f;
        // Update is called once per frame
        void FixedUpdate()
        {
            Vector2 velocity = (rigidbody_my.position - prevPosition) / Time.fixedDeltaTime;
            float xSpeed = (Mathf.Abs(velocity.x)>=speedThreshold)?(velocity.x/Mathf.Abs(velocity.x)):0;
            float ySpeed = (Mathf.Abs(velocity.y)>=speedThreshold)?(velocity.y/Mathf.Abs(velocity.y)):0;
            animator_my.SetFloat("xSpeed", xSpeed);
            animator_my.SetFloat("ySpeed", ySpeed);
            prevPosition = rigidbody_my.position;

            if (inputAction.Player.Move.ReadValue<Vector2>().sqrMagnitude > 0.01f)
            {
                if(isHiding) {
                    isHiding=false;
                    Think("더이상 숨어 있지 않다.");//hidingBehind+"뒤에서 나왔다.");
                    footCollider.GetComponent<BoxCollider2D>().enabled = true;
                }
            }

            if(playerCanMove){
                movementInput = inputAction.Player.Move.ReadValue<Vector2>();
                rigidbody_my.MovePosition(rigidbody_my.position +new Vector2(movementInput.x, movementInput.y) * Time.deltaTime * moveSpeed);
            }
            layer_maxBehind = 0;
            int hidingCnt=0;
            int maxSortingOrder_of_hidingObject = 0;
            foreach(GameObject obj in layer_consideredObjs)
            {
                if(gameObject.transform.position.y <= obj.transform.position.y + obj.GetComponent<InteractionObj>().hideCriteria)
                {
                    layer_maxBehind = Math.Max(layer_maxBehind, obj.GetComponent<SpriteRenderer>().sortingOrder);
                }/*
                else if(obj.GetComponent<SpriteRenderer>().color.a > 0.05)
                {
                    hidingCnt++;
                    maxSortingOrder_of_hidingObject = Math.Max(maxSortingOrder_of_hidingObject, obj.GetComponent<SpriteRenderer>().sortingOrder);
                }*/
            }
            gameObject.GetComponent<SpriteRenderer>().sortingOrder = layer_maxBehind+1;
            InteractionObj lastInteraction = GetLastTouchableInteraction();
            SpriteRenderer targetRenderer = lastInteraction == null ? null : lastInteraction.GetComponent<SpriteRenderer>();
            canHide = targetRenderer != null &&
                gameObject.GetComponent<SpriteRenderer>().sortingOrder <= targetRenderer.sortingOrder;
        }
        public bool AlreadyHiding(GameObject obj)
        {
            return (isHiding && obj.GetComponent<InteractionObj>() is InteractionObj_Hidable);
        }
        private void OnTriggerEnter2D(Collider2D collision)
        {
            switch (collision.gameObject.tag)
            {
                case "Inv_Interactable":
                    layer_consideredObjs.Add(collision.gameObject);
                    if(collision.GetComponent<InteractionObj>().manuallyTouchable)
                    {
                        if(AlreadyHiding(collision.gameObject))
                        {
                            //nothing
                        }
                        else InteractionZoneChanged?.Invoke(collision.GetComponent<InteractionObj>(), true);

                    }
                    break;
                case "MapGate":
                    if (collision.gameObject.name.Length > 5){
                        string objName = collision.gameObject.name;
                        actionExecutor?.MoveMap(objName.Substring(objName.IndexOf('_')+1)); //Map1/Gate_(name)
                    }
                    else Debug.LogWarning("MapGate has no destination ID: " + collision.gameObject.name, collision);
                    break;
            }
        }
        private void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.gameObject.CompareTag("Inv_Interactable"))
            {
                layer_consideredObjs.Remove(collision.gameObject);
                if(collision.GetComponent<InteractionObj>().manuallyTouchable)
                {
                    InteractionZoneChanged?.Invoke(collision.GetComponent<InteractionObj>(), false);
                    
                }
            }
        }
        public void Think(string thought, bool replaceCurrent = false)
        {
            if (replaceCurrent)
            {
                if (thoughtCoroutine != null)
                {
                    StopCoroutine(thoughtCoroutine);
                    thoughtCoroutine = null;
                }

                thoughtQueue.Clear();
                thoughtObj.SetActive(false);
                isThinking = false;
            }

            thoughtQueue.Enqueue(thought);
            if (thoughtCoroutine == null)
            {
                thoughtCoroutine = StartCoroutine(ThinkC());
            }
        }
        IEnumerator ThinkC()
        {
            while (thoughtQueue.Count > 0)
            {
                isThinking = true;
                string thought = thoughtQueue.Dequeue();
                thoughtObj.transform.Find("Text").GetComponent<TMPro.TextMeshProUGUI>().text = thought;
                thoughtObj.transform.SetAsLastSibling();
                thoughtObj.SetActive(true);
                yield return new WaitForSeconds(2f);
                thoughtObj.SetActive(false);
            }

            isThinking = false;
            thoughtCoroutine = null;
        }
        public void CanPlayerMove(bool canMove)
        {
            playerCanMove = canMove;
            //print(canMove);
        }
        public void DisableInput()
        {
            if (inputAction != null) inputAction.Player.Disable();
        }
        public void SetPlayerActive(bool active) => gameObject.SetActive(active);
        public void SetPlayerPosition(Vector3 position) => gameObject.transform.position = position;
        public void SetCurrentMapPart(string mapPartID) => currentMapPart = mapPartID;
        public Transform GetPlayerTransform() => gameObject.transform;
        public void SetSpriteVisible(bool visible) => GetComponent<SpriteRenderer>().enabled = visible;
        public void SetSortingOrder(int sortingOrder) => GetComponent<SpriteRenderer>().sortingOrder = sortingOrder;
        public Coroutine MovePlayerTo(Vector3 position, float duration = 1f) =>
            StartCoroutine(MoveSmoothly(position, duration));
        public Coroutine FadePlayer(bool visible, float delay = 0f, float duration = 0f) =>
            FadeObject(gameObject, visible, delay, duration, false);
        public void InventoryItemDraggedOn(string itemName)
        {
            switch (itemName)
            {
                case "Inventory_WitchesCloth":
                    Think("여자아이의 옷을 입었다.");
                    actionExecutor?.SetProgress("possessedWitchsCloth", true);
                    actionExecutor?.RemoveItem("Inventory_WitchesCloth");
                    break;
            }
        }
        public void SetActionExecutor(InvestigationActionExecutor executor) => actionExecutor = executor;
        public void Hide(string id, Transform obstacle = null)
        {
            if(canHide) {
                if (string.IsNullOrEmpty(id))
                {
                    InteractionObj lastInteraction = GetLastTouchableInteraction();
                    if (lastInteraction != null)
                    {
                        id = lastInteraction.obj_name;
                        obstacle = lastInteraction.transform;
                    }
                }
                if (obstacle == null) obstacle = FindConsideredInteraction(id)?.transform;
                if (obstacle == null)
                {
                    Think("좀 더 몸을 가려야 숨길 수 있을 것 같다.");
                    return;
                }
                Vector3 obstacleP = obstacle.position;
                footCollider.GetComponent<BoxCollider2D>().enabled = false;
                StartCoroutine(MoveSmoothly(new Vector3(obstacleP.x, gameObject.transform.position.y, gameObject.transform.position.z)));
                isHiding = true;
                hidingBehind = id;
                Think("숨었다.", replaceCurrent: true);//hidingBehind+"뒤에 숨었다.");
            }
            else
            {
                Think("좀 더 몸을 가려야 숨길 수 있을 것 같다.");
            }
        }
        private InteractionObj GetLastTouchableInteraction()
        {
            for (int i = layer_consideredObjs.Count - 1; i >= 0; i--)
            {
                GameObject candidate = layer_consideredObjs[i];
                if (candidate == null) continue;
                InteractionObj interaction = candidate.GetComponent<InteractionObj>();
                if (interaction == null || !interaction.manuallyTouchable || AlreadyHiding(candidate)) continue;
                return interaction;
            }
            return null;
        }
        private InteractionObj FindConsideredInteraction(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (GameObject candidate in layer_consideredObjs)
            {
                if (candidate == null) continue;
                InteractionObj interaction = candidate.GetComponent<InteractionObj>();
                if (interaction != null && (interaction.obj_name == id || candidate.name == id)) return interaction;
            }
            return null;
        }
        public void PlayWalkingSound()
        {
            if(isFootStepLeft) actionExecutor?.PlaySound(footstepSound1);
            else actionExecutor?.PlaySound(footstepSound2);
            isFootStepLeft = !isFootStepLeft;
        }
    }
}
