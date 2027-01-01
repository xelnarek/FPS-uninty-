using System;

namespace EmberArena
{
    // Experimental pure clock, not yet wired to the live arena.
    // Time offered by the caller is unscaled wall time. Unity's scaled delta
    // must not be multiplied by timeScale again.
    public sealed class FixedSimulationClock
    {
        public const int Hertz=60, MaxSubsteps=6;
        public const double StepSeconds=1.0/Hertz, MaxWallFrame=.25;
        const double Epsilon=1e-10;
        double remainder;
        int available;
        public long Ticks { get; private set; }
        public double DroppedSeconds { get; private set; }
        public double SimulationSeconds=>Ticks*StepSeconds;
        public int Available=>available;
        // Interpolation is valid after all scheduled simulation steps are consumed.
        public double Alpha=>Math.Max(0,Math.Min(1,remainder/StepSeconds));
        public void Reset(){remainder=0;available=0;Ticks=0;DroppedSeconds=0;}
        public void DiscardPending(){remainder=0;available=0;}
        static bool Valid(double n)=>!double.IsNaN(n)&&!double.IsInfinity(n);
        public int BeginFrame(double unscaledSeconds,double timeScale,bool paused)
        {
            if(paused||!Valid(timeScale)||timeScale<=0){DiscardPending();return 0;}
            if(!Valid(unscaledSeconds)||unscaledSeconds<0)unscaledSeconds=0;
            // No speed-up mode is required by the current arena; limit hostile inputs.
            timeScale=Math.Min(1,timeScale);
            double frame=Math.Min(MaxWallFrame,unscaledSeconds);
            DroppedSeconds+=(unscaledSeconds-frame)*timeScale;
            remainder+=frame*timeScale;
            int steps=(int)Math.Floor((remainder+Epsilon)/StepSeconds);
            available=Math.Min(MaxSubsteps,steps);
            if(steps>available){
                double discarded=(steps-available)*StepSeconds;
                remainder-=discarded;DroppedSeconds+=discarded;
            }
            return available;
        }
        public bool TryStep(out float seconds)
        {
            if(available==0){seconds=0;return false;}
            available--;remainder=Math.Max(0,remainder-StepSeconds);Ticks++;
            seconds=(float)StepSeconds;return true;
        }
    }

