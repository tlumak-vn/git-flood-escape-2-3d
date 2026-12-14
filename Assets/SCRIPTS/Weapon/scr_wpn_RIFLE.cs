public class scr_wpn_RIFLE : scr_wpn_BASE
{
    public override void fn_try_fire(bool is_trigger_pressed_this_frame, bool is_trigger_held)
    {
        if (is_trigger_held)
        {
            fn_shoot();
        }
    }
}
