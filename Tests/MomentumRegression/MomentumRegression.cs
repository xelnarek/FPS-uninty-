using System;
using EmberArena;

// Standalone regression contract for Momentum Flow. Only tests real existing
// rules; the new controller still needs a native input/movement fixture.
static class MomentumRegression
{
    const float SafeMovementCap = 19.5f;
    static int checks;
    static void Check(bool success, string label)
    {
        checks++;
        if (!success) throw new Exception(label);
    }
    static bool Near(float actual, float expected, float tolerance = .001f)
        => Math.Abs(actual - expected) <= tolerance;
    static float Length(float x, float z) => (float)Math.Sqrt(x*x + z*z);

    static void InputContract()
    {
        foreach (float maximum in new[] { 0f, 4f, 11.4f, SafeMovementCap })
        foreach (bool grounded in new[] { true, false })
        {
            float previous = 0;
            for (int i = 0; i <= 20; i++)
            {
                float wish = i / 20f;
                float speed = MotionRules.WishSpeed(grounded, wish, maximum);
                Check(speed >= 0 && speed <= maximum + .001f, "input magnitude cannot exceed the supplied speed budget");
                Check(speed + .001f >= previous, "analog input remains monotonic");
                if (i == 0) Check(Near(speed, 0), "neutral joystick has no wish speed");
                previous = speed;
            }
        }
        Check(!MotionRules.CanJump(0, true, MotionRules.CoyoteWindow), "no unsolicited standing jump");
        Check(!MotionRules.CanJump(MotionRules.JumpBuffer, false, 0), "no unsupported airborne double jump");
        Check(MotionRules.CanJump(MotionRules.JumpBuffer, false, .0001f), "positive coyote interval still accepts queued jump");
        Check(MotionRules.CanJump(MotionRules.JumpBuffer, true, 0), "grounded queued jump stays usable on touch");
        Check(Near(ArenaRules.ClampFrame(.25f), .05f), "long frame cannot increase simulation step");
        Check(Near(ArenaRules.ClampFrame(float.NaN), 0), "invalid frame cannot advance movement");
    }

    static void SweepContract()
    {
        // Sample angles at real controller maximum, plus a long clamped frame.
        // Starting half a step before contact means a hit must occur mid-frame.
        foreach (float frame in new[] { 1f/120, 1f/60, 1f/30, 1f/20, .25f })
        foreach (float radius in new[] { .24f, .45f, 1.35f })
        for (int i = 0; i < 32; i++)
        {
            float angle = i * (float)(Math.PI * 2 / 32);
            float ux = (float)Math.Cos(angle), uz = (float)Math.Sin(angle);
            float step = SafeMovementCap * ArenaRules.ClampFrame(frame);
            float distance = radius + BodyCollisionRules.HeroRadius + step * .5f;
            float x = -ux * distance, z = -uz * distance;
            float dx = ux * step, dz = uz * step;
            bool hit = BodyCollisionRules.SweepPlayer(x,0,z,dx,0,dz,0,.85f,0,radius,out float t,out float nx,out float ny,out float nz);
            Check(hit && Near(t,.5f,.003f), "at maximum movement speed the capsule meets the body mid-step");
            Check(nx*ux+nz*uz < -.99f && Near(ny,0), "normal opposes incoming movement, retaining tangential sliding");
            Check(!BodyCollisionRules.SweepPlayer(x,0,z,-dx,0,-dz,0,.85f,0,radius,out _,out _,out _,out _), "retreat cannot be blocked by the same body");
            Check(!BodyCollisionRules.SweepPlayer(x,3,z,dx,0,dz,0,.85f,0,radius,out _,out _,out _,out _), "clearing a low opponent overhead remains possible");
        }
    }

    static void EdgeContract()
    {
        foreach (float step in new[] { SafeMovementCap/120, SafeMovementCap/30, SafeMovementCap*.05f, RiftStep.Distance })
        for (int i = 0; i < 48; i++)
        {
            float angle = i * (float)(Math.PI * 2 / 48);
            float ux = (float)Math.Cos(angle), uz = (float)Math.Sin(angle);
            float x = ux*(MobileAssistRules.SafeRadius+step), z = uz*(MobileAssistRules.SafeRadius+step);
            Check(MobileAssistRules.Clamp(ref x,ref z), "sprint or dash beyond safe rim is clipped");
            Check(Near(Length(x,z), MobileAssistRules.SafeRadius,.002f), "rim position stays inside its radius");
            Check(Near(x*uz-z*ux,0,.002f), "rim projection does not rotate intended heading");
            x = ux*(MobileAssistRules.SafeRadius+.5f); z = uz*(MobileAssistRules.SafeRadius+.5f); float y = 2.4f;
            Check(MobileAssistRules.Recover(ref x,ref y,ref z) && Near(y,2.4f), "airborne recovery retains jump height");
        }
        float invalidX = float.NaN, invalidZ = 10, invalidY = float.NegativeInfinity;
        Check(MobileAssistRules.Recover(ref invalidX,ref invalidY,ref invalidZ) && Near(invalidY,.15f) && Near(invalidX,0) && Near(invalidZ,0), "bad position recovers safely");
    }

    static void DashContract()
    {
        foreach (float step in new[] { 1f/120,1f/60,1f/30,1f/20,.25f })
        {
            var dash = new RiftStep();
            Check(dash.Begin(), "dash remains available at start");
            float distance = 0;
            int steps = 0;
            while (dash.Dodging && steps++ < 1000) distance += dash.Tick(step);
            Check(Near(distance,RiftStep.Distance,.002f) && !dash.Dodging, "dash distance independent of frame rate");
            Check(!dash.Begin(), "movement changes must not bypass dash cooldown");
            dash.Reset();
            Check(dash.Begin(), "restart restores available dash");
        }
    }

    static void Main()
    {
        InputContract(); SweepContract(); EdgeContract(); DashContract();
        Console.WriteLine($"Momentum baseline guardrails PASS ({checks} assertions); real Unity movement remains a separate native test.");
    }
}
