using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Investigation
{
    public interface IInteractionObjectLookup
    {
        InteractionObj FindInteractionObject(string target);
    }

public class InteractionObj : Utility
    {
        public string obj_name;
        public float hideCriteria;
        private int _state=0;
        public int state
        {
            get
            {
                return _state;
            }
            set
            {
                if(_state != value) SetImage(value);
                _state = value;
            }
        }
        protected ProgressManager progressManager;
        protected InvestigationActionExecutor actionExecutor;
        protected IInteractionObjectLookup interactionObjectLookup;
        protected PlayerCTRL playerController;
        public bool manuallyTouchable = true;
        public List<string> images = null;
        public bool singleImage;
        List<AsyncOperationHandle<Sprite>> handles = new List<AsyncOperationHandle<Sprite>>();

        private bool initialized;
        public void Initialize(ProgressManager progress, InvestigationActionExecutor executor,
            IInteractionObjectLookup interactionObjects, PlayerCTRL player)
        {
            if (initialized) return;
            initialized = true;
            obj_name = gameObject.name;
            interactionObjectLookup = interactionObjects;
            progressManager = progress;
            actionExecutor = executor;
            playerController = player;
            CheckState();
            Starter();
        }
        virtual public string StartInteraction()
        {
            if (progressManager != null)
            {
                CheckState();
            }
            return obj_name;
        }
        virtual public void EndInteraction()
        {
            
        }
        virtual public void CheckState()
        {
            /*
            if(check_name == "")
            {
                check_name = obj_name;
            }*/
            string check_name = obj_name;
            int original_state = state;
            if (progressManager != null && progressManager.TryGet(check_name + "state", out object result))
            {
                state = Convert.ToInt32(result);
                //dbg+="yes, "+state;
            }
            else
            {
                state = 0;
                //dbg+="no";
            }
            if(original_state != state)
            {
                SetImage(state);
            }
            //print(dbg);
        }
        virtual protected void Starter()
        {
            
        }
        virtual public void variation(List<string> parameters=null)
        {
            actionExecutor?.SetProgress(obj_name + "state", state);
        }
        public void SetState(int value)
        {
            state = value;
            actionExecutor?.SetProgress(obj_name + "state", state);
        }
        public void SetSpriteVisible(bool visible)
        {
            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.enabled = visible;
        }
        public void SetSortingOrder(int order)
        {
            SpriteRenderer renderer = GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.sortingOrder = order;
        }
        public void RemoveFromScene() => Destroy(gameObject);
        virtual public void InventoryItemDraggedOn(string itemName)
        {
            //print("hey!"+itemName);
        }
        virtual public void SetImage(int stateI)
        {
            if(images == null) return;
            foreach(var handle in handles)
            {
                if(handle.IsValid()) Addressables.Release(handle);
            }
            //if (!string.IsNullOrEmpty(obj.image)) 
            if(images.Count > stateI)
            {
                //print(images[stateI]);
                SetSpriteImage<SpriteRenderer>(gameObject, images[stateI], handles);
            }
            else if(images.Count == 1)//singleImage)
            {
                //print("ww");
                SetSpriteImage<SpriteRenderer>(gameObject, images[0], handles);
            }
            else
            {
                //print("No Allocated Image");
            }
        }
        virtual public void FadeSwitch(int curr_img_id, int change_img_id, float delay, float fadingTime)
        {
            GameObject fadingOut = new GameObject();
            fadingOut.transform.position = gameObject.transform.position;
            fadingOut.AddComponent<SpriteRenderer>();
            SetSpriteImage<SpriteRenderer>(fadingOut, images[curr_img_id]);
            SetImage(change_img_id);
            FadeObject(gameObject, true, delay, fadingTime, false);
            FadeObject(fadingOut, false, delay, fadingTime, true);
        }
        virtual protected void SaveCurrPos()
        {
            actionExecutor?.SavePosition(obj_name, gameObject.transform.position);
        }
    }
}
