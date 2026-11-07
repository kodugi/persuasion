using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Investigation
{
public class InteractionObj_Map1_Houses: InteractionObj_Hidable
    {
        GameObject faceImg;
        List<AsyncOperationHandle<Sprite>> handles = new List<AsyncOperationHandle<Sprite>>();
        override protected void Starter()
        {
            if(obj_name == "Map1/House_WitchMother" || obj_name == "Map1/House16")
            {
                isHidingMode = true;
            }
            else
            {
                isHidingMode = false;
                if(obj_name == "Map1/House1")
                {
                    manuallyTouchable = true;
                }
            }
            /*
            if(obj_name == "Map1/House1" && state==0) {
                isHidingMode = false;
                manuallyTouchable = true;
            }
            else isHidingMode = true; // 나중에 대사 생기면 false로하고*/

            
            faceImg = new GameObject($"{gameObject.name}_Face");

            faceImg.transform.SetParent(transform, false);
            faceImg.transform.localPosition = Vector3.zero;
            faceImg.transform.localRotation = Quaternion.identity;
            faceImg.transform.localScale = Vector3.one * 0.5f;

            SpriteRenderer originalRenderer = GetComponent<SpriteRenderer>();
            SpriteRenderer faceRenderer = faceImg.AddComponent<SpriteRenderer>();

            faceRenderer.sortingLayerID = originalRenderer.sortingLayerID;
            faceRenderer.sortingOrder = originalRenderer.sortingOrder + 1;

            string path = obj_name.Replace("/", "_") + "_Face";

            faceImg.SetActive(false);
            /*
            SetSpriteImage<SpriteRenderer>(faceImg, path, handles);
            */
        }
        void OnDestroy()
        {
            if(gameObject.name.Contains("Clone")) return;
            if(handles != null) ClearHandles(handles);
        }
        override public void variation(List<string> parameters = null)
        {
            //if(state != 0 && obj_name!="Map1/Cave") isHidingMode = true;
            foreach(string parameter in parameters)
            {
                switch (parameter)
                {
                    case "faceOn":
                        SetFaceVisible(true);
                        break;
                    case "faceOff":
                        SetFaceVisible(false);
                        break;
                    case "firstTalkDone":
                        state = 1;
                        break;
                    case "EnterDoor":
                        EnterDoor();
                        break;
                    case "OpenDoor":
                        OpenDoor();
                        break;
                    case "CloseDoor":
                        CloseDoor();
                        break;
                }
            }
            base.variation();
        }
        public void EnterDoor()
        {
            StartCoroutine(EnteringDoor());
        }
        private IEnumerator EnteringDoor()
        {
            OpenDoor();
            yield return new WaitForSeconds(1);
            CloseDoor();
        }
        public void OpenDoor()
        {
            
        }
        public void CloseDoor()
        {
            
        }
        protected void SetFaceVisible(bool visible)
        {
            if (visible) OpenDoor();
            else CloseDoor();
            if (faceImg != null) faceImg.SetActive(visible);
        }
    }
}
