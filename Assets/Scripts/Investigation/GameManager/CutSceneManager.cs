using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Unity.Cinemachine;

namespace Investigation
{
    public class CutSceneManager : Utility
    {
        private GameObject screenHider;
        private GameObject screenReddener;
        private GameObject peopleStaringPrefab;
        private GameObject timerObj;
        private ProgressManager progressManager;
        private InvestigationActionExecutor actions;
        private InteractionCTRL interactions;
        private CinemachineImpulseSource impulseSource;
        public bool IsMovingMap { get; private set; }
        private bool screenHiderFading;

        public void Configure(GameObject hider, GameObject reddener, GameObject peoplePrefab, GameObject timer,
            ProgressManager progress, InvestigationActionExecutor executor,
            InteractionCTRL interactionCTRL, CinemachineImpulseSource impulse)
        {
            screenHider = hider;
            screenReddener = reddener;
            peopleStaringPrefab = peoplePrefab;
            timerObj = timer;
            progressManager = progress;
            actions = executor;
            interactions = interactionCTRL;
            impulseSource = impulse;
        }
        GameObject _staringPeople = null;
        GameObject staringPeople{
            get{
                if(_staringPeople == null)
                {
                    Obj_Staring_People people = FindFirstObjectByType<Obj_Staring_People>();
                    if (people != null) _staringPeople = people.gameObject;
                }
                return _staringPeople;
            }
            set
            {
                _staringPeople = value;
            }
        }
        AsyncOperationHandle<GameObject> staringPeopleHandle;

