using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using Investigation;
using System;
using UnityEngine.SceneManagement;

public partial class ChiefManager : MonoBehaviour
{
    public const string IntroBGMId = "Intro";
    public const string MainBGMId = "Map1_Main";
    public const string DreamBGMId = "Dream_Main";
    public const string JumpScareSoundId = "JumpScare";
    public const string GameOverSoundId = "GameOver";
    public const string LaughterSoundId = "Laughter";
    public const string SoulPlaceSoundId = "SoulPlace";
    public const string EyeSoundId = "Eye";
    public const string BigEyeSoundId = "BigEye";
    public const string GlitchSoundId = "Glitch";

    [SerializeField] private string initialMapId;
    public static ChiefManager Instance { get; private set; }
    public AudioManager Audio => EnsureAudioManager();
    [SerializeField] GameObject gameOverPanel;
    [SerializeField] AudioClip persuasionEnteringSound;
    [SerializeField] AudioClip introBGM;
    [SerializeField] AudioClip map1_MainBGM;
    [SerializeField] AudioClip dream_MainBGM;
    [SerializeField] AudioClip guardBGM;
    [Header("Persuasion Sound Effects")]
    [SerializeField] AudioClip jumpScareSound;
    [SerializeField] AudioClip gameOverSound;
    [SerializeField] AudioClip[] laughterSounds = new AudioClip[3];
    [SerializeField] AudioClip soulPlaceSound;
    [SerializeField] AudioClip eyeSound;
    [SerializeField] AudioClip bigEyeSound;
    [SerializeField] AudioClip glitchSound;
    [SerializeField, Range(0f, 1f)] float soundEffectVolume = 0.75f;
    [SerializeField, Range(0f, 1f)] float jumpScareVolume = 1f;
    [SerializeField, Min(0f)] float jumpScareDuration = 3f;
    AudioManager audioManager;
    bool audioManagerInitialized;
    bool isReturningToStartScene;
    SaveManager saveManager;
    InvestigationActionExecutor actionExecutor;
    bool investigationActionsReady;
    public string currScene="";
    public string inv_Scene_ID="";
    public string per_Scene_ID="";
    string return_Inv_Scene_ID="";
    private Vector3? invSceneLastPos=null;
    private string autoInteractOnReturntoInv=null;
    public bool HasPendingAutoInteractionOnReturn => !string.IsNullOrEmpty(autoInteractOnReturntoInv);
    public List<string> sceneNames = new List<string>{"Start", "GamePlayScene", "Investigation", "GamePlayScene"};
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        EnsureAudioManager();

