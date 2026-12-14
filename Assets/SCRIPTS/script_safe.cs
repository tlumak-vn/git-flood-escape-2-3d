using UnityEngine;

public class script_safe : MonoBehaviour
{
    private void OnCollisionEnter(Collision other)
    {

        if (other.gameObject.CompareTag("tag_player"))
        {
            playercontroller scr_player = other.gameObject.GetComponent<playercontroller>();
            scr_player.allowed_sprint = false;
        }
    }
}
