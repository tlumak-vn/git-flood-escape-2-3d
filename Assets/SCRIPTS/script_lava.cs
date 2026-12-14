using UnityEngine;

public class script_lava : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        //print("Player has collided with lava!");
        if (other.CompareTag("tag_player"))
        {
            //Destroy(other.gameObject);
            playercontroller scr_player = other.GetComponent<playercontroller>();
            if (scr_player != null)
            {
                scr_player.fn_resp_at_checkpoint();
            }
        }
    }

}
