using UnityEngine;
using System.Collections;
using Unity.Cinemachine;

namespace Investigation
{
    public class GameManager : Utility
    {
        private SaveManager saveManager;
        private ChiefManager chiefManager;
        private InteractionCTRL interactManager;
        private PlayerCTRL playerCTRL;
        private ProgressManager progressManager;
        private InvestigationActionExecutor actionExecutor;
        private InventoryManager inventoryManager;
        private NoteManager noteManager;
        private CutSceneManager cutSceneManager;
        private MapBuilder mapBuilder;
        public InvestigationActionExecutor Actions => actionExecutor;
        [SerializeField] private string standaloneMapId = "Map1";
        [SerializeField] private GameObject interactablePrefab;
        [SerializeField] private GameObject backgroundPrefab;
        [SerializeField] private GameObject timerObj;
        [SerializeField] private GameObject screenHider;
        [SerializeField] private GameObject screenReddener;
        [SerializeField] private GameObject peopleStaringPrefab;
        [SerializeField] private GameObject inventoryPanel;
        [SerializeField] private GameObject inventoryItemPrefab;
        [SerializeField] private GameObject inventoryItemFloatingPrefab;
        [SerializeField] private GameObject noteButton;
        [SerializeField] private GameObject notePanel;
        [SerializeField] private GameObject noteTitlePrefab;
        [SerializeField] private GameObject noteContentPrefab;
        [SerializeField] private Canvas canvas;
        [SerializeField] CinemachineCamera cam;
        GameObject lastCameraMovementTarget=null;
        void Awake()
        {
            saveManager = GameObject.FindFirstObjectByType<SaveManager>();
            chiefManager = GameObject.FindFirstObjectByType<ChiefManager>();
            interactManager = GameObject.FindFirstObjectByType<InteractionCTRL>();
            playerCTRL = GameObject.FindFirstObjectByType<PlayerCTRL>();
            if (interactManager != null) interactManager.SetPlayerController(playerCTRL);
            progressManager = new ProgressManager(saveManager,
                value => saveManager == null ? value : saveManager.NormalizeValue(value));
            inventoryManager = gameObject.AddComponent<InventoryManager>();
            noteManager = gameObject.AddComponent<NoteManager>();
            cutSceneManager = gameObject.AddComponent<CutSceneManager>();
            actionExecutor = new InvestigationActionExecutor(progressManager, interactManager, playerCTRL, this,
                chiefManager, noteManager, inventoryManager, saveManager, cutSceneManager,
                chiefManager == null ? null : chiefManager.Audio);
            if (chiefManager != null) chiefManager.SetActionExecutor(actionExecutor);
            if (saveManager != null) saveManager.SetActionExecutor(actionExecutor);
            if (interactManager != null)
            {
                interactManager.SetActionExecutor(actionExecutor);
                interactManager.InitializeDialogueBox();
            }
            if (playerCTRL != null) playerCTRL.SetActionExecutor(actionExecutor);
            inventoryManager.Configure(saveManager, actionExecutor, canvas,
                inventoryPanel, inventoryItemPrefab, inventoryItemFloatingPrefab);
            cutSceneManager.Configure(screenHider, screenReddener, peopleStaringPrefab, timerObj,
                progressManager, actionExecutor, interactManager,
                GetComponent<CinemachineImpulseSource>());
            mapBuilder = gameObject.AddComponent<MapBuilder>();
            mapBuilder.Configure(interactablePrefab, backgroundPrefab, progressManager, actionExecutor,
                interactManager, playerCTRL, chiefManager);

        }
        private IEnumerator Start()
        {
            noteManager.Initialize(saveManager, noteButton, notePanel, noteTitlePrefab, noteContentPrefab);
            inventoryManager.Initialize();

            while (chiefManager != null && string.IsNullOrWhiteSpace(chiefManager.inv_Scene_ID))
                yield return null;

            string mapId = getID();
            if (string.IsNullOrWhiteSpace(mapId))
            {
                Debug.LogError("GameManager has no Investigation map ID configured.", this);
                yield break;
            }

            saveManager?.SetProgressMapId(mapId);
            progressManager.Load();
            InvestigationCameraBounds cameraBounds = null;
            if (cam != null && !cam.TryGetComponent(out cameraBounds))
                cameraBounds = cam.gameObject.AddComponent<InvestigationCameraBounds>();
            yield return mapBuilder.InitializeMap(mapId, cameraBounds);
        }
        public string getID()
        {
            return chiefManager != null && !string.IsNullOrWhiteSpace(chiefManager.inv_Scene_ID)
                ? chiefManager.inv_Scene_ID
                : standaloneMapId;
        }
        public void ChangeCamera(Transform target, float duration=1f)
        {
            StartCoroutine(MoveCameraTarget(target, duration));
        }
        IEnumerator MoveCameraTarget(Transform target, float duration)
        {
            lastCameraMovementTarget = target.gameObject;
            GameObject cameraTarget = new GameObject();
            Vector3 start = cam.Target.TrackingTarget.position;
            Vector3 end = target.position;

            cameraTarget.transform.position = start;
            cam.Target.TrackingTarget = cameraTarget.transform;

            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(elapsed / duration);

                // 시작/끝 부분을 부드럽게
                t = Mathf.SmoothStep(0f, 1f, t);
                end = target.position;
                cameraTarget.transform.position =
                    Vector3.Lerp(start, end, t);

                yield return null;
            }

            cameraTarget.transform.position = end;
            if(lastCameraMovementTarget == target.gameObject) {
                cam.Target.TrackingTarget = target;
                lastCameraMovementTarget = null;
            }
        }
    }
}