        saveManager = GetComponent<SaveManager>();
        //currScene = "Start";
        //temporary
        currScene = "Investigation";
    }
    private AudioManager EnsureAudioManager()
    {
        if (audioManager == null) audioManager = GetComponent<AudioManager>();
        if (audioManager == null) audioManager = gameObject.AddComponent<AudioManager>();
        if (!audioManagerInitialized)
        {
            audioManager.Initialize(
                GetComponent<AudioSource>(), transform.GetChild(0).GetComponent<AudioSource>(),
                introBGM, map1_MainBGM, dream_MainBGM, guardBGM, jumpScareSound, gameOverSound,
                laughterSounds, soulPlaceSound, eyeSound, bigEyeSound, glitchSound,
                soundEffectVolume, jumpScareVolume, jumpScareDuration);
            audioManagerInitialized = true;
        }
        return audioManager;
    }
    void Start()
    {
        switch (currScene)
        {
            case "Start":
                Destroy(gameObject);
                break;
            case "Investigation":
                GameStartFromMainScene();
                break;
        }
    }
    public void GameStartFromMainScene()
    {
        Debug.LogWarning("UniconTempCodeisRemaining");
        if (onlyPuzzles)
        {
            StartInvestigation("Map_Unicon_Temp");
            return;
        }

        if(saveManager.TryGetGeneralData("FinalMap", out object result))
        {
            StartInvestigation((string)result);
        }
        else {
            StartInvestigation(initialMapId);
        }
    }
    void FixedUpdate()
    {
        TempSkipCheckerOnUpdate();
    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Slash)) ReturnToStartScene();
    }
    private void OnApplicationQuit()
    {
        if (currScene != "Investigation" || SaveManager.IsQuittingAndResetting ||
            !investigationActionsReady || actionExecutor == null) return;
        actionExecutor.SavePosition("Player", actionExecutor.GetPlayerPosition());
    }
    void LoadScene(object id)
    {
        print("LoadScene: "+id);
        investigationActionsReady = false;
        if (id is string sceneName)
        {
            currScene = sceneName;
            SceneManager.LoadScene(sceneNames.IndexOf(sceneName));
        }
        else if (id is int sceneIndex)
        {
            /*
            //temp
            if(sceneIndex == 2) currScene = "Investigation";
            else currScene = "Persuasion";*/
            currScene = sceneNames[sceneIndex];
            SceneManager.LoadScene(sceneIndex);
        }
        else
        {
            throw new ArgumentException("id must be either string or int.");
        }
        //print(currScene);
    }
    void LoadingMotion()
    {
        
    }
    IEnumerator ExitSceneCoroutine()
    {
        string sourceInvestigationId = inv_Scene_ID;

        switch (currScene)
        {
            case "Investigation":
                // The bootstrap scene has no loaded map and cannot supply a return position.
                if (string.IsNullOrEmpty(sourceInvestigationId)) break;
                if (investigationActionsReady && actionExecutor != null)
                {
                    yield return actionExecutor.FadeScreen(true);
                    actionExecutor.DisableInventoryInput();
                }
                if (investigationActionsReady && actionExecutor != null)
                {
                    actionExecutor.DisablePlayerInput();
                    invSceneLastPos = actionExecutor.GetPlayerPosition();

                    if (!string.IsNullOrEmpty(sourceInvestigationId))
                    {
                        actionExecutor.SavePosition("Player", (Vector3)invSceneLastPos);
                    }
                }
                else Debug.LogWarning("Investigation action owners were not initialized.");
                
                break;
        }
        yield break;
    }
    public void StartInvestigation(string id = "", bool preservePlayerPosition = true)
    {
        print("LoadingInvestigationScene");
        LoadingMotion();
        StartCoroutine(StartInvestigationScene(id, preservePlayerPosition));
    }
    public void ChangeInvestigationMap(string id)
    {
        StartCoroutine(ChangeInvestigationMapAfterDialogue(id));
    }
    IEnumerator ChangeInvestigationMapAfterDialogue(string id)
    {
        // Let the current dialogue finish its button callbacks before reloading the scene.
        yield return null;
        Debug.Log("[ChiefManager] Changing investigation map to: " + id);
        StartInvestigation(id, false);
    }
    IEnumerator StartInvestigationScene(string id="", bool preservePlayerPosition = true)
    {
        //print("1:"+autoInteractOnReturntoInv);
        yield return StartCoroutine(ExitSceneCoroutine());
        if (!preservePlayerPosition) invSceneLastPos = null;
        if(id=="") id= return_Inv_Scene_ID;
        //temp
        if(id=="") id = "Map1";
        return_Inv_Scene_ID="";
        per_Scene_ID = "";
        inv_Scene_ID = id;

        //temp
        Debug.LogWarning("UniconTempCodeisRemaining");
        if(onlyPuzzles) LoadScene(3);
        else LoadScene(2);

        //print("3:"+autoInteractOnReturntoInv);
        yield return null;
        actionExecutor?.ResetAudioAfterGameOver(false);
        yield return new WaitUntil(() => investigationActionsReady && actionExecutor != null);
        actionExecutor.FadeScreen(false);

        yield return new WaitUntil(() => FindFirstObjectByType<InteractionObj>() != null);

        yield return new WaitUntil(() => FindFirstObjectByType<InteractionCTRL>() != null);
        yield return null;
        //print("6:"+autoInteractOnReturntoInv);

        if(invSceneLastPos != null) {
            //print(invSceneLastPos);
            actionExecutor.SetPlayerPosition((Vector3)invSceneLastPos);
        }
        //print("7:"+autoInteractOnReturntoInv);
        if (!string.IsNullOrEmpty(autoInteractOnReturntoInv))
        {
            actionExecutor.ForceInteraction(autoInteractOnReturntoInv);
        }


        switch(id){
            case "Map1_Intro":
                PlayBGM("Intro");
                break;
            case "Map1":
                if(invSceneLastPos != null) PlayBGM("Map1_Main");
                break;
            case "Map_Dream":
            case "Dream":
                PlayBGM("Dream_Main");
                break;
        }
        invSceneLastPos = null;
        autoInteractOnReturntoInv = null;
    }
    public void StartPersuasion(string id, string autoInteractionOnReturn, string returnInvestigationScene = null)
    {
        autoInteractOnReturntoInv = autoInteractionOnReturn;
        LoadingMotion();
        StartCoroutine(StartPersuasionScene(id, returnInvestigationScene));
    }
    IEnumerator StartPersuasionScene(string id, string returnInvestigationScene)
    {
        string sourceInvestigationId = inv_Scene_ID;
        yield return StartCoroutine(ExitSceneCoroutine());
        return_Inv_Scene_ID = string.IsNullOrEmpty(returnInvestigationScene)
            ? sourceInvestigationId
            : returnInvestigationScene;

        // A persuasion scene may return to a different investigation map.
        // Only carry the last position back when returning to the same map;
        // otherwise the destination's saved position (or JSON default) must win.
        if (!string.Equals(
                sourceInvestigationId,
                return_Inv_Scene_ID,
                StringComparison.Ordinal))
        {
            invSceneLastPos = null;
        }

        inv_Scene_ID = "";
        per_Scene_ID = id;
        actionExecutor?.PlayBGM(IsDreamPersuasion(id) ? DreamBGMId : MainBGMId);
        actionExecutor?.PlaySound(persuasionEnteringSound);

        //temp
        Debug.LogWarning("UniconTempCodeisRemaining");
        currPuzzle++;
        LoadScene(1);
        //yield return new WaitUntil(() => FindFirstObjectByType<something>() != null);
        

        yield return null;
    }
    public void Inv_GameOver(string reason)
    {
        print("Game Over");
        LoadingMotion();
        StartCoroutine(Inv_GameOverScene(reason));
    }
    IEnumerator Inv_GameOverScene(string reason)
    {
        actionExecutor?.SetPlayerActive(false);
        GameObject _gameOverPanel = Instantiate(gameOverPanel, GameObject.Find("Canvas").transform);
        _gameOverPanel.transform.GetChild(1).GetComponent<TMPro.TextMeshProUGUI>().text = reason;
        _gameOverPanel.transform.Find("ReplayButton").GetComponent<Button>().onClick.AddListener(()=>RestartGame());
        _gameOverPanel.SetActive(true);
        print(_gameOverPanel);
        yield return null;
    }
    public void RestartGame()
    {
        print("시간 내에 숨지 못해서 죽은 경우");
        actionExecutor?.SetProgress("Map1/Cavestate", 0);
        actionExecutor?.SetProgress("Map1/House_Gatheringstate", 3);
        actionExecutor?.SetPlayerPosition(new Vector3(-1.68f,22.12f));
        actionExecutor?.SetCurrentMapPart("Fire");
        autoInteractOnReturntoInv="Map1/House_Gathering";

        //currScene = "Start";
        //ResetAudioAfterGameOver(false);
        //SceneManager.LoadScene(0);
        //Destroy(gameObject);
        StartInvestigation("Map1");
    }

    public void ReturnToStartScene()
    {
        if (isReturningToStartScene)
        {
            return;
        }

        isReturningToStartScene = true;
        StartCoroutine(ReturnToStartSceneCoroutine());
    }

    IEnumerator ReturnToStartSceneCoroutine()
    {
        yield return StartCoroutine(ExitSceneCoroutine());

        // This object also owns the persistent SaveManager and audio sources. Remove it
        // before showing the start screen so a later game starts with fresh managers.
        actionExecutor?.ResetAudioAfterGameOver(false);
        actionExecutor?.StopBGM();
        currScene = "Start";

        Destroy(gameObject);
        SceneManager.LoadScene("StartScene");
    }

    public void SetActionExecutor(InvestigationActionExecutor executor)
    {
        actionExecutor = executor;
        investigationActionsReady = executor != null;
    }
    public void PlayBGM(string id, float maximumDuration = -1f) => actionExecutor?.PlayBGM(id, maximumDuration);
    public void ResetAudioAfterGameOver(bool resumeBGM = true) => actionExecutor?.ResetAudioAfterGameOver(resumeBGM);

    private static bool IsDreamPersuasion(string persuasionId)
    {
        return !string.IsNullOrEmpty(persuasionId) &&
               (persuasionId.StartsWith("Map_Dream", StringComparison.Ordinal) ||
                persuasionId.StartsWith("Dream", StringComparison.Ordinal));
    }



}
