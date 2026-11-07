using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Investigation
{
    /// <summary>Owns Investigation notes, their persistence, and the note UI.</summary>
    public sealed class NoteManager : Utility
    {
        private SaveManager saveManager;
        private Dictionary<string, List<string>> notes = new Dictionary<string, List<string>>();
        private GameObject noteButton;
        private GameObject notePanel;
        private GameObject noteTitlePrefab;
        private GameObject noteContentPrefab;

        public void Initialize(SaveManager save, GameObject button, GameObject panel,
            GameObject titlePrefab, GameObject contentPrefab)
        {
            saveManager = save;
            noteButton = button;
            notePanel = panel;
            noteTitlePrefab = titlePrefab;
            noteContentPrefab = contentPrefab;
            if (saveManager != null)
                saveManager.TryLoadData("notes", out notes);

            if (noteButton == null || !noteButton.TryGetComponent(out Button buttonComponent))
            {
                Debug.LogError("NoteManager requires a note button with a Button component.", this);
                return;
            }
            buttonComponent.onClick.RemoveListener(ViewNotes);
            buttonComponent.onClick.AddListener(ViewNotes);
            if (saveManager.TryGetGeneralData("noteLock", out object locked)) NoteLock((bool)locked);
        }

        public void NoteLock(bool doLock)
        {
            if (noteButton != null) noteButton.SetActive(!doLock);
        }

        public void AddNote(string noteName, List<string> contents)
        {
            if (!notes.TryGetValue(noteName, out List<string> existing))
            {
                existing = new List<string>();
                notes.Add(noteName, existing);
            }
            existing.AddRange(contents);
            StartCoroutine(HighlightNoteButton());
            Save();
        }

        public void RemoveNote(string noteName, string content)
        {
            if (!notes.TryGetValue(noteName, out List<string> contents)) return;
            contents.RemoveAll(note => note == content);
            if (contents.Count == 0) notes.Remove(noteName);
            Save();
        }

        public void ViewNotes()
        {
            if (notePanel == null) return;
            notePanel.SetActive(true);
            Transform content = notePanel.transform.Find("Scroll/Viewport/Content");
            if (content == null) return;
            foreach (Transform child in content) Destroy(child.gameObject);
            foreach (var entry in notes)
            {
                GameObject title = Instantiate(noteTitlePrefab, content);
                title.GetComponent<TMPro.TextMeshProUGUI>().text = entry.Key;
                foreach (string line in entry.Value)
                {
                    GameObject note = Instantiate(noteContentPrefab, content);
                    note.GetComponent<TMPro.TextMeshProUGUI>().text = line;
                }
            }
        }

        public void HideUI()
        {
            if (noteButton != null) noteButton.SetActive(false);
            if (notePanel != null) notePanel.SetActive(false);
        }

        public void Clear()
        {
            notes.Clear();
        }

        private void Save()
        {
            if (saveManager != null) saveManager.SaveData("notes", data: notes);
        }

        private IEnumerator HighlightNoteButton()
        {
            yield return null;
        }
    }
}
