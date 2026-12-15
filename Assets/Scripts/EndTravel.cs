using UnityEngine;

public class EndTravel : Interactable
{
    [SerializeField] GameObject theEndWindow;
    [SerializeField] QuestSystem questSystem;
    [SerializeField] CharacterMovement characterMovementPlayer;

    [SerializeField] int quest;
    public override void Use()
    {
        if (questSystem.quests[quest].Complete)
        {
            Camera.main.GetComponent<CameraZoom>().OnPointerObject();
            theEndWindow.SetActive(true);
        }
        else
        {
            EventLog.Print(Localization.T(languageManager.currentLanguage,
                "Вы не закончили основное задание",
                "You haven't completed the main quest",
                "Kamu belum menyelesaikan tugas utama"), Color.red);
        }
    }
}