        public void CutScene(string title)
        {
            StartCoroutine(CutSceneProgress(title));
        }
        private IEnumerator CutSceneProgress(string title)
        {
            switch (title)
            {
                case "PeopleRunningAfterReceivingPen":
                    GameObject runningPeople = staringPeople;
                    if (runningPeople != null)
                    {
                        runningPeople.GetComponent<Obj_Staring_People>().StartRunning();
                        yield return new WaitForSeconds(10f);
                        // The people can finish walking and destroy their root before the timeout.
                        if (runningPeople != null) Destroy(runningPeople);
                    }
                    if(staringPeopleHandle.IsValid()) Addressables.Release(staringPeopleHandle);
                    break;


                case "PeopleStaringAfterReceivingPen":
                    bool penPossessed = false;
                    if (progressManager.TryGet("penPossessed", out object result0))
                    {
                        penPossessed = Convert.ToBoolean(result0);
                    }
                    bool notePossessed = false;
                    if (progressManager.TryGet("notePossessed", out object result1))
                    {
                        notePossessed = Convert.ToBoolean(result1);
                    }
                    if(penPossessed && notePossessed)
                    {
                        // The objective must not depend on the Addressables load below.
                        // In a build that load can fail or complete later, which previously
                        // left this note in the saved note list indefinitely.
                        actions.RemoveNote("목표", "그림 그릴 수 있는 것을 찾아보자.");
                        actions.RemoveNote("목표", "아무 집 문이나 두드려 보자.");
                        actions.SetVariation("Map1/House_Gathering", new List<string> { "Gathered" });
                        actions.SetVariation("Map1/Player", new List<string> { "2" });
                        actions.SetVariation("Map1/Road_Running_Trigger", new List<string> { "1" });
                        if (peopleStaringPrefab != null)
                        {
                            staringPeople = Instantiate(peopleStaringPrefab);
                            staringPeople.GetComponent<Obj_Staring_People>().player = actions.GetPlayerObject();
                            staringPeople.GetComponent<Obj_Staring_People>().actions = actions;
                            staringPeople.GetComponent<Obj_Staring_People>().house_gather = interactions.FindInteractableObj("Map1/House_Gathering").gameObject;
                        }
                        else
                        {
                            // Fallback for scenes that have not assigned the direct reference yet.
                            staringPeopleHandle = Addressables.LoadAssetAsync<GameObject>("PeopleStaring");
                            yield return staringPeopleHandle;
                            if (staringPeopleHandle.Status == AsyncOperationStatus.Succeeded)
                            {
                                GameObject obj = staringPeopleHandle.Result;
                                staringPeople = Instantiate(obj);
                                staringPeople.GetComponent<Obj_Staring_People>().player = actions.GetPlayerObject();
                                staringPeople.GetComponent<Obj_Staring_People>().actions = actions;
                                staringPeople.GetComponent<Obj_Staring_People>().house_gather = interactions.FindInteractableObj("Map1/House_Gathering").gameObject;
                            }
                            else
                            {
                                Debug.LogError($"Couldn't load PeopleStaring: {staringPeopleHandle.OperationException}");
                            }
                        }
                    }
                    else
                    {
                        print("note/pen not yet possessed");
                    }
                    break;


                case "IntoDream":
                    print("잠에 들었다.");
                    actions.SetPlayerMovement(false);
                    actions.SetPlayerActive(false);
                    actions.SetPlayerPosition(interactions.FindInteractableObj("Map1/House_WitchMother").position);
                    yield return FadeScreen(true);
                    actions.FadeObjectImages("Map1/House_WitchMother", 0, 1, 0, 0);
                    actions.SetObjectSpriteVisible("Map1/BlackCover", true);
                    actions.SetObjectSortingOrder("Map1/BlackCover", 200);
                    actions.SetObjectSortingOrder("Map1/House_WitchMother", 300);
                    actions.SetPlayerSortingOrder(400);
                    yield return FadeScreen(false);
                    actions.ForceInteraction("Map1/Player");
                    break;


                case "LoadDreamScene":
                    //yield return FadeScreen(true);
                    actions.LoadInvestigationMap("Map_Dream");
                    yield return null;
                    break;

                    
                case "GuideLeavesHouse":
                    int hidingTime = 10;
                    actions.ShowThought(hidingTime.ToString()+"초 안에 숨어야 한다!");
                    float timePassed = 0f;
                    timerObj.SetActive(true);
                    while (timePassed < hidingTime)
                    {
                        timePassed += Time.deltaTime;
                        timerObj.transform.GetChild(0).GetChild(0).GetComponent<TMPro.TextMeshProUGUI>().text = (hidingTime - timePassed).ToString("F2");
                        yield return null;
                    }
                    timerObj.SetActive(false);
                    if (!actions.IsPlayerHiding())
                    {
                        // 들키는 연출
                        actions.GameOver("엿듣고 있던 것을 들켜버렸다.");
                        break;
                    }
                    actions.SetVariation("Map1/GuideToCave", new List<string> { "walk" });
                    break;

                    
                case "ObservePeopleOnRoad":
                    int movingTime = 5;
                    float timePassed_o = 0f;
                    while (timePassed_o < movingTime)
                    {
                        timePassed_o += Time.deltaTime;
                        yield return null;
                    }
                    actions.SetVariation("Map1/Player", new List<string> { "7" });
                    actions.ForceInteraction("Map1/Player");
                    break;

                case "Teleport_After_Cave_Interaction":
                    actions.SetPlayerMovement(false);
                    yield return FadeScreen(true);
                    actions.SetPlayerPosition(new Vector3(-1, 11.8f, actions.GetPlayerPosition().z));
                    actions.SetCurrentMapPart("MainRoad");
                    yield return new WaitForSeconds(1f);
                    yield return FadeScreen(false);
                    //playerCTRL.CanPlayerMove(true);
                    actions.SetVariation("Map1/Player", new List<string> { "5" });
                    actions.ForceInteraction("Map1/Player");
                    break;
                
                case "screenRed":
                    yield return FadeScreen(true, duration:0.5f, obj:screenReddener, highOpacity:0.3f);
                    yield return FadeScreen(false, duration:0.5f, obj:screenReddener, highOpacity:0.3f);
                    break;
                
                case "Map1_Cave_Hide":
                    Vector3 caveHidingPos = new Vector3(41.7f, -1.7f, 0);
                    yield return actions.MovePlayerTo(caveHidingPos);
                    break;
                case "Map1_Cave_GrannyShowup":
                    Vector3 caveGrannyFinalPos = new Vector3(44f, -1.6f, 0);
                    
                    var caveGrannyPrefabHandle =
                        Addressables.LoadAssetAsync<GameObject>("CaveGrannyPrefab");
                    yield return caveGrannyPrefabHandle;
                    if (caveGrannyPrefabHandle.Status != AsyncOperationStatus.Succeeded)
                    {
                        Debug.LogError("caveGrannyPrefab 로드 실패");
                        Addressables.Release(caveGrannyPrefabHandle);
                        yield break;
                    }
                    GameObject caveGrannyPrefab = caveGrannyPrefabHandle.Result;

                    GameObject grannySD = Instantiate(caveGrannyPrefab,interactions.FindInteractableObj("Map1/Cave").position, Quaternion.identity);
                    grannySD.GetComponent<Animator>().SetBool("isWalking", true);
                    yield return StartCoroutine(MoveSmoothly(caveGrannyFinalPos, obj:grannySD, duration:4));
                    grannySD.GetComponent<Animator>().SetBool("isWalking", false);
                    yield return new WaitForSeconds(2);

                    break;
                case "Map1_Cave_ShowUp":
                    Vector3 caveShowupPos = new Vector3(43.2f, -3f, 0);
                    yield return actions.MovePlayerTo(caveShowupPos);
                    break;


                case "cameraShake":
                    if (impulseSource != null) impulseSource.GenerateImpulse(1f);
                    break;
            }
        }
        public void MoveMap(Vector3 destination, string destinationMapPartID, bool restoreMovement)
        {
            if (IsMovingMap) return;
            if (screenHider == null)
            {
                Debug.LogWarning("MoveMap requires a screen hider.", this);
                return;
            }
            IsMovingMap = true;
            StartCoroutine(MoveMapCoroutine(destination, destinationMapPartID, restoreMovement));
        }

