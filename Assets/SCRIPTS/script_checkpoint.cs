using UnityEngine;
using UnityEngine.Rendering;

public class script_checkpoint : MonoBehaviour
{
    private void OnCollisionEnter(Collision other)
    {
        playercontroller scr_player = other.gameObject.GetComponent<playercontroller>();

        if (other.gameObject.CompareTag("tag_player"))
        {
            //print("Save");
            float spawn_offset = 1.1f;

            Vector3 spawn_position = transform.position + Vector3.up * spawn_offset;

            scr_player.fn_set_checkpoint(spawn_position);
        }
    }
}




// private void OnTriggerEnter(Collider other)
// {
//     playercontroller scr_player = other.GetComponent<playercontroller>();

//     if (other.gameObject.CompareTag("tag_player"))
//     {
//         //print("Save");
//         scr_player.fn_set_checkpoint(transform.position);
//     }
// }