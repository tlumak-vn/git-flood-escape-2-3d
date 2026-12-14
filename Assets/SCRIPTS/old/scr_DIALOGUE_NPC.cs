using UnityEngine;

// Вішається на будь-який об'єкт/персонажа, з яким гравець може поговорити.
// Плоский список тем (без розгалужень) - розгалуження додамо пізніше.
public class scr_DIALOGUE_NPC : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    [System.Serializable]
    public class DialogueTopic
    {
        public string button_label;      // текст на кнопці теми (наприклад "Як справи?")
        [TextArea] public string player_line;   // репліка гравця в історії
        [TextArea] public string npc_response;  // відповідь NPC в історії
    }

    [Header("NPC")]
    public string npc_name = "NPC";

    [Header("ТЕМИ РОЗМОВИ")]
    public DialogueTopic[] topics;
}
