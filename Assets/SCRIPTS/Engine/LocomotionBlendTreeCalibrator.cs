#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

// Editor-інструмент (НЕ runtime-скрипт): автоматично розставляє Pos X / Pos Y
// у 2D Blend Tree на основі НАЗВ клипів + поточних значень
// speed_walk / speed_sprint зі scr_PLAYER у сцені.
//
// ВАЖЛИВО: замість ручного перетягування вкладеного BlendTree-ассету
// (він часто НЕ перетягується напряму з іконки в заголовку Inspector,
// бо Unity показує його через тимчасовий вид навігації Animator) -
// цей інструмент сам знаходить Blend Tree ВСЕРЕДИНІ AnimatorController
// за назвою стану. Треба перетягнути лише сам .controller (звичайний
// ассет, перетягується без проблем) і вписати назву стану текстом.
//
// Розпізнає напрямок і тип швидкості з тексту імені клипу:
//   - містить "Sprint" -> базова швидкість = speed_walk * speed_sprint
//   - інакше (Walk/Run/Idle) -> базова швидкість = speed_walk
//   - "ForwardLeft"/"ForwardRight"/"BackwardLeft"/"BackwardRight" (перевіряються
//     ПЕРШИМИ, бо містять "Forward"/"Left" всередині) -> діагональ, magnitude * 0.7071
//   - "Forward" -> (0, +m), "Backward" -> (0, -m), "Left" -> (-m, 0), "Right" -> (+m, 0)
//   - "Idle" -> (0, 0)
//
// Використання: Tools -> Locomotion Blend Tree Calibrator
public class LocomotionBlendTreeCalibrator : EditorWindow
{
    private AnimatorController animator_controller;
    private string state_name = "Ground_Movement";
    private int layer_index = 0;
    private BlendTree found_blend_tree;

    private scr_PLAYER player_reference;
    private float speed_walk_value = 3f;
    private float speed_sprint_multiplier = 1.5f;

    [MenuItem("Tools/Locomotion Blend Tree Calibrator")]
    public static void fn_open_window()
    {
        GetWindow<LocomotionBlendTreeCalibrator>("Locomotion Calibrator");
    }

    void OnGUI()
    {
        GUILayout.Label("Автоматичний перерахунок Pos X/Y у Blend Tree", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        GUILayout.Label("1) Знайти Blend Tree", EditorStyles.boldLabel);
        animator_controller = (AnimatorController)EditorGUILayout.ObjectField(
            "Animator Controller", animator_controller, typeof(AnimatorController), false);
        layer_index = EditorGUILayout.IntField("Layer Index (зазвичай 0)", layer_index);
        state_name = EditorGUILayout.TextField("Назва стану (наприклад Ground_Movement)", state_name);

        GUI.enabled = animator_controller != null;
        if (GUILayout.Button("Знайти Blend Tree за назвою стану"))
        {
            fn_find_blend_tree();
        }
        GUI.enabled = true;

        EditorGUILayout.Space();

        // Показуємо результат пошуку як звичайний object field (тільки для перегляду,
        // не обов'язково перетягувати щось сюди самостійно).
        EditorGUI.BeginDisabledGroup(true);
        EditorGUILayout.ObjectField("Знайдений Blend Tree", found_blend_tree, typeof(BlendTree), false);
        EditorGUI.EndDisabledGroup();

        EditorGUILayout.Space();
        GUILayout.Label("2) Швидкості", EditorStyles.boldLabel);

        player_reference = (scr_PLAYER)EditorGUILayout.ObjectField(
            "scr_PLAYER (для авто-читання швидкостей)", player_reference, typeof(scr_PLAYER), true);

        if (player_reference != null && GUILayout.Button("Прочитати Speed_walk / Speed_sprint зі scr_PLAYER"))
        {
            fn_read_values_from_player();
        }

        speed_walk_value = EditorGUILayout.FloatField("Speed_walk", speed_walk_value);
        speed_sprint_multiplier = EditorGUILayout.FloatField("Speed_sprint (множник)", speed_sprint_multiplier);

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "Швидкість бігу = Speed_walk * Speed_sprint = " + (speed_walk_value * speed_sprint_multiplier).ToString("0.00"),
            MessageType.Info);

        EditorGUILayout.Space();
        GUILayout.Label("3) Перерахунок", EditorStyles.boldLabel);

        GUI.enabled = found_blend_tree != null;
        if (GUILayout.Button("Перерахувати Pos X / Pos Y"))
        {
            fn_recalculate_blend_tree();
        }
        GUI.enabled = true;
    }

