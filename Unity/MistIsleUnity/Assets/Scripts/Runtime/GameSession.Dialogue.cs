using System;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class GameSession
    {
        private StoryLine[] dialoguePages = Array.Empty<StoryLine>();
        private Action<int> dialoguePageShown;
        private int dialogueIndex;
        private float nextDialogueInputAt;
        private OpeningDirector opening;
        public string DialogueSpeakerId { get; private set; } = "narrator";
        public int DialoguePageIndex => dialogueIndex;
        public int DialoguePageCount => Mathf.Max(1, dialoguePages.Length);
        public string HighlightStarterId { get; private set; }
        public string TutorialHint => opening == null ? "" : opening.Hint;
        public OpeningStage OpeningPhase => (OpeningStage)Progress.openingStage;
        public Transform PlayerTransform => motor == null ? null : motor.transform;
        public bool IsGuardianIntroduction { get; private set; }
        internal bool HideWorldHud => IsGuardianIntroduction || finishDesignReveal != null;

        public void SayPages(StoryLine[] pages, Action afterward = null, Action<int> onPage = null)
            => BeginDialoguePages(pages, afterward, onPage, null);

        private void BeginDialoguePages(StoryLine[] pages, Action afterward, Action<int> onPage, SpriteRenderer guardian)
        {
            EndGuardianIntroduction();
            dialoguePages = pages ?? Array.Empty<StoryLine>();
            dialogueIndex = 0;
            afterDialogue = afterward;
            dialoguePageShown = onPage;
            if (dialoguePages.Length == 0) { FinishDialogue(); return; }
            if (guardian != null && guardian.enabled && guardian.gameObject.activeInHierarchy && follow != null)
            {
                IsGuardianIntroduction = true;
                follow.FrameGuardian(guardian, motor.GetComponentInChildren<SpriteRenderer>());
            }
            PresentDialoguePage();
            SetPanel(GamePanel.Dialogue);
        }

        private void EndGuardianIntroduction()
        {
            if (!IsGuardianIntroduction) return;
            IsGuardianIntroduction = false;
            afterDialogue = null;
            dialoguePageShown = null;
            follow?.ClearFocus();
        }

        private void PresentDialoguePage()
        {
            var line = dialoguePages[dialogueIndex];
            DialogueSpeakerId = line.speakerId;
            DialogueTitle = line.speakerId == "shiguang" ? "拾光" : line.speakerId == "watcher" ? "Watcher" : line.speakerId == "traveler" ? "旅人" : "";
            DialogueText = line.text;
            nextDialogueInputAt = Time.unscaledTime + .16f;
            if (!IsGuardianIntroduction) opening?.FocusSpeaker(line.speakerId);
            dialoguePageShown?.Invoke(dialogueIndex);
        }
        public void AdvanceDialogue()
        {
            if (Panel != GamePanel.Dialogue || Time.unscaledTime < nextDialogueInputAt) return;
            if (++dialogueIndex < dialoguePages.Length) PresentDialoguePage();
            else FinishDialogue();
        }
        private void FinishDialogue()
        {
            var callback = afterDialogue;
            afterDialogue = null;
            dialoguePageShown = null;
            dialoguePages = Array.Empty<StoryLine>();
            dialogueIndex = 0;
            follow?.ClearFocus();
            sensor?.SuppressInteraction();
            SetPanel(GamePanel.Explore);
            callback?.Invoke();
        }
        public void OpenStarterChoice(string preferredId)
        {
            HighlightStarterId = preferredId;
            SetPanel(GamePanel.Starter);
        }
        public void FocusStory(Vector2 position) { follow.FocusPoint = position; }
        public void ClearStoryFocus() { follow.ClearFocus(); }
        public void BeginCaptureLesson()
        {
            SetPanel(GamePanel.Explore);
            StartEncounter("tutorial-coast-crab", MistIsle.Creatures.BattleKind.Wild);
        }
    }
}
