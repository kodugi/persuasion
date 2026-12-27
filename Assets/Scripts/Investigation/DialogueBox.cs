using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.ResourceManagement.AsyncOperations;
using System.Linq;
using System;

namespace Investigation
{
    public class DialogueBox : Utility
    {
        public event Action ContinueRequested;
        public event Action<string> ChoiceSelected;
        [SerializeField] private GameObject buttonPrefab;
        private bool hasChoices;
        private bool skipChoiceClick;
        [SerializeField] private GameObject titleObj;
        [SerializeField] private GameObject descriptionObj;
        [SerializeField] private GameObject buttonsObj;
        [SerializeField] private GameObject charactersObj;
        List<AsyncOperationHandle<Sprite>> handles = new List<AsyncOperationHandle<Sprite>>();
        const float TypingInterval = 0.02f;
        Coroutine typeDialogueEntry;
        string dialogueContent = "";
        public void Begin(string title, IReadOnlyList<string> images)
        {
            gameObject.SetActive(true);
            ChangeTitle(title);
            for (int i = 0; i < charactersObj.transform.childCount; i++)
                ChangeImage(images != null && i < images.Count ? images[i] : "", i);
        }

        public void Close()
        {
            StopTyping();
            ClearHandles(handles);
            gameObject.SetActive(false);
        }
        List<string> shortImages = new List<string>{"LD_Player", "LD_Map1_Granny", "LD_Sister"};
        List<string> tallImages = new List<string>{"LD_Map1_Man2"};
        public void ChangeImage(string img_name, int position){
            StartCoroutine(ChangeImageC(img_name,position));
        }
        IEnumerator ChangeImageC(string img_name, int position)
        {
            Transform placeHolder = charactersObj.transform.GetChild(position);
            if (img_name == "")
            {
                placeHolder.GetComponent<Image>().enabled = false;
            }
            else{
                placeHolder.GetComponent<Image>().sprite = null;
                placeHolder.GetComponent<Image>().enabled = false;
                SetSpriteImage<Image>(placeHolder.gameObject, img_name, handles);
                while( placeHolder.GetComponent<Image>().sprite == null) yield return null;
                Vector2 originalPos = placeHolder.GetComponent<RectTransform>().anchoredPosition;
                if (shortImages.Any(prefix => img_name.StartsWith(prefix)))
                {
                    placeHolder.GetComponent<RectTransform>().anchoredPosition = new Vector2(originalPos.x, 50);
                }
                else if (tallImages.Any(prefix => img_name.StartsWith(prefix)))
                {
                    placeHolder.GetComponent<RectTransform>().anchoredPosition = new Vector2(originalPos.x, -30);
                }
                else
                {
                    placeHolder.GetComponent<RectTransform>().anchoredPosition = new Vector2(originalPos.x, 0);
                }
                placeHolder.GetComponent<Image>().enabled = true;
            }
            yield break;
        }
        public void ChangeTitle(string title)
        {
            titleObj.transform.GetChild(0).GetComponent<TMPro.TextMeshProUGUI>().text = title;
            titleObj.SetActive(title!="");
        }
        public void ShakeCharacter(int position, float strength)
        {
            StartCoroutine(ShakeImage(charactersObj.transform.GetChild(position).gameObject, strength:strength));
        }
        IEnumerator ShakeImage(
            GameObject obj,
            float duration = 0.5f,
            float strength = 30f,
            float speed = 30f
        )
        {
            speed = strength;
            RectTransform rect = obj.GetComponent<RectTransform>();
            Vector2 originalPos = rect.anchoredPosition;

            float elapsed = 0f;

            // 실행할 때마다 패턴도 조금씩 달라짐
            float phase1 = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float phase2 = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float x =
                    Mathf.Sin(elapsed * speed + phase1) * 0.7f +
                    Mathf.Sin(elapsed * speed * 1.73f + phase2) * 0.3f;

                rect.anchoredPosition =
                    originalPos + Vector2.right * x * strength;

                yield return null;
            }

            rect.anchoredPosition = originalPos;
        }
        void Update()
        {
            bool mouseDown = Input.GetMouseButtonDown(0);
            if (!mouseDown && !Input.GetKeyDown(KeyCode.Space)) return;

            // Button.onClick fires on release. A press used to finish typing must not also select.
            if (mouseDown) skipChoiceClick = typeDialogueEntry != null;
            if (typeDialogueEntry != null)
            {
                CompleteTyping();
                return;
            }
            if (!hasChoices) ContinueRequested?.Invoke();
        }

        public void ShowLine(string text, IReadOnlyList<(string id, string text)> choices)
        {
            StopTyping();
            skipChoiceClick = false;
            dialogueContent = text;
            var label = descriptionObj.GetComponent<TMPro.TextMeshProUGUI>();
            label.text = "";
            if (!string.IsNullOrEmpty(text))
                typeDialogueEntry = StartCoroutine(TypeDialogueEntry(label, text));

            foreach (Transform child in buttonsObj.transform)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            hasChoices = choices != null;
            if (!hasChoices) return;
            for (int i = 0; i < choices.Count; i++)
            {
                var choice = choices[i];
                GameObject button = Instantiate(buttonPrefab, buttonsObj.transform);
                button.transform.GetChild(0).GetComponent<TMPro.TextMeshProUGUI>().text = choice.text;
                button.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 55 * (choices.Count - 1 - i) + 30);
                button.GetComponent<Button>().onClick.AddListener(() => HandleButtonChoice(choice.id));
            }
        }

        private void HandleButtonChoice(string id)
        {
            if (typeDialogueEntry != null)
            {
                CompleteTyping();
                return;
            }
            if (skipChoiceClick && Input.GetMouseButtonUp(0)) return;
            ChoiceSelected?.Invoke(id);
        }

        IEnumerator TypeDialogueEntry(TMPro.TextMeshProUGUI descriptionText, string content)
        {
            foreach (char character in content)
            {
                descriptionText.text += character;
                yield return new WaitForSeconds(TypingInterval);
            }

            typeDialogueEntry = null;
        }

        void CompleteTyping()
        {
            StopTyping();
            descriptionObj.GetComponent<TMPro.TextMeshProUGUI>().text = dialogueContent;
        }

        void StopTyping()
        {
            if (typeDialogueEntry == null)
            {
                return;
            }

            StopCoroutine(typeDialogueEntry);
            typeDialogueEntry = null;
        }

        void OnDestroy()
        {
            StopTyping();
            ClearHandles(handles);
        }
    }   
}
