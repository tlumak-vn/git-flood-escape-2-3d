using UnityEngine;
using UnityEditor;

public class DeepCleanMissingScripts
{
    [MenuItem("Tools/Deep Clean ALL Missing Scripts (Project + Scene)")]
    private static void CleanEverything()
    {
        int countInScene = CleanScene();
        int countInAssets = CleanPrefabs();

        Debug.Log($"<color=green><b>Очистка завершена!</b></color>\n" +
                  $"Удалено из Сцены: <b>{countInScene}</b>\n" +
                  $"Удалено из Префабов в Project: <b>{countInAssets}</b>");
    }

    private static int CleanScene()
    {
        int count = 0;
        // Находим вообще ВСЕ объекты на текущей сцене, включая скрытые
        GameObject[] rootObjects = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        foreach (GameObject root in rootObjects)
        {
            Transform[] allTransforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in allTransforms)
            {
                count += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            }
        }
        return count;
    }

    private static int CleanPrefabs()
    {
        int count = 0;
        // Находим GUID всех префабов в папке Assets
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");

        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (prefab != null)
            {
                // Загружаем содержимое префаба для модификации
                bool isModified = false;
                Transform[] allTransforms = prefab.GetComponentsInChildren<Transform>(true);

                foreach (Transform t in allTransforms)
                {
                    int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                    if (removed > 0)
                    {
                        count += removed;
                        isModified = true;
                    }
                }

                // Если в префабе были изменения, сохраняем его на диск
                if (isModified)
                {
                    PrefabUtility.SavePrefabAsset(prefab);
                }
            }
        }
        return count;
    }
}