        private IEnumerator MoveMapCoroutine(Vector3 destination, string destinationMapPartID, bool restoreMovement)
        {
            actions.SetPlayerMovement(false);
            try
            {
                yield return actions.FadeScreen(true);
                actions.SetPlayerPosition(destination);
                actions.SetCurrentMapPart(destinationMapPartID);
                yield return actions.FadeScreen(false);
            }
            finally
            {
                actions.SetPlayerMovement(restoreMovement);
                IsMovingMap = false;
            }
        }

        public Coroutine FadeScreen(bool fadeIn, float delay=0f, float duration=1f, GameObject obj=null, float lowOpacity = 0f, float highOpacity = 1f)
        {
            return StartCoroutine(FadeScreenCoroutine(fadeIn, delay, duration, obj, lowOpacity, highOpacity));
        }
        IEnumerator FadeScreenCoroutine(bool fadeIn, float delay, float duration, GameObject obj, float lowOpacity, float highOpacity)
        {
            if (obj == null) obj = screenHider;
            bool usesScreenHider = obj == screenHider;
            if (usesScreenHider)
            {
                // A gate can be entered while ChiefManager is still revealing the scene.
                // Cancelling that fade would leave its waiting coroutine suspended.
                while (screenHiderFading) yield return null;
                screenHiderFading = true;
            }
            try
            {
                if (!fadeIn && !obj.activeSelf) yield break;
                obj.SetActive(true);
                yield return FadeObject(obj, fadeIn, delay, duration, false, lowOpacity, highOpacity);
                if (!fadeIn) obj.SetActive(false);
            }
            finally
            {
                if (usesScreenHider) screenHiderFading = false;
            }
        }
    }
}
