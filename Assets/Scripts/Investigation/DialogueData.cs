using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Investigation
{
    internal sealed class DialogueSet
    {
        public List<Entry> Entries { get; set; }

        internal sealed class Entry
        {
            public string Dialogue { get; set; }
            public List<DialogueCondition> Conditions { get; set; }
        }
    }

    internal sealed class DialogueCondition
    {
        public string Key { get; set; }
        public string Op { get; set; }
        public object Value { get; set; }
        public object Default { get; set; }
    }

    internal sealed class DialogueChoice
    {
        public string Id { get; set; }
        public string Text { get; set; }
        public string Next { get; set; }
        public List<JObject> Effects { get; set; }
        public List<DialogueCondition> Conditions { get; set; }
    }

    internal sealed class DialogueNode
    {
        public string Type { get; set; }
        public string Text { get; set; }
        public string Next { get; set; }
        public List<JObject> Effects { get; set; }
        public List<DialogueChoice> Choices { get; set; }
        public List<DialogueCondition> Conditions { get; set; }
        public string Then { get; set; }
        public string Else { get; set; }
    }

    internal sealed class DialogueData
    {
        public string Title { get; set; }
        [JsonProperty("LD_images")] public List<string> Images { get; set; }
        public string Start { get; set; }
        public Dictionary<string, DialogueNode> Nodes { get; set; }

        public static DialogueData Parse(JObject data)
        {
            var dialogue = data.ToObject<DialogueData>();
            if (data["path"] is JArray path) dialogue.ReadLegacyPath(path);
            dialogue.Validate();
            return dialogue;
        }

        // Old scripts use one button for "continue", even when that button has a title.
        private void ReadLegacyPath(JArray path)
        {
            Start = "0";
            Nodes = new Dictionary<string, DialogueNode> { ["end"] = new DialogueNode { Type = "end" } };
            for (int i = 0; i < path.Count; i++)
            {
                var node = new DialogueNode { Type = "line", Text = (string)path[i]["description"] };
                var buttons = (JArray)path[i]["buttons"];
                for (int j = 0; j < buttons.Count; j++)
                {
                    JToken button = buttons[j];
                    string next = (int)button["next"] == -1 ? "end" : (string)button["next"];
                    var effects = button["effects"]?.ToObject<List<JObject>>();
                    if (buttons.Count == 1)
                    {
                        node.Next = next;
                        node.Effects = effects;
                    }
                    else
                    {
                        node.Choices ??= new List<DialogueChoice>();
                        node.Choices.Add(new DialogueChoice
                        {
                            Id = j.ToString(), Text = (string)button["title"], Next = next, Effects = effects
                        });
                    }
                }
                Nodes.Add(i.ToString(), node);
            }
        }

        private void Validate()
        {
            void RequireNode(string from, string id)
            {
                if (string.IsNullOrWhiteSpace(id) || Nodes == null || !Nodes.ContainsKey(id))
                    throw new InvalidDataException($"Missing dialogue node '{id}' referenced by '{from}'.");
            }

            RequireNode("start", Start);
            foreach (var pair in Nodes)
            {
                string id = pair.Key;
                DialogueNode node = pair.Value;
                switch (node?.Type)
                {
                    case "end": break;
                    case "branch":
                        if (node.Conditions == null || node.Conditions.Count == 0)
                            throw new InvalidDataException($"Branch '{id}' requires conditions.");
                        RequireNode(id, node.Then);
                        RequireNode(id, node.Else);
                        break;
                    case "line":
                        if (node.Text == null) throw new InvalidDataException($"Line '{id}' has no text.");
                        if (node.Choices == null)
                        {
                            RequireNode(id, node.Next);
                            break;
                        }
                        if (node.Next != null || node.Choices.Count == 0)
                            throw new InvalidDataException($"Line '{id}' requires either next or choices.");
                        var ids = new HashSet<string>();
                        foreach (DialogueChoice choice in node.Choices)
                        {
                            if (string.IsNullOrWhiteSpace(choice?.Id) || !ids.Add(choice.Id) || choice.Text == null)
                                throw new InvalidDataException($"Invalid or duplicate choice in line '{id}'.");
                            RequireNode(id, choice.Next);
                        }
                        break;
                    default: throw new InvalidDataException($"Invalid node type at '{id}'.");
                }
            }
        }
    }
}
