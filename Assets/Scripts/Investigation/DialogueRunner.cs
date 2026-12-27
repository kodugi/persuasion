using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Investigation
{
    internal sealed class DialogueRunner
    {
        private readonly ProgressManager progress;
        private readonly InvestigationActionExecutor actions;
        private readonly List<DialogueChoice> visibleChoices = new List<DialogueChoice>();
        private DialogueData dialogue;
        private DialogueNode currentLine;
        private string objectId;
        private string dialogueId;
        private int revision;

        public event Action DialogueEnded;

        public DialogueRunner(ProgressManager progress, InvestigationActionExecutor actions)
        {
            this.progress = progress;
            this.actions = actions;
        }

        public void StartDialogue(string target, string script, int state, string dialogueSet)
        {
            objectId = target;
            dialogueId = dialogueSet;
            try
            {
                dialogueId = string.IsNullOrEmpty(dialogueSet)
                    ? $"{script}/Dialogue{state}"
                    : SelectDialogue(dialogueSet);
                dialogue = InvestigationJsonLoader.LoadDialogue(dialogueId);
            }
            catch (Exception error)
            {
                Fail(error.Message);
                return;
            }

            actions.BeginDialogue(dialogue.Title ?? "", dialogue.Images);
            AdvanceTo(dialogue.Start);
        }

        private string SelectDialogue(string setId)
        {
            var entries = InvestigationJsonLoader.LoadDialogueSet(setId).Entries;
            if (entries != null)
                foreach (var entry in entries)
                    if (Matches(entry.Conditions)) return entry.Dialogue;
            throw new InvalidDataException($"No matching dialogue in '{setId}'.");
        }

        private bool Matches(List<DialogueCondition> conditions)
        {
            if (conditions == null) return true;
            foreach (var condition in conditions)
            {
                if (string.IsNullOrWhiteSpace(condition?.Key) || condition.Value == null)
                {
                    Debug.LogWarning($"Invalid condition in '{dialogueId}'.");
                    return false;
                }
                if (!progress.TryGet(condition.Key, out object actual))
                {
                    if (condition.Default == null)
                    {
                        Debug.LogWarning($"Missing progress key '{condition.Key}' in '{dialogueId}'.");
                        return false;
                    }
                    actual = condition.Default;
                }
                if (actual is JValue token) actual = token.Value;
                if (!Compare(actual, condition.Op, condition.Value)) return false;
            }
            return true;
        }

        private static bool Compare(object actual, string op, object expected)
        {
            if ((actual is int || actual is long) && (expected is int || expected is long))
            {
                long a = Convert.ToInt64(actual);
                long b = Convert.ToInt64(expected);
                switch (op)
                {
                    case "==": return a == b;
                    case "!=": return a != b;
                    case ">": return a > b;
                    case ">=": return a >= b;
                    case "<": return a < b;
                    case "<=": return a <= b;
                }
            }
            else if ((actual is bool && expected is bool) || (actual is string && expected is string))
            {
                if (op == "==") return actual.Equals(expected);
                if (op == "!=") return !actual.Equals(expected);
            }
            Debug.LogWarning($"Invalid dialogue comparison: '{actual}' {op} '{expected}'.");
            return false;
        }

        public void AdvanceTo(string id)
        {
            if (dialogue == null) return;
            revision++;
            currentLine = null;
            visibleChoices.Clear();

            // Without input or effects, revisiting a branch cannot change its result.
            for (int i = 0; i < dialogue.Nodes.Count; i++)
            {
                if (id == null || !dialogue.Nodes.TryGetValue(id, out DialogueNode node))
                {
                    Fail($"Missing node '{id}'.");
                    return;
                }
                if (node.Type == "branch")
                {
                    id = Matches(node.Conditions) ? node.Then : node.Else;
                    continue;
                }
                if (node.Type == "end")
                {
                    Finish();
                    return;
                }

                currentLine = node;
                List<(string id, string text)> buttons = null;
                if (node.Choices != null)
                {
                    buttons = new List<(string, string)>();
                    foreach (var choice in node.Choices)
                    {
                        if (!Matches(choice.Conditions)) continue;
                        visibleChoices.Add(choice);
                        buttons.Add((choice.Id, choice.Text));
                    }
                    if (buttons.Count == 0)
                    {
                        Fail($"No available choice at '{id}'.");
                        return;
                    }
                }
                actions.ShowDialogueLine(node.Text, buttons);
                return;
            }
            Fail($"Branch loop at '{id}'.");
        }

        public void OnContinueRequested()
        {
            if (currentLine != null && currentLine.Choices == null)
                Follow(currentLine.Next, currentLine.Effects);
        }

        public void OnChoiceSelected(string id)
        {
            DialogueChoice choice = visibleChoices.Find(option => option.Id == id);
            if (choice != null) Follow(choice.Next, choice.Effects);
        }

        private void Follow(string next, List<JObject> effects)
        {
            int before = revision;
            currentLine = null;
            visibleChoices.Clear();
            if (effects != null)
            {
                foreach (var effect in effects)
                {
                    actions.ExecuteJsonEffect(effect, objectId);
                    // An effect may jump (Cave) or replace the whole interaction.
                    if (revision != before) return;
                }
            }
            AdvanceTo(next);
        }

        private void Fail(string reason)
        {
            Debug.LogError($"Dialogue '{dialogueId}' for '{objectId}': {reason}");
            Finish();
        }

        private void Finish()
        {
            Cancel();
            DialogueEnded?.Invoke();
        }

        public void Cancel()
        {
            revision++;
            dialogue = null;
            currentLine = null;
            visibleChoices.Clear();
        }
    }
}
