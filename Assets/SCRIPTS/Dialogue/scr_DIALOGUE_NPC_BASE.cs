using UnityEngine;
using UnityEngine.Serialization;

// Абстрактний базовий клас - Unity не дасть додати його напряму як компонент,
// примушуючи створити окремий клас-нащадок на кожного NPC (scr_DIALOGUE_NPC_Joey
// і т.д.), за тим самим принципом, що й scr_wpn_BASE для зброї.
public abstract class scr_DIALOGUE_NPC_BASE : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 ДАНІ ДІАЛОГУ 🔸 ///////////////////
    ////////////////////////////////////////////////////////////

    [System.Serializable]
    public class DialoguePlayerOption
    {
        public string short_label; // коротка версія - показується одразу у списку варіантів

        [Tooltip("Колір панелі для цієї відповіді гравця (замість bg_color_player). Альфа (A) = 0 означає 'колір не задано' - тоді успадковується bg_color_player. Щоб задати колір, оберіть його і переконайтесь, що A більше 0.")]
        public Color accent_player = new Color(0f, 0f, 0f, 0f);

        [TextArea] public string full_text; // повна версія - друкується посимвольно після вибору
        [Tooltip("Портрет-емоція гравця для цієї відповіді. Порожньо = стандартний портрет гравця.")]
        public Sprite portrait_emotion;
    }

    [System.Serializable]
    public class DialogueStep
    {
        [TextArea] public string npc_line; // репліка NPC цього кроку (друкується посимвольно)

        [Tooltip("Колір панелі для цієї репліки NPC (замість bg_color_npc). Альфа (A) = 0 означає 'колір не задано' - тоді успадковується bg_color_npc. Щоб задати колір, оберіть його і переконайтесь, що A більше 0.")]
        public Color accent_npc = new Color(0f, 0f, 0f, 0f);

        [Tooltip("Портрет-емоція NPC для цієї репліки. Порожньо = стандартний портрет NPC.")]
        public Sprite portrait_emotion;

        [Tooltip("Варіанти відповіді гравця. ПОРОЖНІЙ список = після репліки NPC гравець натискає 2 (продовжити), і NPC одразу говорить наступну репліку.")]
        public DialoguePlayerOption[] player_options;
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    [Header("NPC")]
    public string npc_name = "NPC";
    public Sprite npc_portrait;

    [Header("ОФОРМЛЕННЯ (КОЛІР ПАНЕЛІ)")]
    [Tooltip("Колір панелі, поки говорить NPC. Репліка може перекрити його через accent_npc.")]
    [FormerlySerializedAs("panel_color")] // зберігає значення зі старого поля panel_color
    public Color bg_color_npc = new Color(0f, 0f, 0f, 0.85f);
    [Tooltip("Колір панелі, поки говорить гравець (список варіантів і його репліка). Відповідь може перекрити його через accent_player.")]
    public Color bg_color_player = new Color(0.05f, 0.1f, 0.2f, 0.85f);

    [Header("ДІАЛОГ (ЕСТАФЕТА, БЕЗ РОЗГАЛУЖЕНЬ)")]
    [Tooltip("true = діалог можна перервати клавішею 0 (а також Esc/G). false = перервати не можна: 0/Esc/G не працюють, а рядок '0) Вихід' у списку варіантів ховається.")]
    public bool is_dialogue_skipable = true;
    [Tooltip("Послідовність кроків. Якщо player_options кроку порожній - після репліки NPC гравець натискає 2, і NPC говорить наступну репліку. Інакше гравець обирає відповідь, і діалог переходить до наступного кроку. Коли кроки закінчуються - діалог завершується.")]
    public DialogueStep[] steps;
}
