using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.EventSystems;

namespace Investigation
{
    public class InventoryManager : Utility
    {
        public InputActions inputAction { get; private set; }
        private GameObject inventoryPanel;
        private GameObject inventoryContentHolder;
        private CustomScrollRect inventoryOperator;
        private GameObject inventoryItemPrefab;
        private GameObject inventoryItemFloatingPrefab;
        private SaveManager saveManager;
        private InvestigationActionExecutor actionExecutor;
        private Canvas canvas;
        List<string> inventoryItems = new List<string>();
        List<AsyncOperationHandle<Sprite>> inventoryHandles = new List<AsyncOperationHandle<Sprite>>();
        private Coroutine panelFading;
        string floatingItemName="";
        bool autoClose = false;
        private bool interactionEnabled = true;
        public void Configure(SaveManager save, InvestigationActionExecutor actions, Canvas canvasReference,
            GameObject panel, GameObject itemPrefab, GameObject floatingPrefab)
        {
            saveManager = save;
            actionExecutor = actions;
            canvas = canvasReference;
            inventoryPanel = panel;
            inventoryItemPrefab = itemPrefab;
            inventoryItemFloatingPrefab = floatingPrefab;
        }
        public void Initialize()
        {
            if (inventoryPanel == null)
            {
                Debug.LogError("InventoryManager requires an inventory panel reference.", this);
                return;
            }
            if (saveManager != null) saveManager.TryLoadData("inventory", out inventoryItems);
            if (inputAction == null) inputAction = new InputActions();
            inputAction.Player.Enable();
            inventoryContentHolder = inventoryPanel.transform.Find("Scroll").Find("Viewport").Find("Content").gameObject;
            inventoryOperator = inventoryPanel.transform.Find("Scroll").GetComponent<CustomScrollRect>();
            inventoryOperator.inventoryManager = this;
            //PreviewInventory();
        }
        public void Tick()
        {
            if (inputAction == null) return;
            if(inputAction.Player.Interact.WasPressedThisFrame())
            {
                autoClose = false;
                if(inventoryPanel.activeSelf)
                {
                    if(panelFading != null)
                    {
                        StopFading(inventoryPanel, 1f);
                        panelFading = null;
                        OpenInventory(false);
                    }
                    else
                    {
                        CloseInventory();
                    }
                }
                else
                {
                    OpenInventory();
                }
            }
        }
        private void Update()
        {
            if (interactionEnabled) Tick();
        }
        public void SetInteractionEnabled(bool enabled) => interactionEnabled = enabled;
        Vector2 InventoryItemPosCalc(int index)
        {
            Vector2 pos = new Vector2(0,0);
            return pos;
        }
        void OpenInventory(bool doFade = true)
        {
            CloseInventory(false);
            for(int i = 0; i < inventoryItems.Count; i++)
            {
                string item = inventoryItems[i];
                GameObject newItem = Instantiate(inventoryItemPrefab, inventoryContentHolder.transform);
                //RectTransform rt = newItem.GetComponent<RectTransform>();
                //rt.anchoredPosition = InventoryItemPosCalc(i);
                newItem.name = item+"_"+i.ToString();
                //newItem.transform.GetChild(0).name = item+"_"+i.ToString();
                SetSpriteImage<Image>(newItem.gameObject, item, inventoryHandles);
            }
            inventoryPanel.SetActive(true);
            if(doFade) FadeObject(inventoryPanel, true, 0f, 0f, false);
            panelFading = null;
        }
        public void CloseInventory(bool doFade=true)
        {
            if (inventoryPanel == null) return;
            if (doFade)
            {
                panelFading = FadeObject(inventoryPanel, false, 0f, 0f, false);
            }
            else
            {
                inventoryPanel.SetActive(false);
            }
            if (inventoryContentHolder != null && inventoryContentHolder.transform.childCount > 0)
            {
                foreach (Transform child in inventoryContentHolder.transform)
                {
                    Destroy(child.gameObject);
                }
            }
            ClearHandles(inventoryHandles);
        }
        void PreviewInventory()
        {
            OpenInventory();
            //panelFading = FadeObject(inventoryPanel, false, 2f, 2f, false);
            panelFading = StartCoroutine(AutoCloseInventory(4f));
            // delay
            //CloseInventory();
        }
        IEnumerator AutoCloseInventory(float time)
        {
            autoClose = true;
            yield return new WaitForSeconds(time);
            //if(panelFading != null) panelFading = null;
            if(!autoClose) yield break;
            CloseInventory();
        }
        public void AddItem(string itemName, bool doPreview=true)
        {            
            bool doQuit = AddItemException(itemName);
            if(doQuit) return;
            inventoryItems.Add(itemName);
            saveManager?.SaveData("inventory", data:inventoryItems);
            if(doPreview) PreviewInventory();
        }
        bool AddItemException(string itemName)
        {
            print("This Shouldn't be Printed");
            switch (itemName)
            {
                case "note":
                    actionExecutor?.SetProgress("notePossessed", true);
                    return true;
                    //break;
                default:
                    return false;
                    //break;
            }
        }
        public void RemoveItem(string itemName, bool doPreview=true)
        {
            inventoryItems.Remove(itemName);
            saveManager?.SaveData("inventory", data:inventoryItems);
            if(doPreview) PreviewInventory();
        }
        public void ItemClicked(int selectionIdx, GameObject selectionObj)
        {
            string item = inventoryItems[selectionIdx];
            if (canvas == null)
            {
                Debug.LogError("InventoryManager requires a Canvas reference to start item dragging.", this);
                return;
            }

            GameObject floatingItem = Instantiate(inventoryItemFloatingPrefab, selectionObj.transform.position, Quaternion.identity, canvas.transform);
            floatingItem.name = item+"_"+selectionIdx.ToString()+"_Floating";
            SetSpriteImage<Image>(floatingItem, item, inventoryHandles);
            FloatItemCTRL obj_inv_FloatItemCTRL = floatingItem.AddComponent<FloatItemCTRL>();
            obj_inv_FloatItemCTRL.Initialize(this, canvas);
            floatingItemName = item;
            RemoveItem(item,false);
            OpenInventory();
        }
        public void ItemRelease()
        {
            PointerEventData data = new PointerEventData(EventSystem.current);
            data.position = Input.mousePosition;

            List<RaycastResult> results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, results);
            