    [Flags]
    public enum SimulationHeld { None=0, Fire=1, Alternate=2 }
    public enum SimulationAction { Fire, Alternate, Jump, Dash, Ultimate, Bell, CycleWeapon, SelectDaggers, SelectLance, SelectScythe, SelectStar, SelectOrb, CycleWeaponBackward }
    public struct SimulationEdge
    {
        public readonly SimulationAction Action;
        public readonly bool Pressed;
        public SimulationEdge(SimulationAction action,bool pressed){Action=action;Pressed=pressed;}
    }
    public struct SimulationInput
    {
        public readonly float MoveX,MoveY,LookX,LookY;
        public readonly SimulationHeld Held;
        public SimulationInput(float x,float y,float lookX,float lookY,SimulationHeld held){MoveX=x;MoveY=y;LookX=lookX;LookY=lookY;Held=held;}
    }
    // Main-thread latch. Capture continuous input once per rendered frame;
    // consume accumulated look and queued edges ONLY when TryStep returns true.
    // FIFO preserves press/release of a short tap even if no simulation tick ran.
    public sealed class SimulationInputLatch
    {
        public const int EdgeCapacity=32;
        readonly SimulationEdge[] queue=new SimulationEdge[EdgeCapacity];
        int read,count;
        float moveX,moveY,lookX,lookY;
        SimulationHeld held;
        public int Queued=>count;
        public int DroppedEdges { get; private set; }
        static float Finite(float value)=>float.IsNaN(value)||float.IsInfinity(value)?0:value;
        static float Clamp(float value,float limit)=>Math.Max(-limit,Math.Min(limit,value));
        public void Capture(float x,float y,float deltaX,float deltaY,SimulationHeld current)
        {
            moveX=Clamp(Finite(x),1);moveY=Clamp(Finite(y),1);
            // Bound pathological sensor spikes, preserving ordinary multiple-frame deltas.
            lookX=Clamp(lookX+Finite(deltaX),4096);lookY=Clamp(lookY+Finite(deltaY),4096);
            held=current&(SimulationHeld.Fire|SimulationHeld.Alternate);
        }
        public void Push(SimulationAction action,bool pressed=true)
        {
            if(action<SimulationAction.Fire||action>SimulationAction.CycleWeaponBackward)return;
            if(count==EdgeCapacity){
                read=(read+1)%EdgeCapacity;count--;if(DroppedEdges<int.MaxValue)DroppedEdges++;
            }
            queue[(read+count)%EdgeCapacity]=new SimulationEdge(action,pressed);count++;
        }
        public SimulationInput ConsumeInput()
        {
            var input=new SimulationInput(moveX,moveY,lookX,lookY,held);
            lookX=lookY=0;return input;
        }
        public bool TryConsumeEdge(out SimulationEdge edge)
        {
            if(count==0){edge=default(SimulationEdge);return false;}
            edge=queue[read];read=(read+1)%EdgeCapacity;count--;return true;
        }
        public void Clear(){read=count=0;moveX=moveY=lookX=lookY=0;held=SimulationHeld.None;}
        public void Reset(){Clear();DroppedEdges=0;}
    }
    // Pure player-facing snapshot. Mode is -1 (unchanged), -2 (forward cycle), -3 (reverse), or a
    // FocusMode ordinal. The adapter only accepts the player's own commands;
    // GameLoopManager continues to own pause, Ultimate and Bell.
    public struct PlayerInputFrame
    {
        public readonly float MoveX,MoveY,LookX,LookY;
        public readonly bool Fire,Alternate,Dash,Jump;
        public readonly int Mode;
        public PlayerInputFrame(float x,float y,float lookX,float lookY,bool fire,bool alternate,bool dash,bool jump,int mode){
            MoveX=x;MoveY=y;LookX=lookX;LookY=lookY;Fire=fire;Alternate=alternate;Dash=dash;Jump=jump;Mode=mode;
        }
    }

    public sealed class PlayerFixedInput
    {
        readonly SimulationInputLatch latch=new SimulationInputLatch();
        public void Capture(float x,float y,float lx,float ly,bool fire,bool alt){
            latch.Capture(x,y,lx,ly,(fire?SimulationHeld.Fire:SimulationHeld.None)|(alt?SimulationHeld.Alternate:SimulationHeld.None));
        }
        public void Push(SimulationAction action,bool pressed=true){
            if(action==SimulationAction.Ultimate||action==SimulationAction.Bell)return;
            latch.Push(action,pressed);
        }
        public void Clear()=>latch.Clear();
        public PlayerInputFrame Consume(){
            var input=latch.ConsumeInput();bool fire=(input.Held&SimulationHeld.Fire)!=0,alt=(input.Held&SimulationHeld.Alternate)!=0,jump=false,dash=false;
            int mode=-1;
            // A press/release pair entirely between ticks gets one held tick
            // and then releases on the next tick. Multiple same-action edges
            // in a single 16.7 ms interval are intentionally coalesced.
            while(latch.TryConsumeEdge(out var edge)){
                if(!edge.Pressed)continue;
                switch(edge.Action){
                    case SimulationAction.Fire:fire=true;break;
                    case SimulationAction.Alternate:alt=true;break;
                    case SimulationAction.Dash:dash=true;break;
                    case SimulationAction.Jump:jump=true;break;
                    case SimulationAction.CycleWeapon:mode=-2;break;
                    case SimulationAction.CycleWeaponBackward:mode=-3;break;
                    default:if(edge.Action>=SimulationAction.SelectDaggers&&edge.Action<=SimulationAction.SelectOrb)mode=(int)edge.Action-(int)SimulationAction.SelectDaggers;break;
                }
            }
            return new PlayerInputFrame(input.MoveX,input.MoveY,input.LookX,input.LookY,fire,alt,dash,jump,mode);
        }
    }
}
