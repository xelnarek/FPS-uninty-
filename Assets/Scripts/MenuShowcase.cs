using UnityEngine;
namespace EmberArena
{
    // A real animated 3D title scene built with the same meshes and materials as enemies.
    public sealed class MenuShowcase
    {
        readonly GameObject root;readonly Transform orb,orbit,pedestal,eye;
        readonly Transform[] tendrils=new Transform[8];
        readonly Light key,eyeGlow;readonly Camera view;readonly PlayerController player;
        public bool Visible=>root.activeSelf;
        public MenuShowcase(GameLoopManager owner,RetroAssets a)
        {
            player=owner.Player;view=player.View;root=new GameObject("Title showcase - not gameplay");root.transform.SetParent(owner.transform,false);
            root.transform.position=view.ViewportToWorldPoint(new Vector3(.81f,.54f,10f));root.transform.localScale=Vector3.one*.85f;
            orb=new GameObject("Slumbering Oracle").transform;orb.SetParent(root.transform,false);
            a.MeshObject(orb,"Oracle ancient shell",a.OracleShell,a.Obsidian,Vector3.zero).transform.localScale=Vector3.one*2.35f;
            eye=a.MeshObject(orb,"Amber eye",a.Gem,a.Amber,new Vector3(0,.35f,1.75f)).transform;eye.localScale=Vector3.one*4;
            var iris=a.MeshObject(orb,"Iris rim",a.Ring,a.Amber,new Vector3(0,.35f,1.72f));iris.transform.localRotation=Quaternion.Euler(90,0,0);iris.transform.localScale=new Vector3(.9f,1,.9f);
            eyeGlow=RetroAssets.Glow(eye,new Color(1,.38f,.08f),5.2f,1.6f);
            for(int i=0;i<8;i++){float angle=i*Mathf.PI/4;var t=a.MeshObject(orb,"Eldritch tendril",a.Tendril,a.Metal,new Vector3(Mathf.Cos(angle)*1.45f,-1.7f,Mathf.Sin(angle)*1.4f));t.transform.localScale=new Vector3(1.7f,1.9f,1.7f);t.transform.localRotation=Quaternion.Euler(Mathf.Sin(angle)*23,0,Mathf.Cos(angle)*20);tendrils[i]=t.transform;}
            orbit=new GameObject("Cycling halo").transform;orbit.SetParent(orb,false);orbit.localPosition=Vector3.up*.25f;
            for(int i=0;i<12;i++){float angle=i*Mathf.PI/6;var shard=a.MeshObject(orbit,"Orbit shard",a.Dagger,i%2==0?a.Amber:a.Verdigris,new Vector3(Mathf.Cos(angle)*2.28f,Mathf.Sin(angle)*2.28f,.8f));shard.transform.localRotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg-90);shard.transform.localScale=Vector3.one*2.5f;}
            var halo=a.MeshObject(orbit,"Astral halo",a.Ring,a.Verdigris,new Vector3(0,0,.7f));halo.transform.localRotation=Quaternion.Euler(90,0,0);halo.transform.localScale=new Vector3(2.4f,1,2.4f);
            pedestal=a.MeshObject(root.transform,"Seal beneath",a.Ring,a.Violet,new Vector3(0,-1.85f,0)).transform;pedestal.localScale=new Vector3(2.65f,1,2.65f);
            key=RetroAssets.Glow(orb,new Color(.32f,.92f,.84f),10,4f);
            var front=new GameObject("Title amber key").transform;front.SetParent(root.transform,false);front.localPosition=new Vector3(-1,1,-2);RetroAssets.Glow(front,new Color(1,.57f,.23f),9,4f);
            root.SetActive(true);
        }
        public void SetVisible(bool visible){if(root.activeSelf!=visible)root.SetActive(visible);}
        public void Tick(float time)
        {
            if(!Visible)return;root.transform.position=view.ViewportToWorldPoint(new Vector3(.81f,.54f,10f));
            float motion=player.ReduceMotion?.28f:1f;
            float breath=Mathf.Sin(time*1.1f)*motion;
            orb.localPosition=Vector3.up*(breath*.18f);
            orb.localRotation=Quaternion.Euler(0,180+Mathf.Sin(time*.42f)*12*motion,Mathf.Sin(time*.7f)*3*motion);
            orb.localScale=Vector3.one*(1f+breath*.012f);
            eye.localScale=Vector3.one*(4f+Mathf.Sin(time*2.4f)*.12f*motion);
            eye.localRotation=Quaternion.Euler(0,Mathf.Sin(time*.65f)*9*motion,Mathf.Sin(time*1.8f)*3*motion);
            for(int i=0;i<tendrils.Length;i++){
                float phase=time*1.55f+i*.79f;
                tendrils[i].localRotation=Quaternion.Euler(Mathf.Sin(phase)*13*motion,Mathf.Cos(phase*.73f)*8*motion,Mathf.Cos(phase)*11*motion);
            }
            orbit.localRotation=Quaternion.Euler(0,0,time*11*motion);
            pedestal.localRotation=Quaternion.Euler(0,time*7*motion,0);
            key.intensity=4f+.4f*Mathf.Sin(time*2.1f)*motion;
            eyeGlow.intensity=1.6f+.42f*Mathf.Sin(time*2.4f)*motion;
        }
    }
}
