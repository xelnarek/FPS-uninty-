using UnityEngine;
using UnityEngine.EventSystems;

namespace EmberArena
{
    public sealed class MobileHoldTrigger : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IDragHandler
    {
        public enum Kind { Move,Look,Fire,Homing,Jump,Restart,Pause,Mode }
        public Kind Control;
        public PlayerController Player;
        int pointer=int.MinValue;
        Vector2 start;
        public void OnPointerDown(PointerEventData e)
        {
            if(pointer!=int.MinValue)return;
            pointer=e.pointerId;start=e.position;Player.TouchActivated();
            switch(Control){case Kind.Fire:Player.TouchFire=true;break;case Kind.Homing:Player.TouchHoming=true;break;case Kind.Jump:Player.QueueJump();break;case Kind.Restart:Player.RequestRestart();break;case Kind.Pause:Player.Game.TogglePause();break;case Kind.Mode:Player.Weapon.CycleMode();break;}
        }
        public void OnDrag(PointerEventData e)
        {
            if(pointer!=e.pointerId)return;
            if(Control==Kind.Move)Player.TouchMove=Vector2.ClampMagnitude((e.position-start)/(Screen.height*.12f),1);
            if(Control==Kind.Look)Player.TouchLook+=e.delta;
        }
        public void OnPointerUp(PointerEventData e){if(pointer==e.pointerId)Release();}
        public void Release()
        {
            pointer=int.MinValue;
            if(!Player)return;
            if(Control==Kind.Move)Player.TouchMove=Vector2.zero;
            if(Control==Kind.Fire)Player.TouchFire=false;
            if(Control==Kind.Homing)Player.TouchHoming=false;
        }
        void OnDisable(){Release();}
    }
}
