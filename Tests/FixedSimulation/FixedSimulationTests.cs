using System;
using EmberArena;

public static class FixedSimulationTests
{
    static int checks;
    static void Check(bool success,string context){checks++;if(!success)throw new Exception(context);}
    static void Near(double a,double b,string context)=>Check(Math.Abs(a-b)<.0001,context);
    // Integration contract fixture: gameplay held/edge inputs, movement and render delta.
    static (long ticks,double travel,int casts,double turn) Replay(int fps)
    {
        var clock=new FixedSimulationClock();var input=new SimulationInputLatch();
        int casts=0;double travel=0,turn=0;
        for(int frame=0;frame<fps*10;frame++){
            input.Capture(1,0,120f/fps,0,SimulationHeld.Fire);
            // Two discrete presses including one at the final render frame before a tick.
            if(frame==fps*2||frame==fps*8)input.Push(SimulationAction.Ultimate);
            clock.BeginFrame(1.0/fps,1,false);
            while(clock.TryStep(out float dt)){
                var controls=input.ConsumeInput();travel+=dt*controls.MoveX;turn+=controls.LookX;
                while(input.TryConsumeEdge(out var edge))if(edge.Action==SimulationAction.Ultimate&&edge.Pressed)casts++;
            }
            Check(clock.Available==0&&clock.Alpha<1,"Render interpolation remainder");
        }
        return(clock.Ticks,travel,casts,turn);
    }
    public static void Main(){
        foreach(int fps in new[]{30,60,120}){
            var x=Replay(fps);
            Check(x.ticks==600,"60 Hz at "+fps+" render FPS");
            Near(x.travel,10,"movement at "+fps);Near(x.turn,1200,"look at "+fps);Check(x.casts==2,"no repeated ultimate at "+fps);
        }
        var c=new FixedSimulationClock();var l=new SimulationInputLatch();
        c.BeginFrame(1.0/120,1,false);l.Capture(1,0,7,0,SimulationHeld.Fire);l.Push(SimulationAction.Fire);
        Check(!c.TryStep(out _),"no first tick at 120 fps");
        c.BeginFrame(1.0/120,1,false);l.Capture(0,1,5,0,SimulationHeld.None);l.Push(SimulationAction.Fire,false);
        Check(c.TryStep(out _),"tap survived next simulation tick");
        var state=l.ConsumeInput();Near(state.LookX,12,"look preserved");Check(state.Held==SimulationHeld.None&&state.MoveY==1,"latest held snapshot");
        Check(l.TryConsumeEdge(out var a)&&a.Pressed,"press FIFO");
        Check(l.TryConsumeEdge(out var b)&&!b.Pressed,"release FIFO");
        Check(!l.TryConsumeEdge(out _)&&l.ConsumeInput().LookX==0,"exactly once");
        c.Reset();c.BeginFrame(.5,1,false);int n=0;while(c.TryStep(out float dt)){Near(dt,1.0/60,"tick duration");n++;}
        Check(n==FixedSimulationClock.MaxSubsteps,"hitch bounded");Near(c.DroppedSeconds,.4,"hitch dropped time");Near(c.SimulationSeconds,.1,"hitch simulation time");
        c.Reset();for(int i=0;i<120;i++){c.BeginFrame(1.0/120,.25,false);while(c.TryStep(out _)){}}
        Check(c.Ticks==15,"quarter speed");
        c.BeginFrame(.01,1,false);l.Push(SimulationAction.Dash);l.Capture(1,0,8,0,SimulationHeld.Fire);
        c.BeginFrame(20,0,true);l.Clear();Check(!c.TryStep(out _)&&l.Queued==0&&l.ConsumeInput().Held==SimulationHeld.None,"paused clears debt and inputs");
        c.BeginFrame(1.0/120,1,false);Check(!c.TryStep(out _),"resume no catch-up");c.BeginFrame(1.0/120,1,false);Check(c.TryStep(out _),"resume next fresh step");
        c.Reset();c.BeginFrame(1.0/30,1,false);Check(c.TryStep(out _),"state transition first step");c.DiscardPending();Check(!c.TryStep(out _),"no extra step after death/perk/portal transition");
        l.Reset();for(int i=0;i<SimulationInputLatch.EdgeCapacity+4;i++)l.Push(SimulationAction.Dash);
        Check(l.Queued==SimulationInputLatch.EdgeCapacity&&l.DroppedEdges==4,"bounded edge queue");
        l.Capture(float.NaN,100,float.PositiveInfinity,-10000,(SimulationHeld)255);var bad=l.ConsumeInput();Check(bad.MoveX==0&&bad.MoveY==1&&bad.LookX==0&&bad.LookY==-4096&&bad.Held==(SimulationHeld.Fire|SimulationHeld.Alternate),"input sanitization");
        c.Reset();Check(c.BeginFrame(double.NaN,1,false)==0&&c.BeginFrame(1,double.NaN,false)==0&&c.BeginFrame(-1,1,false)==0,"invalid time");
        // Actual pure player adapter contract: one mobile tap entirely between
        // render/simulation frames, followed by two ticks in a 30 FPS frame.
        var adapter=new PlayerFixedInput();c.Reset();c.BeginFrame(1.0/120,1,false);
        adapter.Push(SimulationAction.Fire);adapter.Capture(.3f,1,7,0,true,false);
        Check(!c.TryStep(out _),"player tap wait");
        adapter.Push(SimulationAction.Fire,false);adapter.Push(SimulationAction.Dash);adapter.Push(SimulationAction.Jump);adapter.Push(SimulationAction.SelectScythe);
        adapter.Capture(0,1,5,0,false,false);c.BeginFrame(1.0/120,1,false);
        Check(c.TryStep(out _),"player tick ready");
        var first=adapter.Consume();
        Check(first.Fire&&first.Dash&&first.Jump&&first.Mode==2&&first.LookX==12&&first.MoveY==1,"player press + short tap and look snapshot");
        c.BeginFrame(1.0/30,1,false);
        int ticks=0;while(c.TryStep(out _)){
            var next=adapter.Consume();Check(!next.Fire&&!next.Dash&&!next.Jump&&next.Mode==-1&&next.LookX==0&&next.MoveY==1,"player no repeated command");
            ticks++;
        }
        Check(ticks==2,"two substeps");
        adapter.Capture(0,0,9,3,true,true);adapter.Push(SimulationAction.CycleWeapon);
        var heldState=adapter.Consume();Check(heldState.Fire&&heldState.Alternate&&heldState.Mode==-2,"held/weapon cycle");
        heldState=adapter.Consume();Check(heldState.Fire&&heldState.Alternate&&heldState.Mode==-1&&heldState.LookX==0,"held repeats by design, cycle does not");
        adapter.Push(SimulationAction.CycleWeaponBackward);Check(adapter.Consume().Mode==-3,"reverse wheel edge survives tick");
        Check(adapter.Consume().Mode==-1,"reverse wheel does not repeat");
        adapter.Push(SimulationAction.Fire);adapter.Push(SimulationAction.SelectOrb);adapter.Clear();
        var cleared=adapter.Consume();Check(!cleared.Fire&&!cleared.Alternate&&cleared.Mode==-1,"clear input on transition");
        Console.WriteLine("FIXED SIMULATION CONTRACT PASS "+checks+" checks (30/60/120, hitch, tap FIFO, pause, slow motion)");
    }
}