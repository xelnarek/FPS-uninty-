using UnityEngine;
using UnityEngine.EventSystems;

namespace EmberArena
{
    public sealed class MobileHoldTrigger : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IDragHandler,IInitializePotentialDragHandler
    {
        public enum Kind { Move,Look,Fire,Homing,Jump,Pause,Mode,Dash,Ultimate,CombatBell,AutoFire }
        public Kind Control;
        public PlayerController Player;
        public UnityEngine.UI.Image PressedRing;
        int pointer=int.MinValue;
        Vector2 start;public RectTransform ThumbBase,ThumbKnob;
        public void OnInitializePotentialDrag(PointerEventData e){e.useDragThreshold=false;}
        public void OnPointerDown(PointerEventData e)
        {
            if(pointer!=int.MinValue)return;
            pointer=e.pointerId;if(PressedRing)PressedRing.enabled=true;start=e.position;Player.TouchActivated();
            if(Control==Kind.Move&&ThumbBase){RectTransform r=transform as RectTransform;if(RectTransformUtility.ScreenPointToLocalPointInRectangle(r,start,e.pressEventCamera,out var where)){ThumbBase.anchoredPosition=where;ThumbKnob.anchoredPosition=Vector2.zero;}}
            switch(Control){case Kind.AutoFire:Player.ToggleAutoFire();break;case Kind.Dash:Player.QueueDash();break;case Kind.Fire:Player.TouchFire=true;break;case Kind.Homing:Player.TouchHoming=true;break;case Kind.Jump:Player.QueueJump();break;case Kind.Pause:Player.Game.TogglePause();break;case Kind.Mode:Player.QueueWeaponCycle();break;case Kind.Ultimate:Player.Game.RequestUltimate();break;case Kind.CombatBell:Player.Game.RequestCombatBell();break;}
        }
        public void OnDrag(PointerEventData e)
        {
            if(pointer!=e.pointerId)return;
            if(Control==Kind.Move){var displacement=(e.position-start)/Mathf.Max(32,Screen.safeArea.height*.085f);
                Player.TouchMove=displacement.normalized*MobileAssistRules.Stick(displacement.magnitude);
                if(ThumbKnob)ThumbKnob.anchoredPosition=Player.TouchMove*30;}
            if(Control==Kind.Look||Control==Kind.Fire||Control==Kind.Homing)Player.TouchLook+=e.delta;
        }
        public void OnPointerUp(PointerEventData e){if(pointer==e.pointerId)Release();}
        public void Release()
        {
            pointer=int.MinValue;if(PressedRing)PressedRing.enabled=false;
            if(!Player)return;
            if(Control==Kind.Move){Player.TouchMove=Vector2.zero;if(ThumbBase)ThumbBase.anchoredPosition=new Vector2(0,-55);if(ThumbKnob)ThumbKnob.anchoredPosition=Vector2.zero;}
            if(Control==Kind.Fire)Player.TouchFire=false;
            if(Control==Kind.Homing)Player.TouchHoming=false;
            if(Control==Kind.Look)Player.TouchLook=Vector2.zero;
        }
        void OnDisable(){Release();}
        void OnApplicationPause(bool paused){if(paused)Release();}
        void OnApplicationFocus(bool focused){if(!focused)Release();}
    }
}
