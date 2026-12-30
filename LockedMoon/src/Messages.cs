using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace LockedMoon;

/// <summary>The mod's own messages, in the form the game keeps its own.</summary>
static class Messages
{
    static readonly Dictionary<string, MessageData> All = new Dictionary<string, MessageData>();

    public static MessageData Find(string id)
    {
        if (All.Count == 0)
        {
            foreach (var stage in Stages.All) if (stage.Message != null) Make(Stages.MessageId(stage), "MessageSender_Sentinel");
            foreach (var log in Edits.Notes())
                {
                    var message = Make(log.Id, log.Sender == Ruins.Warden ? log.Sender : SenderId(log.Sender));
                    message.yearSent = log.Sender == Ruins.Warden ? "-" : "3041";
                    message.messageType = DataConfig.MessageType.FromWorld;
                    message.displayOnMessagesScreenOnceRead = true;
                }
            foreach (var (outcome, sender, _) in Ending.Texts) Make(Ending.Flag(outcome), sender);
            foreach (var slot in Ending.Slots)
            {
                Hide(Ending.Flag(slot.Number));
                Make(SlotText(slot.Number), slot.For == Outcome.Waking ? SenderId("Wren") : "LockedMoon_Sender_Meridian").messageType = DataConfig.MessageType.FromWorld; // only read where it stands
            }
            foreach (string gone in Story.Retired) Hide(Ruins.NotePrefix + gone);
            Hide(Ending.Beaten);
            foreach (var water in Waters.All) { Hide(Waters.WetFlag(water.Number)); Hide(Waters.DryFlag(water.Number)); }
            foreach (var bridge in Bridges.All) Hide(Bridges.Flag(bridge));
            foreach (var chunk in Chunks.All) Hide(Ending.FallenFlag(chunk.Number));
        }
        void Hide(string flag) => Make(flag, "MessageSender_Sentinel").messageType = Flags.Hidden;
        return All[id];
    }

    public static string SlotText(int number) => "LockedMoon_SlotText_" + number;
    public static string SenderId(string sender) => "LockedMoon_Sender_" + sender.Split(',')[0];

    static MessageData Make(string id, string sender)
    {
        var message = ScriptableObject.CreateInstance<MessageData>();
        message.name = message.stringId = id;
        message.senderStringId = sender;
        message.yearSent = "3058";
        message.messageType = DataConfig.MessageType.FromOuterSpace;
        message.hideFlags = HideFlags.HideAndDontSave;
        return All[id] = message;
    }

    public static void AddTo(Dictionary<int, MessageData> known)
    {
        Find(Stages.MessageId(Stages.All[0]));
        foreach (var message in All.Values) known[message.GetMessageHashCode()] = message;
    }
}
