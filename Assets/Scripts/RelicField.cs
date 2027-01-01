using UnityEngine;
namespace EmberArena
{
    public sealed class RelicField
    {
        readonly GameLoopManager game;
        readonly GameObject[] nodes=new GameObject[3];
        readonly Transform[] crystals=new Transform[3];
        readonly float[] expire=new float[3];
        readonly Vector3[] bases=new Vector3[3];
        public bool AuthoredRelics {get;private set;}
        float next=19;
        int slot; EncounterDeck deck;
        public RelicField(GameLoopManager owner,RetroAssets a)
        {
            game=owner;deck=new EncounterDeck(owner.Random.Seed^8021);
            AuthoredRelics=BlenderRitualArt.TryMakeSet(a,false,out var authoredMeshes,out var authoredMaterials);
            for(int i=0;i<3;i++)
            {
                var node=new GameObject("Eldritch relic "+(RelicKind)i);node.transform.SetParent(owner.transform,false);
                if(AuthoredRelics)crystals[i]=BlenderRitualArt.MakeVisual(a,node.transform,authoredMeshes[i],authoredMaterials[i]);
                else{
                    var mat=i==0?a.Verdigris:i==1?a.Amber:a.Violet;
                    crystals[i]=a.MeshObject(node.transform,"Relic soul",a.Gem,mat,Vector3.zero).transform;crystals[i].localScale=Vector3.one*2.7f;
                    for(int s=0;s<8;s++){
                        float theta=s*Mathf.PI/4;var m=a.MeshObject(node.transform,"Orbit sigil",a.Dagger,mat,new Vector3(Mathf.Cos(theta)*.72f,0,Mathf.Sin(theta)*.72f));m.transform.localRotation=Quaternion.Euler(0,0,55);
                    }
                    RetroAssets.Glow(node.transform,i==0?new Color(.12f,.9f,.65f):i==1?new Color(1,.48f,.1f):new Color(.55f,.08f,.95f),5,1.8f);
                }
                nodes[i]=node;node.SetActive(false);
            }
        }
        public void Place(RelicKind kind,Vector3 position)
        {
            int i=(int)kind;Vector2 flat=Vector2.ClampMagnitude(new Vector2(position.x,position.z),game.MovementLimit(20));
            position=new Vector3(flat.x,game.ArenaGround(flat.x,flat.y)+.7f,flat.y);
            bases[i]=position;nodes[i].transform.position=position;expire[i]=game.GameTime+22;nodes[i].SetActive(true);
        }
        public bool Available(RelicKind kind)=>nodes[(int)kind].activeSelf;
        public void Tick(float dt)
        {
            if(game.GameTime>=next){float angle=(slot*137.5f+35+deck.Jitter(60))*Mathf.Deg2Rad;Place((RelicKind)deck.NextRelic(),new Vector3(Mathf.Cos(angle)*13,0,Mathf.Sin(angle)*13));slot++;next=game.GameTime+24;}
            for(int i=0;i<3;i++){
                if(!nodes[i].activeSelf)continue;
                if(game.GameTime>=expire[i]){nodes[i].SetActive(false);continue;}
                nodes[i].transform.position=bases[i]+Vector3.up*(Mathf.Sin(game.GameTime*3+i)*.16f);
                if(!game.Player.ReduceMotion)nodes[i].transform.Rotate(0,42*dt,0);
                if((nodes[i].transform.position-game.Player.transform.position-Vector3.up*.83f).sqrMagnitude<1.1f*1.1f){
                    nodes[i].SetActive(false);game.Relics.Activate((RelicKind)i);game.Vitality.Heal(i==(int)RelicKind.Veil?30:15);game.Audio.Play(Sfx.LevelUpChord,nodes[i].transform.position,.6f,1.2f,true);game.Pool.RelicBurst(nodes[i].transform.position,(RelicKind)i);
                }
            }
        }
        public bool VerifyRelicArt(){
            if(!AuthoredRelics)return false;
            for(int i=0;i<3;i++)if(!BlenderRitualArt.Verify(crystals[i],i+3)||nodes[i].GetComponentsInChildren<MeshRenderer>(true).Length!=1||nodes[i].GetComponentsInChildren<Collider>(true).Length!=0||nodes[i].GetComponentsInChildren<Light>(true).Length!=0)return false;
            return true;
        }
        public void Reset(){deck=new EncounterDeck(game.Random.Seed^8021);next=19;slot=0;for(int i=0;i<3;i++)nodes[i].SetActive(false);}
    }
}