            int targetObjIdx = -1;
            foreach(var result in results)
            {
                //print("161"+result.gameObject.name);
                if(result.gameObject.tag == "InventoryObj")
                {
                    if(result.gameObject.name.Contains("Float")) continue;
                    int candidateIndex = int.Parse(result.gameObject.name.Substring(result.gameObject.name.LastIndexOf('_')+1));
                    if (candidateIndex >= 0 && candidateIndex < inventoryItems.Count)
                        targetObjIdx = candidateIndex;
                }
            }
            AddItem(floatingItemName, false);
            OpenInventory();
            if(targetObjIdx != -1)
            {
                CombinationEffect(inventoryItems.Count - 1, targetObjIdx);
            }

            Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Collider2D[] hits = Physics2D.OverlapPointAll(mousePos);
            foreach (Collider2D hit in hits)
            {
                //print(hit.gameObject.name);
                if(hit.gameObject.tag == "Inv_Interactable")
                {
                    InteractionObj interactionObj = hit.gameObject.GetComponent<InteractionObj>();
                    if (interactionObj != null) actionExecutor?.UseInventoryItemOnObject(interactionObj.obj_name, floatingItemName);
                }
                else if(hit.gameObject.tag == "Player")
                {
                    actionExecutor?.UseInventoryItemOnPlayer(floatingItemName);
                }
            }
        }
        Dictionary<string, string> combinations = new Dictionary<string, string>
        {
            { "Inventory_FishNet&Inventory_ButterflyNet_torn", "Inventory_ButterflyNet" }
        };
        void CombinationEffect(int id1, int id2)
        {
            if (id1 < 0 || id1 >= inventoryItems.Count || id2 < 0 || id2 >= inventoryItems.Count || id1 == id2)
                return;
            string newItem = CombinationEffectChecker(inventoryItems[id1], inventoryItems[id2]);
            if(newItem == "") return;
            int firstIndex = Mathf.Max(id1, id2);
            int secondIndex = Mathf.Min(id1, id2);
            inventoryItems.RemoveAt(firstIndex);
            inventoryItems.RemoveAt(secondIndex);
            saveManager?.SaveData("inventory", data: inventoryItems);
            AddItem(newItem);
            CombinationEvent(newItem);
            CloseInventory();
            OpenInventory();
        }
        string CombinationEffectChecker(string name1, string name2)
        {
            string combination = name1 + "&" + name2;
            if (combinations.ContainsKey(combination)) return combinations[combination];
            combination = name2 + "&" + name1;
            if (combinations.ContainsKey(combination)) return combinations[combination];
            return "";
        }
        void CombinationEvent(string newItem)
        {
            switch (newItem)
            {
                case "Inventory_ButterflyNet":
                    actionExecutor?.ShowThought("새도 잡을 수 있을 것 같은 커다란 잠자리채를 만들었다!");
                    break;
            }
        }
        public void Clear()
        {
            inventoryItems.Clear();
            if (inventoryPanel != null) CloseInventory(false);
        }
        public void DisableInput()
        {
            if (inputAction != null) inputAction.Player.Disable();
        }
        private void OnDestroy()
        {
            ClearHandles(inventoryHandles);
            if (inputAction != null)
            {
                inputAction.Player.Disable();
                inputAction.Dispose();
                inputAction = null;
            }
        }
    }
}
