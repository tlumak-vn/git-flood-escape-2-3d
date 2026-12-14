using UnityEngine;

public class scr_COINS : MonoBehaviour
{
    [SerializeField] private int int_coin_value = 1;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("tag_PLAYER"))
        {
            scr_GAME_MANAGER.box_scr_game_manager.fn_add_coins(int_coin_value);
            Destroy(gameObject);
        }
    }
}