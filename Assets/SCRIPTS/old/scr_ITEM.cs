using UnityEngine;

public class scr_ITEM : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("tag_PLAYER"))
        {
            scr_GAME_MANAGER.box_scr_game_manager.fn_add_coins(1);

            scr_PICKUPS pickups = GetComponent<scr_PICKUPS>();
            if (pickups != null)
            {
                pickups.PlayPickupSound();
            }

            Destroy(gameObject);
        }
    }
}