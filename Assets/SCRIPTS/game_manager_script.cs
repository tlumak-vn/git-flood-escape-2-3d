using TMPro;
using UnityEngine;

public class game_manager_script : MonoBehaviour
{

    public static game_manager_script instance;
    public TextMeshProUGUI txt_coins;
    private int coins = 0;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Awake()
    {
        instance = this;
    }

    // Update is called once per frame
    public void fn_add_coins(int coins_value)
    {
        coins += coins_value;
        txt_coins.text = $"Coins: {coins}";
    }
}