    private void fn_find_blend_tree()
    {
        found_blend_tree = null;

        if (animator_controller.layers.Length <= layer_index)
        {
            Debug.LogError("[LocomotionBlendTreeCalibrator] Layer Index " + layer_index + " не існує в цьому контролері.");
            return;
        }

        AnimatorStateMachine state_machine = animator_controller.layers[layer_index].stateMachine;
        ChildAnimatorState[] states = state_machine.states;

        foreach (ChildAnimatorState child in states)
        {
            if (child.state.name == state_name)
            {
                found_blend_tree = child.state.motion as BlendTree;

                if (found_blend_tree == null)
                {
                    Debug.LogError("[LocomotionBlendTreeCalibrator] Стан '" + state_name + "' знайдено, але його Motion - НЕ Blend Tree (це звичайний клип чи порожньо).");
                }
                else
                {
                    Debug.Log("[LocomotionBlendTreeCalibrator] Blend Tree знайдено: " + found_blend_tree.name);
                }
                return;
            }
        }

        Debug.LogError("[LocomotionBlendTreeCalibrator] Стан з назвою '" + state_name + "' не знайдено на Layer " + layer_index + ". Перевір точний регістр/написання назви.");
    }

    private void fn_read_values_from_player()
    {
        SerializedObject so = new SerializedObject(player_reference);

        SerializedProperty walk_prop = so.FindProperty("speed_walk");
        SerializedProperty sprint_prop = so.FindProperty("speed_sprint");

        if (walk_prop != null) speed_walk_value = walk_prop.floatValue;
        if (sprint_prop != null) speed_sprint_multiplier = sprint_prop.floatValue;
    }

    private void fn_recalculate_blend_tree()
    {
        if (found_blend_tree == null) return;

        float sprint_speed = speed_walk_value * speed_sprint_multiplier;
        const float diagonal_factor = 0.70710678f; // 1/sqrt(2)

        ChildMotion[] children = found_blend_tree.children;
        int updated_count = 0;

        for (int i = 0; i < children.Length; i++)
        {
            if (children[i].motion == null) continue;

            string clip_name = children[i].motion.name;
            bool is_sprint = clip_name.IndexOf("Sprint", System.StringComparison.OrdinalIgnoreCase) >= 0;
            float base_speed = is_sprint ? sprint_speed : speed_walk_value;

            Vector2 new_position;
            if (fn_try_get_position(clip_name, base_speed, diagonal_factor, out new_position))
            {
                children[i].position = new_position;
                updated_count++;
            }
            else
            {
                Debug.LogWarning("[LocomotionBlendTreeCalibrator] Не вдалося розпізнати напрямок за назвою клипу: '" + clip_name + "' - пропущено, координати не змінені.");
            }
        }

        found_blend_tree.children = children;
        EditorUtility.SetDirty(found_blend_tree);
        AssetDatabase.SaveAssets();

        Debug.Log("[LocomotionBlendTreeCalibrator] Перераховано точок: " + updated_count + " з " + children.Length + ". Швидкість бігу = " + sprint_speed.ToString("0.00"));
    }

    private bool fn_try_get_position(string clip_name, float m, float diag, out Vector2 result)
    {
        if (fn_contains(clip_name, "ForwardLeft")) { result = new Vector2(-m * diag, m * diag); return true; }
        if (fn_contains(clip_name, "ForwardRight")) { result = new Vector2(m * diag, m * diag); return true; }
        if (fn_contains(clip_name, "BackwardLeft")) { result = new Vector2(-m * diag, -m * diag); return true; }
        if (fn_contains(clip_name, "BackwardRight")) { result = new Vector2(m * diag, -m * diag); return true; }

        if (fn_contains(clip_name, "Forward")) { result = new Vector2(0f, m); return true; }
        if (fn_contains(clip_name, "Backward")) { result = new Vector2(0f, -m); return true; }
        if (fn_contains(clip_name, "Left")) { result = new Vector2(-m, 0f); return true; }
        if (fn_contains(clip_name, "Right")) { result = new Vector2(m, 0f); return true; }

        if (fn_contains(clip_name, "Idle")) { result = new Vector2(0f, 0f); return true; }

        result = Vector2.zero;
        return false;
    }

    private bool fn_contains(string source, string value)
    {
        return source.IndexOf(value, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
#endif

