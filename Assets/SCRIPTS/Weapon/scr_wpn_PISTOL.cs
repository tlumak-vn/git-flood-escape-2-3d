public class scr_wpn_PISTOL : scr_wpn_BASE
{
    public override void fn_try_fire(bool is_trigger_pressed_this_frame, bool is_trigger_held)
    {
        if (is_trigger_pressed_this_frame)
        {
            fn_shoot();
        }
    }
}
