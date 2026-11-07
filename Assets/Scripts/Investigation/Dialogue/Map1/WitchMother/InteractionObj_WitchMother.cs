using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Investigation
{
public class InteractionObj_WitchMother: InteractionObj
    {
        bool amIInteracting = false;
        bool haveWarned = false;
        float walkingSpeed = 1.5f;
        bool isPlayerInside = false;
        
        override public void CheckState()
        {
            int original_state = state;
            base.CheckState();
            //print(state);
            if (state==0)
            {
                gameObject.transform.GetChild(0).GetComponent<BoxCollider2D>().enabled=false;
                return;
            }
            else if(state==1 || state == 2)
            {
                if (playerController.isHiding)
                {
                    state = 2;
                }
                else state=1;
            }
            else if (state ==3)
            {
                progressManager.TryGet("possessedWitchsCloth", out object possessed);
                bool isPossessed = possessed switch
                {
                    bool b => b,
                    JValue j => j.Value<bool>(),
                    _ => false
                };
                if (isPossessed)
                {
                    state = 4;
                }
            }
            if (state >= 3)
            {
                gameObject.GetComponent<BoxCollider2D>().size = new Vector2(0.4f, 1f);
                gameObject.transform.GetChild(0).GetComponent<BoxCollider2D>().enabled=false;
            }
            actionExecutor.SetProgress(obj_name + "state", state);
            if(amIInteracting && original_state != state && !(state==1 && !haveWarned))
            {
                actionExecutor.ForceInteraction(obj_name);
            }
        }
        override public string StartInteraction()
        {
            string interactionName = base.StartInteraction();
            amIInteracting = true;
            return interactionName;
        }
        override public void EndInteraction()
        {
            amIInteracting = false;
            base.EndInteraction();
        }
        override public void variation(List<string> parameters)
        {
            foreach(string parameter in parameters)
            {
                switch (parameter)
                {
                    case "CreateCollider":
                        state=1;
                        gameObject.transform.GetChild(0).GetComponent<BoxCollider2D>().enabled=true;
                        break;
                    case "Persuade":
                        state = 5;
                        break;
                    case "Accepted":
                        // 여자 애니메이션
                        actionExecutor.SetVariation("Map1/Dream_Trigger", new List<string> { "1" });
                        actionExecutor.SetVariation("Map1/Player", new List<string> { "3" });
                        actionExecutor.ShowThought("여자가 왼쪽에 있는 집으로 들어갔다.");
                        state=6;
                        StartCoroutine(WalkingMotionTemp());
                        break;
                    case "alone":
                        state=3;
                        gameObject.GetComponent<BoxCollider2D>().size = new Vector2(0.4f, 1f);
                        gameObject.transform.GetChild(0).GetComponent<BoxCollider2D>().enabled=false;
                        
                        bool clothObtained = false;
                        if(progressManager.TryGet("TrashCanClothObtained", out object result))
                        {
                            if((bool)result) clothObtained = true;
                        }
                        if (clothObtained)
                        {
                            actionExecutor.ShowThought("아까 쓰레기통에서 주운 옷이 이 여자의 딸의 것일지도 모르겠다.");
                        }
                        break;
                    case "Dispersed":
                        FadeSwitch(2, 0, 0, 0f);
                        break;
                    case "haveWarned":
                        haveWarned = true;
                        break;
                }
            }
            base.variation();
        }
        
        private IEnumerator WalkingMotionTemp()
        {
            InteractionObj house = interactionObjectLookup?.FindInteractionObject("Map1/House_WitchMother");
            if (house != null)
                yield return StartCoroutine(MoveSmoothly(house.transform.position, duration:2));
            gameObject.GetComponent<SpriteRenderer>().enabled=false;
            Destroy(gameObject.transform.GetChild(0).gameObject);
        }
        private IEnumerator WalkingMotion()
        {
            actionExecutor.SetPlayerMovement(false);

            var pathHandle =
                Addressables.LoadAssetAsync<GameObject>("Map1_WitchMotherPathPrefab");

            yield return pathHandle;

            if (pathHandle.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError("GuideToCavePathPrefab 로드 실패");
                yield break;
            }

            GameObject pathObj = pathHandle.Result;


            GameObject colliderChild =
                transform.GetChild(0).gameObject;

            colliderChild.SetActive(false);

            foreach (Transform child in pathObj.transform)
            {
                Vector3 targetP = child.localPosition;

                while (Vector3.Distance(transform.position,targetP) > 0.1f)
                {
                    transform.position =
                        Vector3.MoveTowards(
                            transform.position,
                            targetP,
                            walkingSpeed * Time.deltaTime
                        );

                    yield return null;
                }
                transform.position = targetP;
            }
            // Addressables 해제
            Destroy(pathObj);
            Addressables.Release(pathHandle);
            gameObject.SetActive(false);

            actionExecutor.SetPlayerMovement(true);
        }
        void OnTriggerEnter2D(Collider2D col)
        {
            if (state==1 && col.CompareTag("Player"))
            {
                isPlayerInside = true;
                if(!haveWarned)
                {
                    actionExecutor.MoveCamera(transform, 1f);
                    actionExecutor.SetVariation("Map1/Player", new List<string> { "4" });
                    actionExecutor.ForceInteraction("Map1/Player");
                }
                else
                {
                    actionExecutor.ForceInteraction("Map1/WitchMother");
                }
            }
        }
        void OnTriggerExit2D(Collider2D col)
        {
            if (state==1 && col.CompareTag("Player"))
            {
                isPlayerInside = false;
            }
        }
        void FixedUpdate()
        {
            if (state==1 && isPlayerInside)
            {
                if (playerController.isHiding)
                {
                    state=2;
                    actionExecutor.ForceInteraction("Map1/WitchMother");
                    actionExecutor.MoveCamera(transform, 1f);
                }
            }
        }
    

    }
}
