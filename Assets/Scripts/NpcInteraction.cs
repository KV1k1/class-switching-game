using System;
using UnityEngine;

public sealed class NpcInteraction : MonoBehaviour
{
    public const float ModelHeight = 3f;
    const float InteractionRange = 3.5f;

    Transform player;
    Func<string> getPrompt;
    Action interact;
    string shownPrompt;

    public static void Configure(Transform npc, Transform player, string displayName, float groundHeight,
        Func<string> getPrompt, Action interact)
    {
        NpcInteraction interaction = npc.GetComponent<NpcInteraction>();
        if (interaction == null)
        {
            interaction = npc.gameObject.AddComponent<NpcInteraction>();
            float labelHeight = groundHeight + ModelHeight + 0.35f - npc.position.y;
            GameUI.Instance?.ShowNameplate(npc, displayName, labelHeight);
        }

        interaction.ClearPrompt();
        interaction.player = player;
        interaction.getPrompt = getPrompt;
        interaction.interact = interact;
    }

    public static string SpeakPrompt(string displayName) => "Press E to speak with " + displayName;

    void Update()
    {
        if (player == null || GameUI.Instance == null || Time.timeScale <= 0f) return;

        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        string prompt = offset.sqrMagnitude <= InteractionRange * InteractionRange ? getPrompt?.Invoke() : null;
        if (string.IsNullOrEmpty(prompt))
        {
            ClearPrompt();
            return;
        }

        shownPrompt = prompt;
        GameUI.Instance.SetPickupPrompt(prompt);
        if (Input.GetKeyDown(KeyCode.E) && interact != null)
        {
            ClearPrompt();
            CombatAudio.Play(CombatCue.NpcTalk, transform.position, 0.60f, 0.45f, priority: 70);
            interact();
        }
    }

    void OnDisable() => ClearPrompt();

    void ClearPrompt()
    {
        if (shownPrompt != null) GameUI.Instance?.ClearPickupPrompt(shownPrompt);
        shownPrompt = null;
    }
}
