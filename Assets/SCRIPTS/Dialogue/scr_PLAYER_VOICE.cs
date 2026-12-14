using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class scr_PLAYER_VOICE : MonoBehaviour
{
    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 VARIABLES 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    [System.Serializable]
    public class VoiceEntry
    {
        public string label;
        public AudioClip clip;
    }

    [Header("ЗВУКИ ГРАВЦЯ")]
    public VoiceEntry[] voice_clips;

    [Header("ДІАЛОГ")]
    public string dialogue_menu_label = "Діалог"; // завжди останній пункт меню
    public float dialogue_detect_radius = 3f;
    public LayerMask dialogue_npc_mask;

    private AudioSource audio_source;
    private scr_PLAYER player_script;
    private bool is_playing = false;
    public bool Is_playing => is_playing;

    ///////////////////// 🔸 START 🔸 /////////////////////
    void Start()
    {
        audio_source = GetComponent<AudioSource>();
        if (audio_source == null)
        {
            audio_source = gameObject.AddComponent<AudioSource>();
        }

        player_script = GetComponentInParent<scr_PLAYER>();
    }

    ///////////////////// 🔸 UPDATE 🔸 /////////////////////
    void Update()
    {
        if (is_playing && !audio_source.isPlaying)
        {
            is_playing = false;
        }

        // is_look_locked = true, поки відкрите меню/діалог - тому повторне G
        // під час відкритого меню сюди не дійде. Друга умова: якщо меню/діалог
        // щойно закрились САМЕ цим натисканням G - не відкриваємо меню знову
        // в тому ж кадрі (порядок Update між скриптами не гарантований).
        if (!scr_GAME_MANAGER.is_look_locked
            && Time.frameCount != scr_GAME_MANAGER.last_ui_close_frame
            && Keyboard.current.gKey.wasPressedThisFrame)
        {
            fn_open_emote_menu();
        }
    }

    ////////////////////////////////////////////////////////////
    ///////////////////// 🔸 FUNCTIONS 🔸 /////////////////////
    ////////////////////////////////////////////////////////////

    private void fn_open_emote_menu()
    {
        List<string> labels = new List<string>();

        if (voice_clips != null)
        {
            foreach (VoiceEntry entry in voice_clips)
            {
                labels.Add(entry.label);
            }
        }

        labels.Add(dialogue_menu_label); // останній пункт - завжди "Діалог"

        scr_RADIAL_MENU.box_scr_radial_menu.fn_open(labels, fn_on_menu_selected);
    }

    private void fn_on_menu_selected(int index)
    {
        int voice_count = voice_clips != null ? voice_clips.Length : 0;

        if (index < voice_count)
        {
            fn_play_voice(index);
        }
        else
        {
            fn_try_start_dialogue();
        }
    }

    public bool fn_play_voice(int index)
    {
        if (is_playing) return false; // блокування повтору, поки попередній не дограв

        if (voice_clips == null || index < 0 || index >= voice_clips.Length) return false;
        if (voice_clips[index].clip == null) return false;

        audio_source.clip = voice_clips[index].clip;
        audio_source.Play();
        is_playing = true;
        return true;
    }

    // Шукає найближчого scr_DIALOGUE_NPC_BASE (будь-якого класу-нащадка, напр.
    // scr_DIALOGUE_NPC_Joey) у радіусі dialogue_detect_radius навколо гравця.
    // Якщо такого немає - нічого не відбувається (вікно просто не відкривається).
    private void fn_try_start_dialogue()
    {
        // Діалог не можна почати, поки гравець на стіні-конвеєрі або на тросі.
        // (Саме меню і звуки там працюють як завжди.)
        if (player_script != null && (player_script.Is_on_wall || player_script.Is_on_zipline)) return;

        if (scr_DIALOGUE_MANAGER.box_scr_dialogue_manager == null)
        {
            Debug.LogError("[scr_PLAYER_VOICE] На сцені немає scr_DIALOGUE_MANAGER!");
            return;
        }

        // Якщо маску не задано (Nothing) - шукаємо по всіх шарах.
        int mask = dialogue_npc_mask.value == 0 ? Physics.AllLayers : dialogue_npc_mask.value;
        Collider[] hits = Physics.OverlapSphere(transform.position, dialogue_detect_radius, mask);

        scr_DIALOGUE_NPC_BASE nearest_npc = null;
        float nearest_distance = float.MaxValue;

        foreach (Collider hit in hits)
        {
            scr_DIALOGUE_NPC_BASE npc = hit.GetComponentInParent<scr_DIALOGUE_NPC_BASE>();
            if (npc == null) continue;

            float distance = Vector3.Distance(transform.position, npc.transform.position);
            if (distance < nearest_distance)
            {
                nearest_distance = distance;
                nearest_npc = npc;
            }
        }

        if (nearest_npc != null)
        {
            scr_DIALOGUE_MANAGER.box_scr_dialogue_manager.fn_start_dialogue(nearest_npc);
        }
    }
}
