using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace EmberArena
{
    public sealed class ArenaHud:MonoBehaviour
    {
        GameLoopManager game;RetroAssets assets;Canvas canvas;CanvasScaler scaler;RectTransform safeRoot,menuRoot;Rect lastSafe;Vector2Int lastScreen;GameObject touch,overlay,menuCard,detailCard,perkCard;Text reason,actionLabel,progressLabel,detailTitle,detailBody,qualityText,volumeText,relicText,bossText,sensitivityText,motionText,recordLabel,fovText,invertText,layoutText,opacityText,ambientText,paletteText,combatScore,edgeWarning,modeLabel,threatLabel;Image bossRail,bossFill,focusRail,focusFill,homingButton;Text homingLabel;PointerEventData smokeHomingPointer;GameObject smokeHomingTarget;Image[] reticle=new Image[4];readonly Image[] criticalMarker=new Image[4];Text criticalCaption;float hitUntil,gemPulse,criticalUntil,nextCriticalCue,deathUntil; Image deathWash;Image gemFeedback;Image progressFill;int lastLevel=-1,lastGems=-1,lastCharges=-1;
        readonly Sprite[] glyphs=new Sprite[11];readonly Image[] clock=new Image[8],best=new Image[8];
        readonly System.Collections.Generic.List<RectTransform> touchButtons=new System.Collections.Generic.List<RectTransform>();readonly System.Collections.Generic.List<Vector2> touchAnchors=new System.Collections.Generic.List<Vector2>();readonly System.Collections.Generic.List<Vector2> touchSizes=new System.Collections.Generic.List<Vector2>();RectTransform moveZone,lookZone;Text lookCaption;CanvasGroup touchGroup;int lastCombo=-1,lastKills=-1,lastEdge=-1,lastMode=-1,lastAltMode=-1,lastWave=-1,lastEliteCount=-1;float threatAt;
        int shown=-1,shownBest=-1,lastRelic=-1,lastBoss=-1,menuBest=-1;string lastBossTitle;Color copper=new Color(.94f,.38f,.105f);Color ivory=new Color(.97f,.88f,.72f);
        static readonly Color Ink=new Color(.025f,.018f,.018f,.97f),Slate=new Color(.11f,.075f,.071f),
            Gold=new Color(1,.64f,.30f),Ice=new Color(.48f,.85f,.81f);
        readonly Text[] perkNames=new Text[RelicRules.Count],perkEffects=new Text[RelicRules.Count],perkEvolution=new Text[RelicRules.Count],training=new Text[EmberProfile.Skills];
        readonly Button[] perkChoices=new Button[RelicRules.Count],trainingButtons=new Button[EmberProfile.Skills];
        readonly string[] talents={"ŻAR","LEKKI KROK","PRZYCIĄGANIE","REFLEKS","ŻNIWA"};
        readonly string[] perks={"WĘDROWIEC","REZONANS","SKUPIENIE","SZYBKOSTRZAŁ","KONDENSATOR","TARCZA OTCHŁANI","DANINA","POGŁOS","ODWET","FALOCHRON","SÓL GŁĘBIN","KRWAWE ŻNIWO","CHÓR OSTRZY","KOTWICA","PRYZMAT","RYTM OTCHŁANI","CICHY DZWON"};
        readonly string[] effectsText={"+10% szybkości","+2 m zasięgu magnesu","−12% rozrzutu","+15% tempa ataku","Zabójstwo z namierzaniem\nzwraca ładunek","Zatrzymaj jeden cios\naż do końca próby","Co 3. zabójstwo w serii\n+6 PŻ za rangę","Co 3. salwa lub czar\n+6 ostrzy","Idealny unik kasuje kule\nw promieniu 10 m","Unik w barierę kasuje\npociski w zasięgu 10 m","Trafienie w słaby punkt\nspowalnia zwykłe cele","+3 PŻ co 3 zabójstwa\nDanina: dodatkowe +3","+10% tempo ataku\nPogłos: +3 dodatkowe ostrza","+1,5 m magnes\nRezonans: dodatkowe +2,5 m","+8% mocy magii\nSkupienie: dodatkowe +12%","−20% czasu odnowienia ALT\nKoszt ładunku bez zmian","Dzwon kosztuje 5 zamiast\n8 poczytalności"};
        Text account,skillLink,bankLabel,records,runXp,stepState,dashButton,phaseLabel;
        Image expFill,dashFill,comboBar,arrow,crest,healthFill,rallyFill,rallyTimer,damageVignette,healthPanel,eventCard,eventFill; Text healthText,eventText,perkTitle; int eventKey=-1; Texture2D damageTexture; Sprite damageSprite; int lastHp=-1,lastCapacity=-1,lastRecoverable=-1;
        GameObject trainingCard,shopCard,rankingCard,statsCard,codexCard,heroCard;Text heroName,heroDetail,heroStatus,heroAction,heroMastery;int heroPage;Text codexSummary,codexPageText,codexTitleButton;int codexTab,codexPage;readonly Text[] codexName=new Text[5],codexDetail=new Text[5],codexStatus=new Text[5];readonly GameObject[] codexRows=new GameObject[5];Text modeSelect,difficultySelect,rankingBody,rankingHint,statsDary,statsRun,fpsLabel,fpsText;
        // A separate dossier overlay, leaving the existing codex tabs and save contracts intact.
        GameObject specimenCard;BestiaryPreview specimenPreview;Text specimenName,specimenRole,specimenAttack,specimenWeak,specimenTactic,specimenMastery,specimenLegend,specimenBack,specimenLeft,specimenRight,specimenMarks;RawImage specimenImage;Image specimenProgress;RectTransform specimenTrack;int specimenIndex=-1;bool specimenTall;
        readonly Button[] specimenLinks=new Button[5];
        Text ultimateStatus,ultimateCaption,heroPowerDetail,bellCaption,bellDesktop,archiveText;Image ultimateButton,bellButton;int lastPowerKey=-1,lastBellKey=-1;bool fpsEnabled;float fpsWindow;int fpsFrames,measuredFps; Text aimText,guardText,shopBalance,stageText,assistLabel,prologueButton,darknessText; readonly Text[] shopRows=new Text[EmberProfile.ShopItems],shopPrices=new Text[EmberProfile.ShopItems]; readonly Button[] shopBuy=new Button[EmberProfile.ShopItems]; int lastStageKey=-1;float stageUntil,checkpointUntil,loreUntil;int lastLore=-1;
        TacticalMap minimap;Text minimapSetting;CaptionBox minimapBox;Vector2 mapLayoutSize;
        Text[][] settingsPages;
        readonly Text[] settingsTabs=new Text[5];
        Text echoSummary,echoStatus,echoCopy,echoPaste,echoUndo,echoConfirm,echoCancel;
        EchoArchive pendingEcho;
        Text bellVoice,verse,verseName;
        Image verseCard;
        readonly Text[] sealMarkers=new Text[3];
        int previousVerse=-1;
        Vector2 captionArea,captionThumbPosition;RectTransform captionThumb;int captionLayout=-2;bool captionsFit;
        static readonly string[] bellDialogue={"Słyszysz dzwon? Nie liczy godzin. Liczy tych, którzy jeszcze oddychają.","A jednak bije dwa razy. Przecież nikogo tu ze mną nie ma.","Pod katedrą śpi morze. Zostawiono mi klucz. Tobie zostawiono wybór.","Weź moją tarczę. Tylko nie patrz, czyja twarz jest po drugiej stronie.","Wypuściłeś moje dzieci. Dawno już nie polowały w świetle.","To nie jest echo. Pod kamieniem ktoś oddycha razem ze mną.","Tak długo dzwoniłem, aż wreszcie nauczyłeś się otwierać drzwi.","Nie ma żadnych drzwi. To ja jestem przejściem."};
        static readonly string[] bellSpeakers={"DZWONNIK","STRAŻNIK ISKRY","DZWONNIK","DZWONNIK","MATKA GŁĘBI","STRAŻNIK ISKRY","DZWONNIK","STRAŻNIK ISKRY"};
        static readonly string[] bellTitles={"I    /   Puste wieże","II   /   Głosy w krypcie","III  /   Srebrna tarcza","IV  /   Sześć par skrzydeł","V   /   Przejście"};
        static readonly string[] bellRecords={
            "Wszystkie dzwony zdjęto sto lat temu. Jeden wciąż bije.",
            "Pod posadzką jest morze. Pod morzem stoi druga katedra.",
            "Na odwrocie tarczy ktoś wyrył twoją twarz. Jako dziecko.",
            "Ostrza wróciły do gniazda. Wołały cię po imieniu.",
            "Wrota nie miały zamka. Miały puls. Twój."};
        static readonly string[] LoreTitles={"VI / Rana świata","VII / Ostatnie słońce","VIII / Obserwatorzy","IX / Cena paktu","X / Imiona zatopionych","XI / Odwrócona pieczęć","XII / Rytm","XIII / Serce kamienia","XIV / Wygasłe gwiazdy","XV / Polegli","XVI / Dzwon","XVII / Krawędź"};
        static readonly string[] LoreRecords={"Miasto zbudowano nad raną świata; kamień ją zasłaniał.","Iskra jest wspomnieniem słońca, którego już nie ma.","Obserwatorzy nie mają oczu. Widzą przez twoje cienie.","Każdy pakt ma cenę. Otchłań zacznie ją pobierać.","Morze wypowiada imiona zatopionych podczas snu.","To nie my uwięziliśmy Otchłań.","Słyszysz ten rytm? To otchłań liczy twoje kroki. Każdy zabity cień powraca, lecz nie zawsze należy już do ciebie.","Pod kamieniem bije serce. Im ciszej bije, tym bliżej jest przebudzenie.","Gwiazdy gasną w kolejności, w jakiej wypowiedziano twoje imię.","Nie licz poległych. Otchłań pamięta każdego, kto patrzył w jej stronę.","To nie dzwon obudził bogów. On tylko przypomina im, że nadal tu jesteśmy.","Na krawędzi świata nawet cień boi się zrobić kolejny krok."};
        static readonly string[] bellKeys={"PROLOG","ZNAJDŹ OKO","WEŹ TARCZĘ","WEŹ OSTRZA","OBIE DROGI"};
        Text capSetting,introSetting,sanitySetting,sanityText,hdrSetting,nativeSetting,aaSetting,arenaStyleSetting;Image sanityPanel,sanityFill;int lastSanityKey=-1;
        int optionPage,frameCap;
        Text sigilPage,redraw,heroShortcut,pactSwitch,perkSubtitle;
        readonly Text[] pactButtons=new Text[3];
        public bool PactMode{get;private set;}
        int forgePage;
        float riskUntil,bonusUntil;int lastBonus;
        public void MarkBonus(int points){lastBonus=points;bonusUntil=game.GameTime+1.6f;lastFlow=-1;}
        readonly string[] runeNames={"PROROK","ISKROWNIK","KRWAWNIK"};
        readonly string[] runeHints={"Dwa przelosowania darów zamiast jednego.","Po klejnocie: 1,65 s na salwę z +4 ostrzami.","Klejnot pod presją przywraca 4 PŻ."};
        public void RiskPickup(){riskUntil=game.GameTime+.8f;}
        bool confirmRefund;
        Text refund;
        int previousXp=-1,previousDash=-1,counterHeal;public void MarkCounterHeal(int healed){counterHeal=Mathf.Max(0,healed);previousDash=-99;}
        bool previousDashTouch;
        string previousPhase;
        Sprite plate,deckFrame,menuButtonFace;
        Text stateKicker,menuFooter,modeHeading,difficultyHeading,menuTitle,guideLink,optionsLink,detailBack,settingsHeading,heroPassive,heroFunds;
        Image mainSidebar,mainArt,heroEmblem;
        readonly RectTransform[] mainNodes=new RectTransform[EditorialUi.MainCount];
        GameObject progressionCard;Text progressionShortcut,trainingBack,shopBack;bool progressionReturn,progressionTall,progressionLayoutReady;
        readonly RectTransform[] progressionNodes=new RectTransform[EditorialUi.ProgressionCount];
        readonly Text[] progressionLabels=new Text[EditorialUi.ProgressionCount];
        readonly Text[] heroRoster=new Text[HeroRules.Count],heroRosterState=new Text[HeroRules.Count],heroStats=new Text[4],heroStatNames=new Text[4];
        readonly Image[] heroMarks=new Image[HeroRules.Count];
        readonly Sprite[] heroSigils=new Sprite[HeroRules.Count];
        readonly Color[] heroColors={new Color(.84f,.67f,.46f),new Color(.64f,.71f,.89f),new Color(1,.36f,.15f),new Color(.63f,.83f,.83f),new Color(.92f,.37f,.54f),new Color(.73f,.57f,.98f),new Color(.75f,.91f,.38f)};
        bool mainTall,mainLayoutReady,heroTall,heroLayoutReady,detailTall,detailLayoutReady,optionsVerified;
        Text[][] settingLabels;
        bool optionsOpen;
        Text heroTitle,heroBack; bool heroFromWorkshop;

        Sprite touchDisc,chargeRim,pressFrame;
        readonly Image[] actionRims=new Image[EditorialUi.TouchCount];
        Text autoCaption;
        Image autoButton;
        int autoState=-1;
        const int DamageSlots=12;
        readonly Text[] damageNumbers=new Text[DamageSlots];
        readonly Vector3[] damagePositions=new Vector3[DamageSlots];
        readonly float[] damageUntil=new float[DamageSlots],damageTotals=new float[DamageSlots],damageLast=new float[DamageSlots];
        readonly int[] damageOwner=new int[DamageSlots];
        readonly bool[] damageCritical=new bool[DamageSlots];
        int damageCursor;
        void SetupDamageNumbers(){
            for(int i=0;i<DamageSlots;i++){
                var label=damageNumbers[i]=Label(safeRoot,"",16,Color.white,Vector2.zero,new Vector2(68,25));
                label.gameObject.name="Damage number "+i;label.fontStyle=FontStyle.Bold;
                var outline=label.gameObject.AddComponent<Outline>();outline.effectColor=new Color(0,0,0,.95f);outline.effectDistance=new Vector2(1,-1);
                label.gameObject.SetActive(false);
            }
        }
        public void ShowDamage(int owner,Vector3 position,float amount,bool critical){
            if(!game.Playing||!(amount>0)||float.IsInfinity(amount)||damageNumbers[0]==null)return;
            float now=Time.unscaledTime;int slot=-1;
            for(int i=0;i<DamageSlots;i++)if(damageUntil[i]>now&&damageOwner[i]==owner&&now-damageLast[i]<.18f&&(damagePositions[i]-position).sqrMagnitude<9){slot=i;break;}
            if(slot<0){for(int i=0;i<DamageSlots;i++)if(damageUntil[i]<=now){slot=i;break;}}
            if(slot<0){slot=damageCursor;damageCursor=(damageCursor+1)%DamageSlots;}
            bool combine=damageUntil[slot]>now&&damageOwner[slot]==owner&&now-damageLast[slot]<.18f&&(damagePositions[slot]-position).sqrMagnitude<9;
            damageTotals[slot]=(combine?damageTotals[slot]:0)+amount;damageCritical[slot]=critical||(combine&&damageCritical[slot]);
            damageOwner[slot]=owner;damagePositions[slot]=position;damageLast[slot]=now;damageUntil[slot]=now+.65f;
            damageNumbers[slot].text=DamageNumberRules.Display(damageTotals[slot]);
        }
        void UpdateDamageNumbers(){
            if(damageNumbers[0]==null)return;float now=Time.unscaledTime;var view=game.Player.View;
            for(int i=0;i<DamageSlots;i++){
                var label=damageNumbers[i];float left=damageUntil[i]-now;
                bool visible=game.Playing&&left>0&&view;Vector3 v=visible?view.WorldToViewportPoint(damagePositions[i]):Vector3.zero;
                visible=visible&&v.z>0&&v.x>.03f&&v.x<.97f&&v.y>.10f&&v.y<.90f;
                if(label.gameObject.activeSelf!=visible)label.gameObject.SetActive(visible);if(!visible)continue;
                if(RectTransformUtility.ScreenPointToLocalPointInRectangle(safeRoot,new Vector2(v.x*Screen.width,v.y*Screen.height),null,out var point)){
                                        point+=Vector2.up*(game.Player.ReduceMotion?0:(1-left/.65f)*22f);
                    // Keep the small damage number above the critical banner instead
                    // of drawing it directly over the text or the centre reticle.
                    if(criticalCaption&&criticalCaption.gameObject.activeSelf&&Mathf.Abs(point.x)<122&&point.y>5&&point.y<59)point.y=62;
                    if(Mathf.Abs(point.x)<35&&Mathf.Abs(point.y)<20)point.y=24;
                    label.rectTransform.anchoredPosition=point;
                    var tint=damageCritical[i]?new Color(1,.79f,.30f):new Color(.97f,.96f,.86f);tint.a=Mathf.Clamp01(left/.20f);label.color=tint;
                }
            }
        }
        void ClearDamageNumbers(){for(int i=0;i<DamageSlots;i++){damageUntil[i]=0;if(damageNumbers[i])damageNumbers[i].gameObject.SetActive(false);}}
        public float SmokeDamageTotal(){float total=0;for(int i=0;i<DamageSlots;i++)if(damageUntil[i]>Time.unscaledTime)total+=damageTotals[i];return total;}
        RectTransform timerNode,bestNode,powerNode,relicNode,stageNode,ultimateNode;

        bool menuDeckSafeAreasVerified;
        readonly System.Collections.Generic.List<RectTransform> deckTargets=new System.Collections.Generic.List<RectTransform>();
        readonly System.Collections.Generic.List<Text> deckTexts=new System.Collections.Generic.List<Text>();
        static readonly Vector2 Mid=new Vector2(.5f,.5f);

        public void Setup(GameLoopManager owner,RetroAssets a,PlayerController player)
        {
            game=owner;assets=a;
            canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=10;gameObject.AddComponent<GraphicRaycaster>();
            scaler=gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(960,540);scaler.matchWidthOrHeight=MobileDisplayRules.WidthMatch(Screen.width,Screen.height)?0:1;
            var area=new GameObject("Safe gameplay area",typeof(RectTransform));area.transform.SetParent(transform,false);safeRoot=area.GetComponent<RectTransform>();ApplySafeArea();
            for(int i=0;i<glyphs.Length;i++)glyphs[i]=MakeGlyph(i);
            plate=MakePlate();
            deckFrame=MakeDeckFrame();menuButtonFace=MakeMenuFace();touchDisc=MakeActionDisc();pressFrame=MakeActionDisc(true);chargeRim=MakeChargeBar();
            damageTexture=new Texture2D(96,96,TextureFormat.RGBA32,false);
            var vignettePixels=new Color32[96*96];
            for(int y=0;y<96;y++)for(int x=0;x<96;x++){
                float dx=(x-47.5f)/47.5f,dy=(y-47.5f)/47.5f;
                float edge=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dy))-.42f)/.58f));
                vignettePixels[y*96+x]=new Color32(255,255,255,(byte)(255*edge));
            }
            damageTexture.SetPixels32(vignettePixels);damageTexture.Apply(false,true);
            damageSprite=Sprite.Create(damageTexture,new Rect(0,0,96,96),Mid);
            damageVignette=Panel(safeRoot,"Damage edge",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,Color.clear);
            damageVignette.sprite=damageSprite;damageVignette.raycastTarget=false;SetupDamageNumbers();
            fpsEnabled=!game.SmokeMode&&PlayerPrefs.GetInt("emberarena.showfps",0)!=0;fpsLabel=Label(safeRoot,"",11,Ice,new Vector2(0,0),new Vector2(248,19));fpsLabel.rectTransform.anchorMin=fpsLabel.rectTransform.anchorMax=new Vector2(.5f,0);fpsLabel.rectTransform.anchoredPosition=new Vector2(0,14);fpsLabel.raycastTarget=false;fpsLabel.gameObject.SetActive(fpsEnabled);
            archiveText=Label(safeRoot,"",12,Gold,Vector2.zero,new Vector2(188,37));archiveText.rectTransform.anchorMin=archiveText.rectTransform.anchorMax=new Vector2(.5f,0);archiveText.rectTransform.anchoredPosition=new Vector2(0,53);archiveText.raycastTarget=false;archiveText.gameObject.SetActive(false);
            var hpPanel=healthPanel=Panel(safeRoot,"Vitality",new Vector2(1,1),new Vector2(1,1),new Vector2(-113,-28),new Vector2(195,38),new Color(.025f,.012f,.02f,.9f));
            hpPanel.raycastTarget=false;hpPanel.sprite=plate;
            healthText=Label(hpPanel.transform,"PŻ 100 / 100",14,ivory,new Vector2(0,6),new Vector2(184,20));healthText.raycastTarget=false;
            var hpRail=Panel(hpPanel.transform,"Vitality track",Mid,Mid,new Vector2(0,-11),new Vector2(174,6),new Color(.17f,.08f,.1f));hpRail.raycastTarget=false;
            rallyFill=Panel(hpRail.transform,"Recoverable vitality",Vector2.zero,new Vector2(0,1),Vector2.zero,Vector2.zero,ivory);rallyFill.rectTransform.pivot=new Vector2(0,.5f);rallyFill.raycastTarget=false;
            rallyTimer=Panel(hpRail.transform,"Counterattack time",new Vector2(0,1),new Vector2(0,1),new Vector2(0,3),Vector2.zero,ivory);
            rallyTimer.rectTransform.pivot=new Vector2(0,.5f);rallyTimer.raycastTarget=false;
            rallyTimer.gameObject.SetActive(false);
            healthFill=Panel(hpRail.transform,"Vitality fill",Vector2.zero,new Vector2(0,1),Vector2.zero,Vector2.zero,Gold);
            healthFill.rectTransform.pivot=new Vector2(0,.5f);healthFill.raycastTarget=false;
            sanityPanel=Panel(safeRoot,"Sanity",new Vector2(1,1),new Vector2(1,1),new Vector2(-113,-SanityHudLayout.SanityY(false)),new Vector2(195,SanityHudLayout.SanityHeight),new Color(.045f,.025f,.075f,.9f));
            sanityPanel.raycastTarget=false;sanityPanel.sprite=plate;
            sanityText=Label(sanityPanel.transform,"POCZYTALNOŚĆ 100%",11,Ice,new Vector2(0,3),new Vector2(188,26));sanityText.raycastTarget=false;
            var sanityRail=Panel(sanityPanel.transform,"Sanity track",Mid,Mid,new Vector2(0,-14),new Vector2(174,4),Slate);sanityRail.raycastTarget=false;
            sanityFill=Panel(sanityRail.transform,"Sanity fill",Vector2.zero,new Vector2(0,1),Vector2.zero,Vector2.zero,Ice);
            sanityFill.rectTransform.pivot=new Vector2(0,.5f);sanityFill.raycastTarget=false;
            var timer=Panel(safeRoot,"Clock",new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-29),new Vector2(224,40),new Color(.01f,.009f,.009f,.40f));timer.raycastTarget=false;
            timer.sprite=plate;timerNode=timer.rectTransform;
            // Keep the millisecond clock on its own canvas so each digit swap
            // doesn't invalidate the geometry of the entire control layer.
            timer.gameObject.AddComponent<Canvas>();
            Digits(timer.transform,clock,new Vector2(2,0),31,11);
            var high=Panel(safeRoot,"Best",new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-75),new Vector2(208,22),new Color(.01f,.009f,.009f,.28f));high.raycastTarget=false;bestNode=high.rectTransform;
            Label(high.transform,"REKORD",10,ivory,new Vector2(-72,0),new Vector2(60,25));
            Digits(high.transform,best,new Vector2(28,0),18,9);
            for(int i=0;i<4;i++){reticle[i]=Panel(safeRoot,"Aim ray "+i,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,i<2?new Vector2(6,2):new Vector2(2,6),ivory);reticle[i].raycastTarget=false;}
            Panel(safeRoot,"Aim dot",new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(2,2),ivory).raycastTarget=false;
            var bottom=new Vector2(.5f,0);
            verseCard=Panel(safeRoot,"Głosy zza przypływu",bottom,bottom,new Vector2(0,120),new Vector2(326,80),new Color(.013f,.009f,.028f,.88f));
            verseCard.sprite=plate;verseCard.raycastTarget=false;
            verseName=Label(verseCard.transform,"",11,Gold,new Vector2(0,29),new Vector2(310,16));
            verse=Label(verseCard.transform,"",14,ivory,new Vector2(0,-9),new Vector2(312,56));
            verse.resizeTextForBestFit=true;verse.resizeTextMinSize=9;verse.resizeTextMaxSize=14;
            verseName.raycastTarget=verse.raycastTarget=false;verseCard.gameObject.SetActive(false);
            for(int i=0;i<3;i++){
                var marker=sealMarkers[i]=Label(safeRoot,"^",20,i==0?new Color(.94f,.66f,1):i==1?Ice:Gold,Vector2.zero,new Vector2(24,22));
                marker.raycastTarget=false;marker.gameObject.SetActive(false);
            }
            // Four diagonal rays form a separate critical marker, without moving or hiding the aim point.
            for(int i=0;i<4;i++){
                float angle=(45+i*90)*Mathf.Deg2Rad;var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                criticalMarker[i]=Panel(safeRoot,"Critical ray "+i,Mid,Mid,direction*15,new Vector2(13,3),Gold);
                criticalMarker[i].rectTransform.localRotation=Quaternion.Euler(0,0,45+i*90);criticalMarker[i].raycastTarget=false;criticalMarker[i].gameObject.SetActive(false);
            }
            criticalCaption=Label(safeRoot,"SŁABY PUNKT",14,Gold,new Vector2(0,32),new Vector2(168,22));criticalCaption.raycastTarget=false;
            var critShadow=criticalCaption.gameObject.AddComponent<Shadow>();critShadow.effectColor=new Color(0,0,0,.95f);critShadow.effectDistance=new Vector2(1,-2);criticalCaption.gameObject.SetActive(false);

                        focusRail=Panel(safeRoot,"Focus readiness",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-18),new Vector2(44,4),new Color(.03f,.03f,.04f,.73f));focusRail.raycastTarget=false;
            focusFill=Panel(focusRail.transform,"Ready fill",new Vector2(0,0),new Vector2(0,1),Vector2.zero,Vector2.zero,ivory);focusFill.rectTransform.pivot=new Vector2(0,.5f);focusFill.raycastTarget=false;focusRail.gameObject.SetActive(false);
            gemFeedback=Panel(safeRoot,"Gem feedback",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-29),new Vector2(36,3),new Color(.2f,1,.65f,0));gemFeedback.raycastTarget=false;
            var progress=Panel(safeRoot,"Power progression",new Vector2(0,1),new Vector2(0,1),new Vector2(114,-47),new Vector2(204,45),new Color(.018f,.012f,.013f,.68f));progress.raycastTarget=false;powerNode=progress.rectTransform;
            progressLabel=Label(progress.transform,"",14,ivory,new Vector2(0,4),new Vector2(198,34));
            var rail=Panel(progress.transform,"Power track",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-17),new Vector2(180,3),new Color(.18f,.12f,.10f));rail.raycastTarget=false;
            progressFill=Panel(rail.transform,"Power fill",new Vector2(0,0),new Vector2(0,1),Vector2.zero,Vector2.zero,new Color(1,.48f,.10f));progressFill.rectTransform.pivot=new Vector2(0,.5f);progressFill.raycastTarget=false;
            var relicStatus=Panel(safeRoot,"Relic status",new Vector2(0,1),new Vector2(0,1),new Vector2(114,-111),new Vector2(204,36),new Color(.018f,.012f,.013f,.52f));relicStatus.raycastTarget=false;relicNode=relicStatus.rectTransform;
            relicText=Label(relicStatus.transform,"",12,new Color(.63f,.91f,.81f),Vector2.zero,new Vector2(198,34));
            bossRail=Panel(safeRoot,"Boss bar",new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-120),new Vector2(248,7),new Color(.09f,.04f,.14f));bossRail.raycastTarget=false;
            bossTrail=Panel(bossRail.transform,"Recent damage",new Vector2(0,0),new Vector2(0,1),Vector2.zero,Vector2.zero,Gold);
            bossTrail.rectTransform.pivot=new Vector2(0,.5f);bossTrail.raycastTarget=false;
            bossFill=Panel(bossRail.transform,"Boss health",new Vector2(0,0),new Vector2(0,1),Vector2.zero,Vector2.zero,new Color(.65f,.2f,.98f));bossFill.rectTransform.pivot=new Vector2(0,.5f);bossFill.raycastTarget=false;
            bossText=Label(bossRail.transform,"STRAŻNIK ZASŁONY",12,new Color(.83f,.63f,1),new Vector2(0,15),new Vector2(250,22));bossRail.gameObject.SetActive(false);
            combatScore=Label(safeRoot,"",15,ivory,new Vector2(0,0),new Vector2(240,SanityHudLayout.ScoreHeight));combatScore.rectTransform.anchorMin=combatScore.rectTransform.anchorMax=new Vector2(1,1);combatScore.rectTransform.anchoredPosition=new Vector2(-126,-SanityHudLayout.ScoreY(false));
            edgeWarning=Label(safeRoot,"",17,new Color(1,.34f,.12f),Vector2.zero,new Vector2(340,34));edgeWarning.rectTransform.anchorMin=edgeWarning.rectTransform.anchorMax=new Vector2(.5f,0);edgeWarning.rectTransform.anchoredPosition=new Vector2(0,50);edgeWarning.fontStyle=FontStyle.Bold;
            modeLabel=Label(safeRoot,"",13,new Color(.95f,.77f,.46f),Vector2.zero,new Vector2(220,28));modeLabel.rectTransform.anchorMin=modeLabel.rectTransform.anchorMax=new Vector2(0,1);modeLabel.rectTransform.anchoredPosition=new Vector2(121,-151);
            threatLabel=Label(safeRoot,"",18,new Color(1,.52f,.22f),Vector2.zero,new Vector2(340,30));threatLabel.rectTransform.anchorMin=threatLabel.rectTransform.anchorMax=new Vector2(.5f,1);threatLabel.rectTransform.anchoredPosition=new Vector2(0,-154);threatLabel.fontStyle=FontStyle.Bold;
            eventCard=Panel(safeRoot,"Arena event",new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-207),new Vector2(300,45),new Color(.035f,.023f,.038f,.88f));
            eventCard.sprite=plate;eventCard.raycastTarget=false;
            eventText=Label(eventCard.transform,"",13,Gold,new Vector2(0,4),new Vector2(288,32));eventText.raycastTarget=false;
            var eventRail=Panel(eventCard.transform,"Event time",Mid,Mid,new Vector2(0,-18),new Vector2(270,3),Slate);eventRail.raycastTarget=false;
            eventFill=Panel(eventRail.transform,"Remaining time",new Vector2(0,0),new Vector2(0,1),Vector2.zero,Vector2.zero,Gold);
            eventFill.rectTransform.pivot=new Vector2(0,.5f);eventFill.raycastTarget=false;
            eventCard.gameObject.SetActive(false);
            var stagePanel=Panel(safeRoot,"Run objective",new Vector2(0,1),new Vector2(0,1),new Vector2(114,-221),new Vector2(204,53),new Color(.018f,.012f,.013f,.60f));
            stagePanel.sprite=plate;stagePanel.raycastTarget=false;stageNode=stagePanel.rectTransform;
            stageText=Label(stagePanel.transform,"",12,Ice,Vector2.zero,new Vector2(196,50));stageText.raycastTarget=false;
            var powerPanel=Panel(safeRoot,"Ultimate meter",new Vector2(0,1),new Vector2(0,1),new Vector2(114,-287),new Vector2(204,38),new Color(.018f,.012f,.013f,.55f));powerPanel.raycastTarget=false;powerPanel.sprite=plate;ultimateNode=powerPanel.rectTransform;
            ultimateStatus=Label(powerPanel.transform,"",12,Ice,Vector2.zero,new Vector2(194,35));powerPanel.gameObject.SetActive(false);
            assistLabel=Label(safeRoot,"ASYSTA",11,Ice,new Vector2(0,-39),new Vector2(100,16));assistLabel.raycastTarget=false;assistLabel.gameObject.SetActive(false);
            progress.sprite=relicStatus.sprite=high.sprite=plate;
            dashFill=Panel(modeLabel.transform,"Odnowienie uniku",Mid,Mid,new Vector2(-85,-46),new Vector2(170,4),Ice);
            dashFill.rectTransform.pivot=new Vector2(0,.5f);dashFill.raycastTarget=false;
            stepState=Label(modeLabel.transform,"",14,Ice,new Vector2(0,-29),new Vector2(220,22));
            comboBar=Panel(combatScore.transform,"Czas serii",Mid,Mid,new Vector2(-75,-25),Vector2.zero,Gold);
            comboBar.rectTransform.pivot=new Vector2(0,.5f);comboBar.raycastTarget=false;
            runXp=Label(combatScore.transform,"",14,Ice,new Vector2(0,-42),new Vector2(238,22));
            phaseLabel=Label(bossRail.transform,"",14,Gold,new Vector2(0,-15),new Vector2(330,26));
            threatLabel.rectTransform.anchoredPosition=new Vector2(0,-165);
            arrow=Panel(safeRoot,"Kierunek ataku",Mid,Mid,Vector2.zero,new Vector2(52,23),Gold);
            arrow.sprite=Emblem(6);arrow.raycastTarget=false;arrow.gameObject.SetActive(false);
            foreach(var text in new[]{modeLabel,runXp,stepState,threatLabel,phaseLabel,edgeWarning,combatScore}){
                var shadow=text.gameObject.AddComponent<Shadow>();shadow.effectDistance=new Vector2(1,-2);shadow.effectColor=new Color(0,0,0,.96f);
            }
            touch=new GameObject("Touch controls",typeof(RectTransform),typeof(CanvasGroup));touchGroup=touch.GetComponent<CanvasGroup>();touch.transform.SetParent(safeRoot,false);RetroRenderer.Stretch(touch.GetComponent<RectTransform>());
            moveZone=DragZone(touch.transform,"RUCH",new Vector2(0,0),new Vector2(.47f,.68f),MobileHoldTrigger.Kind.Move,player,new Color(.3f,.6f,.7f,.012f));
            captionThumb=moveZone.GetComponent<MobileHoldTrigger>().ThumbBase;
            lookZone=DragZone(touch.transform,"KAMERA",new Vector2(.47f,0),new Vector2(1,.68f),MobileHoldTrigger.Kind.Look,player,new Color(.3f,.6f,.7f,.008f));
            ButtonZone(touch.transform,"ATAK",new Vector2(EditorialUi.TouchX(0,0),EditorialUi.TouchY(0)),new Vector2(EditorialUi.TouchWidth(0),EditorialUi.TouchHeight(0)),MobileHoldTrigger.Kind.Fire,player);
            ButtonZone(touch.transform,"MOC",new Vector2(EditorialUi.TouchX(1,0),EditorialUi.TouchY(1)),new Vector2(EditorialUi.TouchWidth(1),EditorialUi.TouchHeight(1)),MobileHoldTrigger.Kind.Homing,player);
            ButtonZone(touch.transform,"SKOK",new Vector2(EditorialUi.TouchX(2,0),EditorialUi.TouchY(2)),new Vector2(EditorialUi.TouchWidth(2),EditorialUi.TouchHeight(2)),MobileHoldTrigger.Kind.Jump,player);
            ButtonZone(touch.transform,"BROŃ",new Vector2(EditorialUi.TouchX(3,0),EditorialUi.TouchY(3)),new Vector2(EditorialUi.TouchWidth(3),EditorialUi.TouchHeight(3)),MobileHoldTrigger.Kind.Mode,player);
            ButtonZone(touch.transform,"UNIK",new Vector2(EditorialUi.TouchX(4,0),EditorialUi.TouchY(4)),new Vector2(EditorialUi.TouchWidth(4),EditorialUi.TouchHeight(4)),MobileHoldTrigger.Kind.Dash,player);
            ButtonZone(touch.transform,"II",new Vector2(EditorialUi.TouchX(5,0),EditorialUi.TouchY(5)),new Vector2(EditorialUi.TouchWidth(5),EditorialUi.TouchHeight(5)),MobileHoldTrigger.Kind.Pause,player);
            ButtonZone(touch.transform,"ULT",new Vector2(EditorialUi.TouchX(6,0),EditorialUi.TouchY(6)),new Vector2(EditorialUi.TouchWidth(6),EditorialUi.TouchHeight(6)),MobileHoldTrigger.Kind.Ultimate,player);
            ButtonZone(touch.transform,"DZWON",new Vector2(EditorialUi.TouchX(7,0),EditorialUi.TouchY(7)),new Vector2(EditorialUi.TouchWidth(7),EditorialUi.TouchHeight(7)),MobileHoldTrigger.Kind.CombatBell,player);
            ButtonZone(touch.transform,"AUTO",new Vector2(EditorialUi.TouchX(8,0),EditorialUi.TouchY(8)),new Vector2(EditorialUi.TouchWidth(8),EditorialUi.TouchHeight(8)),MobileHoldTrigger.Kind.AutoFire,player);
            bellDesktop=Label(safeRoot,"[B] DZWON 0%",14,Gold,Vector2.zero,new Vector2(206,34));bellDesktop.rectTransform.anchorMin=bellDesktop.rectTransform.anchorMax=Vector2.zero;bellDesktop.rectTransform.anchoredPosition=new Vector2(112,29);bellDesktop.raycastTarget=false;
            var mapObject=new GameObject("Taktyczna mapa areny R24",typeof(RectTransform),typeof(TacticalMap));minimap=mapObject.GetComponent<TacticalMap>();minimap.Setup(game,safeRoot);minimap.SetUserEnabled(game.SmokeMode||PlayerPrefs.GetInt("emberarena.minimap",1)!=0);
            Canvas.ForceUpdateCanvases();ApplyTouchLayout();SetTouch(player.TouchMode);
            var safeMenu=new GameObject("Safe menus",typeof(RectTransform));safeMenu.transform.SetParent(transform,false);menuRoot=safeMenu.GetComponent<RectTransform>();SetSafeRoot(menuRoot,Screen.safeArea,new Vector2Int(Screen.width,Screen.height));
            overlay=new GameObject("State screen",typeof(RectTransform),typeof(Image));
            overlay.transform.SetParent(menuRoot,false);RetroRenderer.Stretch(overlay.GetComponent<RectTransform>());
            overlay.GetComponent<Image>().color=new Color(.012f,.008f,.026f,.27f);
            deathWash=Panel(overlay.transform,"Death transition",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,Color.clear);
            deathWash.raycastTarget=false;deathWash.gameObject.SetActive(false);
            // The lobby is an editorial two-pane navigation screen, not a row
            // of modal choices. Portrait stacks the same controls vertically.
            var menu=Panel(overlay.transform,"Ember threshold",Mid,Mid,Vector2.zero,new Vector2(770,496),Color.white);
            menuCard=menu.gameObject;DressDeck(menu);
            mainSidebar=Panel(menu.transform,"Navigation surface",Mid,Mid,Vector2.zero,Vector2.zero,new Color(.025f,.018f,.018f,.98f));mainSidebar.raycastTarget=false;
            mainArt=Panel(menu.transform,"Ritual seal field",Mid,Mid,Vector2.zero,Vector2.zero,new Color(.17f,.07f,.035f,.46f));mainArt.raycastTarget=false;mainArt.sprite=MakeRitualField();
            stateKicker=MainText(EditorialUi.Kicker,"WROTA / 01",12,Gold,true);menuTitle=MainText(EditorialUi.Title,"EMBER ABYSS",28,ivory,true);
            crest=Panel(menu.transform,"Pieczęć",Mid,Mid,Vector2.zero,new Vector2(84,84),Gold);crest.sprite=MakeSeal();crest.raycastTarget=false;mainNodes[EditorialUi.Crest]=crest.rectTransform;
            recordLabel=MainText(EditorialUi.Record,"",13,Gold,true);
            reason=MainText(EditorialUi.Reason,"",16,ivory,false);reason.alignment=TextAnchor.MiddleCenter;
            account=MainText(EditorialUi.Account,"",16,Ice,true);
            var xpRail=Panel(menu.transform,"Progress",Mid,Mid,Vector2.zero,new Vector2(440,4),Slate);xpRail.raycastTarget=false;mainNodes[EditorialUi.Progress]=xpRail.rectTransform;
            expFill=Panel(xpRail.transform,"Postęp postaci",new Vector2(0,0),new Vector2(0,1),Vector2.zero,Vector2.zero,Ice);expFill.rectTransform.pivot=new Vector2(0,.5f);expFill.raycastTarget=false;
            actionLabel=MainButton(EditorialUi.Start,"WEJDŹ DO OTCHŁANI",Gold,Ink,game.BeginOrRestart,23,false);
            modeHeading=MainText(EditorialUi.ModeHeading,"TRYB PRÓBY",11,ivory,true);
            difficultyHeading=MainText(EditorialUi.DifficultyHeading,"TRUDNOŚĆ",11,ivory,true);
            modeSelect=MainButton(EditorialUi.Mode,"TRYB",Slate,Ice,()=>{if(game.SetRunOptions((game.SelectedMode+1)%RunOptions.ModeCount,game.SelectedDifficulty))RefreshRunOptions(true);},17,false);
            difficultySelect=MainButton(EditorialUi.Difficulty,"TRUDNOŚĆ",Slate,Gold,()=>{if(game.SelectedMode==RunOptions.Campaign){int count=Mathf.Min(CampaignCatalog.Count,game.Profile.campaign.Completed+1);if(game.SelectCampaignMission((game.SelectedCampaignMission+1)%count))RefreshRunOptions(true);}else if(game.SetRunOptions(game.SelectedMode,(game.SelectedDifficulty+1)%3))RefreshRunOptions(true);},17,false);
            skillLink=MainButton(EditorialUi.Shop,"KUŹNIA",Slate,ivory,()=>{if(game.AtRest)OpenWorkshop();else game.Retire();},16,true);
            heroShortcut=MainButton(EditorialUi.Heroes,"KULT BOHATERÓW",Slate,ivory,OpenHeroes,16,true);
            guideLink=MainButton(EditorialUi.Guide,"PORADNIK",Slate,ivory,()=>ShowDetails(1),15,true);
            prologueButton=MainButton(EditorialUi.Prologue,"PROLOG",Slate,ivory,()=>{if(game.Paused)OpenRunStats();else if(game.MainMenu&&game.SelectedMode!=RunOptions.Campaign)game.ReplayPrologue();else OpenRanking();},16,true);
            optionsLink=MainButton(EditorialUi.Options,"USTAWIENIA",Slate,ivory,()=>ShowDetails(2),16,true);
            progressionShortcut=MainButton(EditorialUi.Progression,"ROZWÓJ / CELE",Slate,Ice,OpenProgression,16,true);
            menuFooter=MainText(EditorialUi.Footer,"PRZETRWAJ / ZDOBYWAJ DARY / WRÓĆ SILNIEJSZY",12,new Color(.75f,.67f,.61f),true);
            menuFooter.alignment=TextAnchor.MiddleLeft;
            BuildTraining();BuildWorkshop();BuildRanking();BuildRunStats();BuildCodex();BuildHeroes();BuildProgression();
            foreach(var card in new[]{trainingCard,shopCard,rankingCard,statsCard,codexCard,heroCard,progressionCard})DressDeck(card.GetComponent<Image>());
            RefreshAccount();
            detailCard=Panel(overlay.transform,"Detail deck",new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(680,490),Color.white).gameObject;
            DressDeck(detailCard.GetComponent<Image>());
            detailTitle=Label(detailCard.transform,"ARSENAŁ",29,copper,new Vector2(0,196),new Vector2(650,48));detailTitle.fontStyle=FontStyle.Bold;
            detailBody=Label(detailCard.transform,"",17,ivory,new Vector2(0,18),new Vector2(610,225));
            detailBack=MenuButton(detailCard.transform,"WRÓĆ",new Vector2(0,-223),new Vector2(230,43),new Color(.16f,.12f,.18f),ivory,()=>{detailCard.SetActive(false);menuCard.SetActive(true);});
            qualityText=MenuButton(detailCard.transform,"JAKOŚĆ GRAFIKI",new Vector2(-153,68),new Vector2(288,36),new Color(.15f,.12f,.18f),ivory,ChangeQuality);
            volumeText=MenuButton(detailCard.transform,"DŹWIĘK",new Vector2(153,68),new Vector2(288,36),new Color(.15f,.12f,.18f),ivory,ChangeVolume);
            sensitivityText=MenuButton(detailCard.transform,"CZUŁOŚĆ",new Vector2(-153,25),new Vector2(288,36),new Color(.15f,.12f,.18f),ivory,ChangeSensitivity);
            motionText=MenuButton(detailCard.transform,"RUCH KAMERY",new Vector2(153,25),new Vector2(288,36),new Color(.15f,.12f,.18f),ivory,ChangeMotion);
            fovText=MenuButton(detailCard.transform,"POLE WIDZENIA",new Vector2(-153,-18),new Vector2(288,36),new Color(.15f,.12f,.18f),ivory,ChangeFov);
            invertText=MenuButton(detailCard.transform,"ODWRÓĆ Y",new Vector2(153,-18),new Vector2(288,36),new Color(.15f,.12f,.18f),ivory,ChangeInvert);
            layoutText=MenuButton(detailCard.transform,"DOTYK",new Vector2(-153,-61),new Vector2(288,36),new Color(.15f,.12f,.18f),ivory,ChangeLayout);
            opacityText=MenuButton(detailCard.transform,"WIDOCZNOŚĆ",new Vector2(153,-61),new Vector2(288,36),new Color(.15f,.12f,.18f),ivory,ChangeOpacity);
            ambientText=MenuButton(detailCard.transform,"TŁO",new Vector2(-153,-104),new Vector2(288,36),new Color(.15f,.12f,.18f),ivory,ChangeAmbient);
            paletteText=MenuButton(detailCard.transform,"SKÓRKA",new Vector2(153,-104),new Vector2(288,36),new Color(.15f,.12f,.18f),ivory,ChangePalette);
            aimText=MenuButton(detailCard.transform,"ASYSTA CELOWANIA",new Vector2(-153,-147),new Vector2(288,36),new Color(.15f,.12f,.18f),ivory,()=>{game.Player.SetAssistLevel((game.Player.AssistLevel+1)%4);RefreshSettings();});
            guardText=MenuButton(detailCard.transform,"BARIERA ARENY",new Vector2(153,-147),new Vector2(288,36),new Color(.15f,.12f,.18f),ivory,()=>{game.Player.SetSafeArena(!game.Player.GuardVisible);RefreshSettings();});
            darknessText=MenuButton(detailCard.transform,"CIEMNOŚĆ",new Vector2(-153,-184),new Vector2(288,34),new Color(.15f,.12f,.18f),ivory,()=>{game.Renderer.SetDarkness((game.Renderer.Darkness+1)%3);RefreshSettings();});
            fpsText=MenuButton(detailCard.transform,"LICZNIK FPS",new Vector2(153,-184),new Vector2(288,34),new Color(.15f,.12f,.18f),ivory,()=>{SetFps(!fpsEnabled);RefreshSettings();});
            foreach(var text in new[]{qualityText,volumeText,sensitivityText,motionText,fovText,invertText,layoutText,opacityText,ambientText,paletteText,aimText,guardText,darknessText,fpsText})text.fontSize=15;
            sanitySetting=MenuButton(detailCard.transform,"POWIDOKI / SZEPTY",Vector2.zero,new Vector2(288,36),new Color(.15f,.12f,.18f),ivory,()=>{game.Renderer.SetSanityEffects(!game.Renderer.SanityEffects);RefreshSettings();});
            BuildGuide();
            BuildOptions();
            AudioListener.volume=1;
            detailCard.SetActive(false);
            perkCard=Panel(overlay.transform,"Perk deck",Mid,Mid,Vector2.zero,new Vector2(792,400),Ink).gameObject;
            perkTitle=Label(perkCard.transform,"WYBIERZ DAR",29,ivory,new Vector2(0,155),new Vector2(740,45));perkTitle.fontStyle=FontStyle.Bold;
            perkSubtitle=Label(perkCard.transform,"Dobieraj dary parami. Synergie i ewolucje trwają do końca próby.",15,Ice,new Vector2(0,120),new Vector2(740,30));
            redraw=MenuButton(perkCard.transform,"",new Vector2(0,-137),new Vector2(400,55),Slate,Ice,game.Redraw);
            redraw.fontSize=16;
            pactSwitch=MenuButton(perkCard.transform,"PAKTY",new Vector2(215,-137),new Vector2(240,55),new Color(.23f,.075f,.12f),Gold,TogglePacts);pactSwitch.fontSize=16;
            for(int i=0;i<pactButtons.Length;i++){
                var kind=(PactKind)(i+1);
                pactButtons[i]=MenuButton(perkCard.transform,(i+1)+"  "+PactRules.Name(kind)+"\n\n"+PactRules.Terms(kind),new Vector2((i-1)*250,-18),new Vector2(239,126),new Color(.23f,.075f,.12f),ivory,()=>game.SelectPact(kind));
                pactButtons[i].fontSize=15;pactButtons[i].transform.parent.gameObject.SetActive(false);
            }
            pactSwitch.transform.parent.gameObject.SetActive(false);
            for(int i=0;i<perks.Length;i++){
                int k=i;Color hue=i%3==0?Gold:i%3==1?Ice:new Color(.8f,.64f,1);
                var tile=Panel(perkCard.transform,perks[i],Mid,Mid,new Vector2((i%3-1)*250,i<3?36:-99),new Vector2(239,126),Slate);
                tile.sprite=plate;var btn=perkChoices[i]=tile.gameObject.AddComponent<Button>();
                btn.targetGraphic=tile;btn.onClick.AddListener(()=>game.SelectPerk((PerkKind)k));
                var symbol=Panel(tile.transform,"Znak",Mid,Mid,new Vector2(0,35),new Vector2(43,43),hue);
                symbol.sprite=Emblem(i);symbol.raycastTarget=false;
                Line(tile.transform,57,88,hue);
                perkNames[i]=Label(tile.transform,"",15,hue,new Vector2(0,-1),new Vector2(230,25));
                perkNames[i].fontStyle=FontStyle.Bold;
                perkEffects[i]=Label(tile.transform,effectsText[i],14,ivory,new Vector2(0,-33),new Vector2(225,45));
                perkEvolution[i]=Label(tile.transform,"",10,Gold,new Vector2(72,35),new Vector2(92,43));
                perkEvolution[i].fontStyle=FontStyle.Bold;perkEvolution[i].raycastTarget=false;
            }
            perkCard.SetActive(false);safeRoot.gameObject.SetActive(false);UpdateMenuLayout();
        }
        Text MenuButton(Transform parent,string label,Vector2 at,Vector2 size,Color bg,Color fg,UnityEngine.Events.UnityAction onClick)
        {
            var image=Panel(parent,label,new Vector2(.5f,.5f),new Vector2(.5f,.5f),at,size,bg);
            image.sprite=menuButtonFace;image.type=Image.Type.Sliced;
            var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;b.onClick.AddListener(onClick);
            var colors=b.colors;colors.highlightedColor=new Color(1.22f,1.22f,1.22f,1);colors.selectedColor=new Color(1.14f,1.14f,1.14f,1);colors.fadeDuration=.08f;colors.pressedColor=new Color(.72f,.72f,.72f,1);colors.disabledColor=new Color(.65f,.65f,.65f,.85f);b.colors=colors;
            var t=Label(image.transform,label,20,fg,Vector2.zero,size-new Vector2(12,4));t.fontStyle=FontStyle.Bold;return t;
        }
        Text MainText(int id,string content,int size,Color color,bool bold){
            var t=DeckText(menuCard.transform,content,size,color,Vector2.zero,new Vector2(200,40),bold);
            mainNodes[id]=t.rectTransform;return t;
        }
        Text MainButton(int id,string content,Color bg,Color fg,UnityEngine.Events.UnityAction click,int font,bool nav){
            var t=DeckButton(menuCard.transform,content,Vector2.zero,new Vector2(200,44),bg,fg,click,font);
            var row=(RectTransform)t.transform.parent;mainNodes[id]=row;
            if(nav){t.alignment=TextAnchor.MiddleLeft;var mark=Panel(row,"Navigation glyph",new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(10,0),new Vector2(3,24),Gold);mark.raycastTarget=false;}
            return t;
        }
        static void Place(RectTransform r,EditorialUi.Cell c,Text text=null){
            r.anchoredPosition=new Vector2(c.X,c.Y);r.sizeDelta=new Vector2(c.W,c.H);
            if(text){text.rectTransform.anchoredPosition=Vector2.zero;text.rectTransform.sizeDelta=r.sizeDelta-new Vector2(24,6);}
        }
        Sprite MakeRitualField(){
            const int n=128;var tex=assets.Own(new Texture2D(n,n,TextureFormat.RGBA32,false));tex.filterMode=FilterMode.Bilinear;
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float dx=(x-63.5f)/63.5f,dy=(y-63.5f)/63.5f,r=Mathf.Sqrt(dx*dx+dy*dy),a=Mathf.Atan2(dy,dx);
                bool engraved=(Mathf.Abs(r-.86f)<.017f||Mathf.Abs(r-.63f)<.012f||(r>.69f&&r<.84f&&Mathf.Abs(Mathf.Sin(a*18))<.15f));
                pixels[y*n+x]=new Color32(255,217,155,(byte)(engraved?144:Mathf.Clamp01(1-r)*70));
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return assets.Own(Sprite.Create(tex,new Rect(0,0,n,n),Mid,100));
        }
        void DressDeck(Image image){image.sprite=deckFrame;image.type=Image.Type.Sliced;image.color=Color.white;}
        Text DeckText(Transform parent,string label,int size,Color color,Vector2 at,Vector2 bounds,bool bold=false){
            var text=Label(parent,label,size,color,at,bounds);text.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            text.resizeTextForBestFit=true;text.resizeTextMinSize=System.Math.Max(10,size-4);text.resizeTextMaxSize=size;
            text.verticalOverflow=VerticalWrapMode.Truncate;deckTexts.Add(text);return text;
        }
        Text DeckButton(Transform parent,string label,Vector2 at,Vector2 size,Color bg,Color fg,UnityEngine.Events.UnityAction onClick,int fontSize){
            var t=MenuButton(parent,label,at,size,bg,fg,onClick);t.fontSize=fontSize;t.resizeTextForBestFit=true;
            t.resizeTextMinSize=System.Math.Max(12,fontSize-3);t.resizeTextMaxSize=fontSize;t.verticalOverflow=VerticalWrapMode.Truncate;
            deckTargets.Add((RectTransform)t.transform.parent);deckTexts.Add(t);return t;
        }
        // Small, original 9-sliced etched-frame textures: no texture stretching,
        // repeated assets, package dependencies or extra camera/postprocess.
        Sprite MakeDeckFrame(){
            const int n=64,border=12;var tex=assets.Own(new Texture2D(n,n,TextureFormat.RGBA32,false));tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                int dx=System.Math.Min(x,n-1-x),dy=System.Math.Min(y,n-1-y),edge=System.Math.Min(dx,dy),cut=dx+dy;
                if(cut<9){pixels[y*n+x]=new Color32(0,0,0,0);continue;}
                Color32 c=edge==0||cut==9?new Color32(9,8,16,255):edge==1||cut==10?new Color32(126,79,45,255):edge==2||cut==11?new Color32(74,38,27,255):edge==3?new Color32(31,22,32,255):edge==5?new Color32(91,52,36,255):new Color32(12,9,10,250);
                if(dx<8&&dy<8&&cut>=12&&cut<=14)c=new Color32(218,141,69,255);
                pixels[y*n+x]=c;
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return assets.Own(Sprite.Create(tex,new Rect(0,0,n,n),Mid,100,0,SpriteMeshType.FullRect,new Vector4(border,border,border,border)));
        }
        Sprite MakeMenuFace(){
            const int n=48,border=8;var tex=assets.Own(new Texture2D(n,n,TextureFormat.RGBA32,false));tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                int dx=System.Math.Min(x,n-1-x),dy=System.Math.Min(y,n-1-y),edge=System.Math.Min(dx,dy),cut=dx+dy;
                if(cut<5){pixels[y*n+x]=new Color32(0,0,0,0);continue;}
                byte shade=(byte)(edge==0||cut==5?88:edge==1||cut==6?250:edge==2?164:232);
                pixels[y*n+x]=new Color32(shade,shade,shade,255);
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return assets.Own(Sprite.Create(tex,new Rect(0,0,n,n),Mid,100,0,SpriteMeshType.FullRect,new Vector4(border,border,border,border)));
        }
        public void OpenSmokeDetails(int page){if(game.SmokeMode)ShowDetails(page);}
        void ShowDetails(int page)
        {
            menuCard.SetActive(false);detailCard.SetActive(true);
            bool settings=page==2;optionsOpen=settings;detailLayoutReady=false;
            SetPage(settings?optionPage:-1);
            guideRoot.SetActive(!settings);
            detailBody.gameObject.SetActive(settings);
            if(settings){
                detailTitle.text="USTAWIENIA";
                LayoutSettings();
                RefreshSettings();
            }else {LayoutSettings();ShowGuide(ModeGuideIndex(game.Paused?game.RunMode:game.SelectedMode));}
        }
        GameObject guideRoot;
        Text guideTitle,guideBody,guideHint;
        readonly Text[] guideTabs=new Text[4];
        int guideIndex;
        static readonly string[] guideNames={"Przetrwanie","Rytuał Strażników","Szept dnia","Trudność","Na telefonie","Na komputerze","Arsenał i ewolucje","Dzwon pod katedrą","Po śmierci","Pielgrzymka","Kampania"};
        static readonly string[] guideCopy={
            "Przeżyj 30 sekund, potem pokonaj pierwszego i drugiego bossa. Wytrzymaj do 150. sekundy, by wejść w etap bez końca.\n\nKrąż po arenie. Strzelaj do najbliższych czaszek i puszczaj spust między seriami, by przyciągać klejnoty.",
            "Pokonaj czterech bossów, żeby dojść do piątego etapu. Każde zwycięstwo skraca przerwę przed kolejnym starciem.\n\nNajpierw zrób sobie miejsce na unik. Gdy pojawi się boss, poruszaj się w bok i zachowaj moc na jego atak.",
            "Każdy dzień ma swój układ fal i ofert darów. Gra wybiera go według daty UTC. Zasady etapów są takie jak w Przetrwaniu.\n\nPowtórz próbę tą samą postacią na tej samej trudności. Zmień pierwszy dar i porównaj wyniki w rankingu.",
            "Normalny — podstawowe tempo i obrażenia kontaktowe.\nGroza — wrogowie są o 8% szybsi, a kontakt boli o 25% mocniej.\nKoszmar — tempo rośnie o 17%, obrażenia przy kontakcie o 50%.",
            "Przeciągnij kciukiem po polu RUCH. Drugim obracaj kamerę po wolnej części ekranu. Przytrzymaj ATAK albo włącz AUTO. Celuj we wroga. Strzał specjalny pozostaje ręczny.\n\nMOC/ALT uruchamia drugi atak danej broni. BROŃ przełącza dostępną formę. Użyj UNIKU tuż przed trafieniem. ULT działa po naładowaniu. DZWON ładuje się z pokonań; usuwa bliskie pociski i osłabia cele kosztem 8% poczytalności (5% z Cichym Dzwonem).",
            "WASD — ruch     •     Mysz — celowanie     •     Spacja — skok\nLewy przycisk — strzał     •     Prawy lub E — atak ALT\nF lub lewy Ctrl — unik     •     U lub środkowy przycisk — moc, B — Dzwon\nRolka, Q lub 1–5 — wybór broni     •     Esc — pauza",
            "Dobieraj dary, by ulepszać odblokowane formy broni.\n\nSztylety — Skupienie II i Szybkostrzał (+20% mocy)\nLanca II — Skupienie i Sól Głębin (dwa promienie)\nSierp III — Wędrowiec i Danina (9 ostrzy)\nGwiazda III — Pogłos i Szybkostrzał (6 promieni)\nOko IV — Odwet i Rezonans II (wybuch w promieniu 3,2 m)",
            "Po 12 sekundach wypatruj fioletowego oka. Masz 14 sekund, by w nie wbiec, a potem 10 na wybór jednej pieczęci.\n\nTarcza leczy i daje osłonę. Ostrza szukają celów przez 8 sekund. Obie drogi dają 20 PD. Możesz ominąć oko bez kary.",
            "Po śmierci PD dają poziomy i saldo Kuźni. Pierwsze zabójstwo do 1,7 s po idealnym uniku daje +4 PD. Nowa synergia daje +6 PD, ewolucja +10 PD na próbę.\n\nPrzed reinstalacją otwórz Opcje → Profil → Kopiuj kod. Zapisz go poza grą. Po instalacji wybierz Wklej kod i sprawdź podgląd.",
            "Przetrwaj i pokonaj wrogów w trzech aktach. Po bossie pojawią się dwie bramy: turkusowa leczy, złota daje więcej PD, lecz wzmacnia obrażenia od wrogów w następnym akcie. Wejdź w bramę własną postacią; ostatnia prowadzi do zwycięstwa.",
            "Wybierz odblokowaną misję. W kampanii cele zmieniają się: zbieraj klejnoty, unikaj i używaj Dzwonu. W trzech finałach pokonaj wskazanego bossa. Gwiazdki: ukończenie, czas i odporność na obrażenia."
        };
        static readonly string[] guideTips={
            "6 pokonań przed falą 2 może przyspieszyć pierwszy dar.",
            "Za każdy awans etapu odzyskasz do 20 PŻ.",
            "Układ zmienia się o północy czasu UTC. Gra działa offline.",
            "Tryb i trudność zmienisz w menu przed rozpoczęciem próby.",
            "W Opcje → Sterowanie znajdziesz asystę i układ dla lewej ręki.",
            "Krótki nacisk spustu pozwala oddać salwę.",
            "Niebieski krzyż na mapie oznacza rzadką broń do zebrania.",
            "W Kuźni otwórz Kodeks i zajrzyj do Kroniki.",
            "Opcja Poprzedni profil pozwala cofnąć ostatni import.",
            "Przy portalach zegar staje. Zbierz klejnoty przed przejściem.",
            "Po ukończeniu misji odblokujesz następną. Powtórki dają premię tylko za poprawione gwiazdki."
        };
        void BuildGuide(){
            guideRoot=new GameObject("Field guide",typeof(RectTransform));
            guideRoot.transform.SetParent(detailCard.transform,false);
            RetroRenderer.Stretch((RectTransform)guideRoot.transform);
            var labels=new[]{"TRYBY","STEROWANIE","ARSENAŁ","ROZWÓJ"};
            for(int i=0;i<4;i++){
                int tab=i;
                guideTabs[i]=MenuButton(guideRoot.transform,labels[i],new Vector2((i-1.5f)*154,141),new Vector2(150,44),Slate,Ice,
                    ()=>ShowGuide(tab==0?ModeGuideIndex(game.Paused?game.RunMode:game.SelectedMode):tab==1?(game.Player.TouchMode?4:5):tab==2?guideNames.Length:8));
                guideTabs[i].fontSize=15;
            }
            guideTitle=Label(guideRoot.transform,"",22,Gold,new Vector2(0,89),new Vector2(610,38));
            guideBody=Label(guideRoot.transform,"",17,ivory,new Vector2(0,-15),new Vector2(596,166));
            guideBody.alignment=TextAnchor.MiddleLeft;
            guideHint=Label(guideRoot.transform,"",16,Ice,new Vector2(0,-142),new Vector2(596,64));
            MenuButton(guideRoot.transform,"POPRZEDNIA",new Vector2(-216,-216),new Vector2(174,43),Slate,ivory,()=>ShowGuide(guideIndex-1)).fontSize=15;
            MenuButton(guideRoot.transform,"NASTĘPNA",new Vector2(216,-216),new Vector2(174,43),Gold,Ink,()=>ShowGuide(guideIndex+1)).fontSize=15;
            guideRoot.SetActive(false);
        }
        static int ModeGuideIndex(int mode)=>mode==RunOptions.Campaign?10:mode==RunOptions.Expedition?9:mode;
        void ShowGuide(int index){
            int n=guideNames.Length+EvolutionRules.Forms;
            guideIndex=(index+n)%n;
            int tab=guideIndex<4||guideIndex==9||guideIndex==10?0:guideIndex<6?1:guideIndex<8||guideIndex>=guideNames.Length?2:3;
            for(int i=0;i<guideTabs.Length;i++){
                guideTabs[i].transform.parent.GetComponent<Image>().color=i==tab?Gold:Slate;
                guideTabs[i].color=i==tab?Ink:Ice;
            }
            detailTitle.text="JAK GRAĆ     /     "+(guideIndex+1)+" z "+n;
            if(guideIndex>=guideNames.Length){
                var mode=(FocusMode)(guideIndex-guideNames.Length);
                int tier=EditorialUi.UnlockTier(mode);
                int classIndex=game.Paused?game.RunHero:game.Profile.selectedHero;
                guideTitle.text=EditorialUi.WeaponName(mode)+" / "+(HeroRules.StartForm(classIndex)==mode?"BROŃ STARTOWA":"MOC "+tier);
                guideBody.text=EditorialUi.WeaponUse(mode)+"\n\n"+EditorialUi.WeaponStats(mode)+"\n\nEWOLUCJA: "+EditorialUi.WeaponEvolution(mode);
                guideHint.text="Pociski i moc podano bazowo, przed perkami. MOC zużywa ładunki; ULT to osobna umiejętność klasy.";
                return;
            }
            guideTitle.text=guideNames[guideIndex];
            guideBody.text=guideCopy[guideIndex];guideHint.text=guideTips[guideIndex];
        }
        public bool VerifyGuide(){
            if(!game.SmokeMode||!guideRoot.activeInHierarchy||guideIndex!=ModeGuideIndex(game.SelectedMode))return false;
            for(int i=0;i<guideNames.Length+EvolutionRules.Forms;i++){
                ShowGuide(i);
                if(guideBody.preferredHeight>guideBody.rectTransform.rect.height+1||guideHint.preferredHeight>guideHint.rectTransform.rect.height+1)return false;
            }
            ShowGuide(guideNames.Length+EvolutionRules.Forms);
            return guideIndex==0&&VerifySmokeMenuBounds();
        }
        void BuildOptions(){
            frameCap=Application.isMobilePlatform?HdrQualityRules.CapChoice(PlayerPrefs.GetInt("emberarena.cap",0)):DesktopRenderRules.CapChoice(PlayerPrefs.GetInt("emberarena.cap",0));
            ApplyCap();
            capSetting=MenuButton(detailCard.transform,"",Mid,new Vector2(288,44),Slate,Ice,()=>{
                frameCap=Application.isMobilePlatform?HdrQualityRules.NextCap(frameCap):DesktopRenderRules.NextCap(frameCap);ApplyCap();StoreOption("emberarena.cap",frameCap);RefreshSettings();
            });
            hdrSetting=MenuButton(detailCard.transform,"",Mid,new Vector2(288,44),Slate,Ice,()=>{game.Renderer.SetHdr(!game.Renderer.HdrRequested);RefreshSettings();});
            aaSetting=MenuButton(detailCard.transform,"",Mid,new Vector2(288,44),Slate,Ice,()=>{game.Renderer.CycleAa();RefreshSettings();});
            nativeSetting=MenuButton(detailCard.transform,"",Mid,new Vector2(288,44),Slate,Ice,()=>{game.Renderer.CycleResolution();RefreshSettings();});
            arenaStyleSetting=MenuButton(detailCard.transform,"",Mid,new Vector2(288,44),Slate,Ice,()=>{game.Presentation.SetMode(OpenArenaRules.Next(game.Presentation.Mode));RefreshSettings();});
            introSetting=MenuButton(detailCard.transform,"",Mid,new Vector2(288,44),Slate,Gold,()=>{
                StoreOption(EmberPrologue.PlayKey,(EmberPrologue.PlayMode+1)%3);RefreshSettings();
            });
            bellVoice=MenuButton(detailCard.transform,"",Mid,new Vector2(288,44),Slate,Ice,()=>{
                game.Bell.SetVoice(!game.Bell.VoiceOn);RefreshSettings();
            });
            minimapSetting=MenuButton(detailCard.transform,"",Mid,new Vector2(288,44),Slate,Ice,()=>{minimap.SetUserEnabled(!minimap.UserEnabled);StoreOption("emberarena.minimap",minimap.UserEnabled?1:0);ReflowCaptions(true);RefreshSettings();});
            BuildTransfer();
            string[] names={"WYDAJNOŚĆ","STEROWANIE","DŹWIĘK / INTRO","PROFIL","OBRAZ / EFEKTY"};
            for(int i=0;i<names.Length;i++){
                int tab=i;
                settingsTabs[i]=MenuButton(detailCard.transform,names[i],new Vector2((i-1.5f)*154,139),new Vector2(150,46),Slate,Ice,()=>SetPage(tab));
                settingsTabs[i].fontSize=15;
            }
            settingsPages=new[]{
                new[]{qualityText,hdrSetting,nativeSetting,aaSetting,capSetting,fpsText,darknessText},
                new[]{sensitivityText,fovText,invertText,aimText,layoutText,opacityText,guardText},
                new[]{volumeText,ambientText,introSetting,bellVoice},new Text[0],
                new[]{motionText,paletteText,sanitySetting,arenaStyleSetting,minimapSetting}
            };
            string[][] namesByPage={
                new[]{"Jakość grafiki","HDR wewnętrzny","Rozdzielczość","Wygładzanie krawędzi","Limit klatek","Licznik FPS","Mgła otchłani"},
                new[]{"Czułość kamery","Pole widzenia","Odwróć oś Y","Asysta celowania","Układ dotykowy","Przezroczystość","Znak bariery"},
                new[]{"Głośność efektów","Głośność tła","Wprowadzenia","Głosy i narracja"},new string[0],
                new[]{"Wstrząsy kamery","Skórka postaci","Powidoki i szepty","Scenografia areny","Mapa taktyczna"}};
            settingLabels=new Text[settingsPages.Length][];
            for(int i=0;i<settingsPages.Length;i++){
                settingLabels[i]=new Text[settingsPages[i].Length];
                for(int j=0;j<settingsPages[i].Length;j++){
                    var value=settingsPages[i][j];var row=value.transform.parent;
                    var title=Label(row,namesByPage[i][j],16,ivory,Vector2.zero,new Vector2(230,40));title.alignment=TextAnchor.MiddleLeft;
                    title.raycastTarget=false;settingLabels[i][j]=title;
                    value.alignment=TextAnchor.MiddleRight;value.fontSize=15;value.resizeTextForBestFit=true;value.resizeTextMinSize=11;value.resizeTextMaxSize=15;
                    row.GetComponent<Image>().color=new Color(.085f,.06f,.06f,.96f);
                }
            }
            settingsHeading=Label(detailCard.transform,"",20,Gold,Vector2.zero,new Vector2(500,34));settingsHeading.raycastTarget=false;settingsHeading.alignment=TextAnchor.MiddleLeft;
        }
        void BuildTransfer(){
            var parent=detailCard.transform;
            echoSummary=Label(parent,"",19,Gold,new Vector2(0,79),new Vector2(600,44));
            echoStatus=Label(parent,"",17,ivory,new Vector2(0,22),new Vector2(600,64));
            echoCopy=MenuButton(parent,"KOPIUJ KOD",new Vector2(-154,-42),new Vector2(298,46),Gold,Ink,CopyEcho);
            echoPaste=MenuButton(parent,"WKLEJ KOD",new Vector2(154,-42),new Vector2(298,46),Slate,Ice,()=>PasteEcho(false));
            echoUndo=MenuButton(parent,"POPRZEDNI PROFIL",new Vector2(0,-97),new Vector2(300,42),Slate,Ice,()=>PasteEcho(true));
            echoCancel=MenuButton(parent,"ANULUJ",new Vector2(154,-75),new Vector2(298,48),Slate,ivory,()=>TransferPage(true));
            echoConfirm=MenuButton(parent,"ZASTĄP PROFIL",new Vector2(-154,-75),new Vector2(298,48),new Color(.49f,.12f,.09f),ivory,ConfirmEcho);
            TransferPage(false);
        }
        void TransferPage(bool show){
            pendingEcho=null;
            echoStatus.gameObject.SetActive(show);echoSummary.gameObject.SetActive(show);
            echoConfirm.transform.parent.gameObject.SetActive(false);echoCancel.transform.parent.gameObject.SetActive(false);
            bool enabled=show&&game.AtRest;
            echoPaste.transform.parent.gameObject.SetActive(enabled);echoCopy.transform.parent.gameObject.SetActive(enabled);
            echoUndo.transform.parent.gameObject.SetActive(enabled&&!string.IsNullOrEmpty(game.PreviousEcho));
            if(!show)return;
            var p=game.Profile;
            echoSummary.text="POZIOM "+p.Level+"    /    "+p.experience+" PD    /    ZGONY "+p.deaths;
            echoStatus.text=enabled?"Skopiuj kod i zapisz go poza grą przed odinstalowaniem.\nNa drugim urządzeniu skopiuj ten sam kod i wybierz WKLEJ KOD.":"Zakończ próbę, aby przenieść swój profil.";
        }
        void CopyEcho(){
            string code=game.ExportEcho();
            if(string.IsNullOrEmpty(code)){echoStatus.text="Nie udało się utworzyć kopii. Profil pozostał bez zmian.";return;}
            GUIUtility.systemCopyBuffer=code;
            echoStatus.text="Kod w schowku. Wklej go do swoich notatek.\nSchowek może zostać automatycznie wyczyszczony.";
        }
        void PasteEcho(bool undo){
            if(!game.AtRest)return;
            ShowEchoPreview(undo?game.PreviousEcho:GUIUtility.systemCopyBuffer);
        }
        bool ShowEchoPreview(string code){
            if(!game.PreviewEcho(code,out var candidate)){
                echoStatus.text="Nie rozpoznano kodu. Skopiuj go w całości, od EMBER1.\nProfil pozostał bez zmian.";return false;
            }
            pendingEcho=candidate;
            echoCopy.transform.parent.gameObject.SetActive(false);echoPaste.transform.parent.gameObject.SetActive(false);
            echoUndo.transform.parent.gameObject.SetActive(false);
            echoConfirm.transform.parent.gameObject.SetActive(true);echoCancel.transform.parent.gameObject.SetActive(true);
            var p=candidate.profile;
            echoSummary.text="POZIOM "+game.Profile.Level+"  →  "+p.Level+"      /      "+game.Profile.experience+"  →  "+p.experience+" PD";
            echoStatus.text="Wczytać profil postaci „"+HeroRules.Name(p.selectedHero)+"”?   Pokonani  "+p.totalKills+
                "\nZastąpisz obecny postęp. Ostatnią zmianę możesz cofnąć.";
            return true;
        }
        void ConfirmEcho(){
            if(pendingEcho==null)return;
            bool ok=game.RestoreEcho(pendingEcho);
            TransferPage(true);
            if(ok)RefreshAccount();
            echoStatus.text=ok?"Profil przywrócony. Opcja POPRZEDNI PROFIL przywróci stary zapis.":"Przywrócenie nie powiodło się. Profil pozostał bez zmian.";
        }
        void StoreOption(string key,int value){
            if(game.SmokeMode)return;
            PlayerPrefs.SetInt(key,value);PlayerPrefs.Save();
        }
        static int RefreshRate()=>Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
        public int RequestedMobileFrameRate=>HdrQualityRules.CapTarget(frameCap,true,RefreshRate());
        void ApplyCap(){
            if(game.SmokeMode)return;
            QualitySettings.vSyncCount=0;Application.targetFrameRate=Application.isMobilePlatform?HdrQualityRules.CapTarget(frameCap,true,RefreshRate()):frameCap==0?-1:DesktopRenderRules.CapChoice(frameCap);
        }
        void SetPage(int page){
            if(page>=0)optionPage=page;
            pendingEcho=null;TransferPage(page==3);
            for(int i=0;i<settingsPages.Length;i++){
                var title=settingsTabs[i];
                title.transform.parent.gameObject.SetActive(page>=0);
                title.transform.parent.GetComponent<Image>().color=i==page?Gold:Slate;
                title.color=i==page?Ink:ivory;
                for(int j=0;j<settingsPages[i].Length;j++)settingsPages[i][j].transform.parent.gameObject.SetActive(i==page);
            }
            settingsHeading.gameObject.SetActive(page>=0);
            if(page>=0){
                settingsHeading.text=new[]{"WYDAJNOŚĆ","STEROWANIE","DŹWIĘK I INTRO","KOPIA PROFILU","OBRAZ I EFEKTY"}[page];
                detailBody.text=page==3?"Kod przenosi rozwój, zakupy i rekordy. Ustawienia zostają na urządzeniu.":page==0?(Application.isMobilePlatform?"Dotknij wartości, aby zmienić. HDR renderowania FP16, ekran SDR. AUTO dobiera AA.":"ULTRA: render do 4K. HDR FP16 → SDR. AUTO dobiera AA."):page==1?
                    "Kamera: przesuń palcem po wolnym polu.":page==4?"Zmniejsz wstrząsy lub powidoki, jeśli męczą wzrok.":"Wprowadzenia obejmują prolog, akty i tryby. Napisy działają też bez głosu.";
                LayoutSettings();RefreshSettings();
            }
        }
        void LayoutSettings(){
            var size=menuRoot.rect.size;if(size.x<=16||size.y<=16)return;
            bool tall=EditorialUi.Portrait(size.x,size.y);
            var card=(RectTransform)detailCard.transform;
            card.sizeDelta=optionsOpen?new Vector2(tall?520:800,tall?740:500):new Vector2(680,490);
            if(!optionsOpen){Place((RectTransform)detailBack.transform.parent,new EditorialUi.Cell(0,-223,230,43),detailBack);detailTitle.rectTransform.anchoredPosition=new Vector2(0,196);detailTitle.rectTransform.sizeDelta=new Vector2(650,48);detailTitle.alignment=TextAnchor.MiddleCenter;detailTitle.fontSize=29;return;}
            detailTall=tall;detailLayoutReady=true;
            Place(detailTitle.rectTransform,new EditorialUi.Cell(tall?0:-287,tall?347:202,tall?470:184,42));detailTitle.fontSize=tall?27:23;
            detailTitle.alignment=tall?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            Place(settingsHeading.rectTransform,new EditorialUi.Cell(tall?0:109,tall?178:176,tall?466:510,30));
            int[] order={0,4,1,2,3};
            for(int i=0;i<order.Length;i++){
                int page=order[i];var tab=settingsTabs[page];var cell=EditorialUi.SettingTab(i,tall);
                Place((RectTransform)tab.transform.parent,cell,tab);tab.fontSize=14;
                for(int j=0;j<settingsPages[page].Length;j++){
                    var value=settingsPages[page][j];var title=settingLabels[page][j];var row=(RectTransform)value.transform.parent;
                    var pos=EditorialUi.SettingRow(j,tall);Place(row,pos);
                    Place(title.rectTransform,new EditorialUi.Cell(-pos.W*.25f+10,0,pos.W*.5f-22,pos.H-4));
                    Place(value.rectTransform,new EditorialUi.Cell(pos.W*.25f-8,0,pos.W*.5f-20,pos.H-4));
                }
            }
            Place(detailBody.rectTransform,new EditorialUi.Cell(tall?0:109,tall?-250:-205,tall?466:510,44));detailBody.fontSize=14;
            Place((RectTransform)detailBack.transform.parent,new EditorialUi.Cell(tall?0:-287,tall?-320:-196,tall?466:174,46),detailBack);
            float x=tall?0:109;
            Place(echoSummary.rectTransform,new EditorialUi.Cell(x,tall?133:103,tall?466:510,44));
            Place(echoStatus.rectTransform,new EditorialUi.Cell(x,tall?55:33,tall?466:510,90));echoStatus.fontSize=16;
            foreach(var pair in new[]{(echoCopy,-1),(echoPaste,1),(echoConfirm,-1),(echoCancel,1)}){
                Place((RectTransform)pair.Item1.transform.parent,new EditorialUi.Cell(x+pair.Item2*116,tall?-35:-55,218,50),pair.Item1);pair.Item1.fontSize=16;
            }
            Place((RectTransform)echoUndo.transform.parent,new EditorialUi.Cell(x,tall?-101:-116,430,45),echoUndo);echoUndo.fontSize=16;
            FitCard(detailCard,menuRoot.rect);
        }
        void RefreshSettings(){
            sanitySetting.text=game.Renderer.SanityEffects?"WŁĄCZONE":"WYŁĄCZONE";
            capSetting.text=frameCap==0?(Application.isMobilePlatform?"MAX "+HdrQualityRules.CapTarget(0,true,RefreshRate()):"BEZ LIMITU"):(Application.isMobilePlatform?HdrQualityRules.CapTarget(frameCap,true,RefreshRate()):DesktopRenderRules.CapChoice(frameCap))+" FPS";
            var renderer=game.Renderer;
            hdrSetting.text=renderer.HdrName;
            aaSetting.text=renderer.AaName;
            nativeSetting.text=renderer.ResolutionName;
            arenaStyleSetting.text=game.Presentation.Name;
            bellVoice.text=game.Bell.VoiceOn?"WŁĄCZONE":"NAPISY";
            introSetting.text=new[]{"PIERWSZY RAZ","ZAWSZE","WYŁĄCZONE"}[EmberPrologue.PlayMode];
            minimapSetting.text=minimap.UserEnabled?"WŁĄCZONA":"WYŁĄCZONA";
            fpsText.text=fpsEnabled?"WŁĄCZONY":"WYŁĄCZONY";darknessText.text=new[]{"WYŁ.","OTCHŁAŃ","GŁĘBIA"}[game.Renderer.Darkness];
            qualityText.text=game.Renderer.QualityName+" / "+game.Renderer.Width+"×"+game.Renderer.Height;volumeText.text=Mathf.RoundToInt(game.Audio.SfxVolume*100)+"%";sensitivityText.text=Mathf.RoundToInt(game.Player.LookSensitivity*100)+"%";motionText.text=game.Player.ReduceMotion?"OGRANICZONE":"PEŁNE";fovText.text=Mathf.RoundToInt(game.Player.FieldOfView)+"°";invertText.text=game.Player.InvertY?"TAK":"NIE";layoutText.text=new[]{"STANDARD","LEWA RĘKA","MAŁY","SZEROKI"}[game.Player.TouchLayout];opacityText.text=Mathf.RoundToInt(game.Player.TouchOpacity*100)+"%";ambientText.text=Mathf.RoundToInt(game.Audio.AmbientVolume*100)+"%";paletteText.text=game.Player.PaletteName+" ("+game.Player.NextPaletteHint+")";aimText.text=new[]{"WYŁ.","LEKKA","NORMALNA","MOCNA"}[game.Player.AssistLevel];guardText.text=game.Player.GuardVisible?"WŁ.":"WYŁ.";
        }
        public bool VerifySmokeDesktopOptions(){if(!game.SmokeMode||Application.isMobilePlatform)return false;RefreshSettings();return qualityText.text.Contains("ULTRA")&&nativeSetting.text.Contains("200%")&&VerifySmokeMenuBounds();}
        void ChangeQuality(){int q=(game.Renderer.QualityChoice+1)%(Application.isMobilePlatform?3:4);game.Renderer.SetQuality(q);StoreOption("emberarena.render",q);RefreshSettings();}
        void ChangeSensitivity(){float next=game.Player.LookSensitivity<.9f?1:game.Player.LookSensitivity<1.1f?1.35f:.7f;game.Player.SetSensitivity(next);RefreshSettings();}
        void ChangeMotion(){game.Player.SetReduceMotion(!game.Player.ReduceMotion);RefreshSettings();}
        void ChangeVolume(){float v=game.Audio.SfxVolume-.25f;if(v<-.01f)v=1;game.Audio.SetVolumes(v,game.Audio.AmbientVolume);PlayerPrefs.SetFloat("emberarena.volume",game.Audio.SfxVolume);PlayerPrefs.Save();RefreshSettings();}
        void ChangeAmbient(){float v=game.Audio.AmbientVolume-.25f;if(v<-.01f)v=1;game.Audio.SetVolumes(game.Audio.SfxVolume,v);PlayerPrefs.SetFloat("emberarena.ambient",game.Audio.AmbientVolume);PlayerPrefs.Save();RefreshSettings();}
        void ChangePalette(){game.Player.CyclePalette();RefreshSettings();}
        void ChangeFov(){float x=game.Player.FieldOfView;game.Player.SetFov(x<80?86:x<95?100:x<105?110:70);RefreshSettings();}
        void ChangeInvert(){game.Player.SetInvertY(!game.Player.InvertY);RefreshSettings();}
        void ChangeLayout(){game.Player.SetTouchLayout((game.Player.TouchLayout+1)%ArenaControlRules.LayoutCount);ApplyTouchLayout();RefreshSettings();}
        void ChangeOpacity(){float x=game.Player.TouchOpacity;game.Player.SetTouchOpacity(x<.6f?.78f:x<.9f?1f:.45f);ApplyTouchLayout();RefreshSettings();}
        void ApplyTouchLayout(){
            var player=game.Player;int layout=player.TouchLayout;bool left=layout==1;
            moveZone.anchorMin=new Vector2(left?.53f:0,0);moveZone.anchorMax=new Vector2(left?1:.47f,.68f);
            lookZone.anchorMin=new Vector2(left?0:.47f,0);lookZone.anchorMax=new Vector2(left?.53f:1,.68f);if(lookCaption)lookCaption.rectTransform.anchoredPosition=new Vector2(left?68:-68,55);
            foreach(var trigger in touch.GetComponentsInChildren<MobileHoldTrigger>(true))trigger.Release();
            for(int i=0;i<touchButtons.Count;i++){var r=touchButtons[i];var a=touchAnchors[i];a.x=EditorialUi.TouchX(i,layout);r.anchorMin=r.anchorMax=a;r.sizeDelta=touchSizes[i]*EditorialUi.TouchScale(safeRoot.rect.width,safeRoot.rect.height,layout);r.anchoredPosition=Vector2.zero;var caption=r.GetComponentInChildren<Text>();if(caption){caption.rectTransform.anchorMin=new Vector2(.075f,MobileActionStyle.LabelBottom);caption.rectTransform.anchorMax=new Vector2(.925f,MobileActionStyle.LabelTop);caption.rectTransform.offsetMin=caption.rectTransform.offsetMax=Vector2.zero;}}
            touchGroup.alpha=player.TouchOpacity;
        }
        public bool VerifySmokeControls(){
            if(!game.SmokeMode)return false;
            var p=game.Player;int layout=p.TouchLayout;float opacity=p.TouchOpacity,fov=p.FieldOfView;bool invert=p.InvertY;
            p.SetTouchLayout(1);p.SetTouchOpacity(.45f);p.SetFov(100);p.SetInvertY(true);ApplyTouchLayout();
            bool valid=moveZone.anchorMin.x>.5f&&lookZone.anchorMax.x<.6f&&touchButtons[0].anchorMin.x<.2f&&Mathf.Abs(touchGroup.alpha-.45f)<.001f&&Mathf.Abs(p.View.fieldOfView-100)<.01f&&p.InvertY;
            p.SetTouchLayout(2);ApplyTouchLayout();valid&=touchButtons[0].sizeDelta.x<touchSizes[0].x;
            p.SetTouchLayout(3);ApplyTouchLayout();valid&=touchButtons[0].sizeDelta.x>touchSizes[0].x;
            p.SetTouchLayout(layout);p.SetTouchOpacity(opacity);p.SetFov(fov);p.SetInvertY(invert);ApplyTouchLayout();RefreshSettings();return valid;
        }
        void Line(Transform parent,float y,float width,Color tint){
            Panel(parent,"Grawerunek",Mid,Mid,new Vector2(0,y),new Vector2(width,2),tint).raycastTarget=false;
        }
        Sprite MakePlate(){
            const int w=128,h=64;
            var tex=assets.Own(new Texture2D(w,h,TextureFormat.RGBA32,false));
            tex.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int dx=Mathf.Min(x,w-1-x),dy=Mathf.Min(y,h-1-y);
                int edge=Mathf.Min(dx,dy,dx+dy-5);
                float tone=edge==0?1:edge==1?.63f:.78f+.19f*y/h+.022f*Mathf.Sin((x+y*5)*.81f);
                pixels[x+y*w]=new Color(tone,tone,tone,edge<0?0:1);
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);
            return assets.Own(Sprite.Create(tex,new Rect(0,0,w,h),Mid,100,0,SpriteMeshType.FullRect));
        }
        // Six distinct high-contrast shapes. Silhouettes remain readable in grayscale.
        Sprite Emblem(int k){
            const int w=128;
            var tex=assets.Own(new Texture2D(w,w,TextureFormat.RGBA32,false));
            var pixels=new Color32[w*w];
            for(int y=0;y<w;y++)for(int x=0;x<w;x++){
                float u=(x-(w-1)*.5f)/(w*.5f),v=(y-(w-1)*.5f)/(w*.5f),a=Mathf.Abs(u),r=Mathf.Sqrt(u*u+v*v);
                bool mark;
                switch(k){
                    case 0:mark=Mathf.Abs(a-.39f+v*.45f)<.10f||Mathf.Abs(a-.10f+v*.45f)<.065f;break;
                    case 1:mark=r<.17f||Mathf.Abs(r-.43f)<.055f||Mathf.Abs(r-.72f)<.05f;break;
                    case 2:mark=r<.14f||Mathf.Abs(r-.50f)<.06f||(Mathf.Min(a,Mathf.Abs(v))<.055f&&r>.36f);break;
                    case 3:mark=Mathf.Abs(u-v*.42f)<.10f||Mathf.Abs(Mathf.Abs(u-v*.42f)-.35f)<.062f&&Mathf.Abs(v)<.47f;break;
                    case 4:mark=Mathf.Abs(a+.62f*Mathf.Abs(v)-.52f)<.074f||a<.065f;break;
                    case 6:mark=Mathf.Abs(r-.46f+.19f*v)<.062f&&v<.35f||Mathf.Abs(a+v*.63f-.50f)<.065f&&v>.25f||r<.13f;break;
                    case 7:mark=Mathf.Abs(a-.14f-.48f*Mathf.Abs(v))<.055f&&Mathf.Abs(v)<.62f||a<.05f;break;
                    case 9:mark=Mathf.Abs(r-.69f)<.065f||a<.065f||Mathf.Abs(a+v-.28f)<.07f;break;
                    case 11:mark=Mathf.Abs(r-.46f+.2f*v)<.065f&&v<.35f||Mathf.Abs(a-.22f-.25f*v)<.06f&&v>.1f;break;
                    case 12:mark=Mathf.Abs(u-v*.85f)<.065f||Mathf.Abs(u+v*.85f)<.065f||Mathf.Abs(r-.56f)<.04f;break;
                    case 13:mark=a<.065f&&Mathf.Abs(v)<.65f||Mathf.Abs(r-.48f)<.07f&&v<.18f;break;
                    case 15:mark=Mathf.Abs(r-.58f)<.055f||a<.065f&&v>0&&v<.42f||Mathf.Abs(v)<.055f&&u>0&&u<.36f;break;
                    case 16:mark=Mathf.Abs(a-.18f-v*.40f)<.06f&&Mathf.Abs(v)<.42f||Mathf.Abs(v+.45f)<.06f&&a<.43f||r<.10f&&v<0;break;
                    case 14:mark=Mathf.Abs(a+Mathf.Abs(v)*.65f-.62f)<.055f||r<.12f;break;
                    case 10:mark=Mathf.Abs(a*.9f+Mathf.Abs(v)*.65f-.46f)<.07f||r<.18f;break;
                    case 8:mark=Mathf.Abs(r-.64f)<.055f||Mathf.Abs(a+Mathf.Abs(v)-.46f)<.085f;break;
                    case 5:mark=Mathf.Abs(a-Mathf.Min(.57f,.74f+v*.86f))<.083f&&v<.48f||Mathf.Abs(v-.56f+.26f*a)<.09f&&a<.63f||r<.2f;break;
                    default:mark=Mathf.Abs(v-.7f+1.25f*a)<.21f||Mathf.Abs(v+.1f+1.25f*a)<.12f;break;
                }
                if(mark&&(k==6||r<.86f))pixels[x+y*w]=new Color32(255,255,255,255);
            }
            tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;tex.SetPixels32(pixels);tex.Apply(false,true);return assets.Own(Sprite.Create(tex,new Rect(0,0,w,w),Mid));
        }

        void BuildProgression(){
            var panel=Panel(overlay.transform,"Rozwój i cele",Mid,Mid,Vector2.zero,new Vector2(800,500),Ink);
            progressionCard=panel.gameObject;
            var title=progressionLabels[0]=Label(panel.transform,"ROZWÓJ / TWOJA ŚCIEŻKA",25,Gold,Vector2.zero,Vector2.one);
            title.fontStyle=FontStyle.Bold;title.resizeTextForBestFit=true;title.resizeTextMinSize=20;title.resizeTextMaxSize=25;progressionNodes[0]=title.rectTransform;
            for(int i=1;i<=5;i++){
                var tile=Panel(panel.transform,"Postęp "+i,Mid,Mid,Vector2.zero,Vector2.one,i<=3?Slate:new Color(.055f,.036f,.039f,.97f));
                tile.sprite=plate;tile.raycastTarget=false;progressionNodes[i]=tile.rectTransform;
                var t=progressionLabels[i]=Label(tile.transform,"",i<=3?16:15,i<=3?Ice:ivory,Vector2.zero,Vector2.one);
                t.fontStyle=i<=3?FontStyle.Bold:FontStyle.Normal;t.resizeTextForBestFit=true;t.resizeTextMinSize=i<=3?12:11;t.resizeTextMaxSize=t.fontSize;
                t.verticalOverflow=VerticalWrapMode.Truncate;t.raycastTarget=false;
            }
            AddProgressionButton(EditorialUi.ProgressionClasses,"BOHATEROWIE",Gold,Ink,()=>{progressionReturn=true;OpenHeroes();});
            AddProgressionButton(EditorialUi.ProgressionTraining,"TALENTY",Slate,Ice,()=>{progressionReturn=true;OpenTraining();});
            AddProgressionButton(EditorialUi.ProgressionForge,"KUŹNIA",Slate,ivory,()=>{progressionReturn=true;OpenWorkshop();});
            AddProgressionButton(EditorialUi.ProgressionBack,"WRÓĆ DO MENU",Slate,ivory,()=>{progressionReturn=false;progressionCard.SetActive(false);menuCard.SetActive(true);RefreshAccount();ReflowMenu();FocusMenu(progressionShortcut);});
            progressionCard.SetActive(false);
        }
        void AddProgressionButton(int id,string label,Color bg,Color fg,UnityEngine.Events.UnityAction click){
            var t=progressionLabels[id]=MenuButton(progressionCard.transform,label,Vector2.zero,new Vector2(200,48),bg,fg,click);
            t.fontSize=16;t.resizeTextForBestFit=true;t.resizeTextMinSize=12;t.resizeTextMaxSize=16;progressionNodes[id]=(RectTransform)t.transform.parent;
        }
        static void FocusMenu(Text t){if(t&&EventSystem.current)EventSystem.current.SetSelectedGameObject(t.transform.parent.gameObject);}
        void LayoutProgression(){
            var bounds=menuRoot.rect;bool tall=EditorialUi.Portrait(bounds.width,bounds.height);progressionTall=tall;progressionLayoutReady=true;
            ((RectTransform)progressionCard.transform).sizeDelta=new Vector2(EditorialUi.ProgressionWidth(tall),EditorialUi.ProgressionHeight(tall));
            for(int i=0;i<progressionNodes.Length;i++){
                var c=EditorialUi.ProgressionCell(i,tall);
                if(i==0)Place(progressionNodes[i],c);
                else if(i<EditorialUi.ProgressionClasses){Place(progressionNodes[i],c);progressionLabels[i].rectTransform.sizeDelta=new Vector2(c.W-18,c.H-14);}
                else Place(progressionNodes[i],c,progressionLabels[i]);
            }
            for(int i=EditorialUi.ProgressionClasses;i<EditorialUi.ProgressionCount;i++){
                var b=progressionNodes[i].GetComponent<Button>();var nav=b.navigation;nav.mode=Navigation.Mode.Explicit;
                int back=EditorialUi.ProgressionBack,first=EditorialUi.ProgressionClasses,last=EditorialUi.ProgressionForge;
                nav.selectOnUp=i==back?progressionNodes[tall?last:first+1].GetComponent<Button>():tall&&i>first?progressionNodes[i-1].GetComponent<Button>():null;
                nav.selectOnDown=i==back?null:progressionNodes[tall?i+1:back].GetComponent<Button>();
                nav.selectOnLeft=!tall&&i>first&&i<=last?progressionNodes[i-1].GetComponent<Button>():null;
                nav.selectOnRight=!tall&&i>=first&&i<last?progressionNodes[i+1].GetComponent<Button>():null;
                b.navigation=nav;
            }
            FitCard(progressionCard,bounds);
        }
        void OpenProgression(){
            if(!game.AtRest)return;
            progressionReturn=false;CloseSpecimen();menuCard.SetActive(false);heroCard.SetActive(false);shopCard.SetActive(false);trainingCard.SetActive(false);rankingCard.SetActive(false);codexCard.SetActive(false);statsCard.SetActive(false);detailCard.SetActive(false);
            progressionCard.SetActive(true);RefreshProgression();LayoutProgression();ReflowMenu();FocusMenu(progressionLabels[EditorialUi.ProgressionClasses]);
        }
        void RefreshProgression(){
            var p=game.Profile;int hero=p.selectedHero,next=EditorialUi.ProgressionNextHero(p);
            progressionLabels[EditorialUi.ProgressionXp].text=EditorialUi.ProgressionAccount(p);
            progressionLabels[EditorialUi.ProgressionFunds].text="SALDO PD\n"+p.credits+" PD\nDo wydania";
            progressionLabels[EditorialUi.ProgressionTalents].text="TALENTY\n"+p.Points+" wolne\nDo rozdania";
            int path=p.HeroAffinityRank(hero),xp=p.HeroAffinityXP(hero),mastery=p.HeroMasteryRank(hero),masteryCost=p.HeroMasteryCost(hero);
            progressionLabels[EditorialUi.ProgressionActive].text="AKTYWNA KLASA / "+HeroRules.Name(hero).ToUpperInvariant()+"\n"+EditorialUi.Form(hero)+" • "+EditorialUi.Stat(hero,0)+" • ruch "+EditorialUi.Stat(hero,1)+"\nŚCIEŻKA "+path+"/3 • "+xp+" XP\n"+ClassAffinity.NextText(xp)+"\nMISTRZOSTWO "+mastery+"/3 • "+(masteryCost<0?"MAKS.":masteryCost+" PD");
            progressionLabels[EditorialUi.ProgressionNext].text=next<0?"CEL / KOLEKCJA KLAS\n"+EditorialUi.ProgressionHeroRequirement(p,next):
                "CEL / "+HeroRules.Name(next).ToUpperInvariant()+"\n"+EditorialUi.Form(next)+"\n"+EditorialUi.ProgressionHeroRequirement(p,next)+"\nWZGLĘDEM AKTYWNEJ KLASY\n"+EditorialUi.ProgressionCompare(hero,next);
            progressionLabels[EditorialUi.ProgressionTraining].text=p.Points>0?"TALENTY / +"+p.Points+" PKT":"TALENTY";
            progressionLabels[EditorialUi.ProgressionForge].text="KUŹNIA / "+p.credits+" PD";
        }
        void ReturnToLobby(){
            if(progressionReturn){OpenProgression();return;}
            menuCard.SetActive(true);RefreshAccount();ReflowMenu();
        }
        void BuildTraining(){
            var panel=Panel(overlay.transform,"Dziedzictwo",Mid,Mid,Vector2.zero,new Vector2(678,458),Ink);
            panel.sprite=plate;trainingCard=panel.gameObject;
            Label(panel.transform,"DZIEDZICTWO",26,Gold,new Vector2(0,191),new Vector2(620,40)).fontStyle=FontStyle.Bold;
            bankLabel=Label(panel.transform,"",16,Ice,new Vector2(0,156),new Vector2(620,30));
            for(int i=0;i<talents.Length;i++){
                int index=i;
                var row=Panel(panel.transform,talents[i],Mid,Mid,new Vector2(0,104-i*51),new Vector2(612,46),Slate);
                var glyph=Panel(row.transform,"Runa",Mid,Mid,new Vector2(-278,0),new Vector2(36,36),Gold);
                glyph.sprite=Emblem(i==0?3:i==1?0:i==2?1:i==3?4:2);glyph.raycastTarget=false;
                training[i]=Label(row.transform,"",15,ivory,new Vector2(-21,0),new Vector2(455,42));
                training[i].alignment=TextAnchor.MiddleLeft;
                var add=MenuButton(row.transform,"+",new Vector2(256,0),new Vector2(82,43),Gold,Ink,()=>{
                    if(game.SpendEcho(index)){confirmRefund=false;RefreshTraining();}
                });
                trainingButtons[i]=add.transform.parent.GetComponent<Button>();
            }
            records=Label(panel.transform,"",14,ivory,new Vector2(0,-144),new Vector2(640,28));
            refund=MenuButton(panel.transform,"ODZYSKAJ PUNKTY",new Vector2(-145,-188),new Vector2(280,44),Slate,ivory,()=>{
                if(!confirmRefund){confirmRefund=true;refund.text="POTWIERDŹ ZWROT";return;}
                game.ResetEchoes();confirmRefund=false;RefreshTraining();
            });refund.fontSize=15;
            trainingBack=MenuButton(panel.transform,"WRÓĆ",new Vector2(145,-188),new Vector2(280,44),Gold,Ink,()=>{
                trainingCard.SetActive(false);ReturnToLobby();
            });trainingBack.fontSize=16;
            trainingCard.SetActive(false);
        }
        void BuildWorkshop(){
            var panel=Panel(overlay.transform,"Kuźnia Otchłani",Mid,Mid,Vector2.zero,new Vector2(700,458),Ink);panel.sprite=plate;shopCard=panel.gameObject;
            Label(panel.transform,"KUŹNIA OTCHŁANI",29,Gold,new Vector2(0,185),new Vector2(660,50)).fontStyle=FontStyle.Bold;
            shopBalance=Label(panel.transform,"",16,Ice,new Vector2(0,145),new Vector2(650,30));
            for(int i=0;i<EmberProfile.ShopItems;i++){
                int index=i;
                var row=Panel(panel.transform,"Runic upgrade "+i,Mid,Mid,new Vector2(0,75-i*77),new Vector2(640,68),Slate);
                var emblem=Panel(row.transform,"Runic sigil",Mid,Mid,new Vector2(-282,0),new Vector2(43,43),i==0?Gold:i==1?Ice:new Color(.8f,.55f,1));emblem.sprite=Emblem(i==0?5:i==1?4:3);emblem.raycastTarget=false;
                shopRows[i]=Label(row.transform,"",16,ivory,new Vector2(-36,0),new Vector2(445,61));shopRows[i].alignment=TextAnchor.MiddleLeft;
                shopPrices[i]=MenuButton(row.transform,"",new Vector2(244,0),new Vector2(125,46),Gold,Ink,()=>{if(forgePage==2?game.SelectCore(index+1):forgePage==1?game.SelectSigil(index+1):game.BuyShop(index))RefreshWorkshop();});shopPrices[i].fontSize=15;shopBuy[i]=shopPrices[i].transform.parent.GetComponent<Button>();
            }
            sigilPage=MenuButton(panel.transform,"",new Vector2(-159,-143),new Vector2(308,40),Slate,Ice,()=>{forgePage=(forgePage+1)%3;RefreshWorkshop();});
            sigilPage.fontSize=15;
            MenuButton(panel.transform,"KLASY BOHATERÓW",new Vector2(159,-143),new Vector2(308,40),Slate,Gold,OpenHeroes).fontSize=15;
            MenuButton(panel.transform,"KODEKS",new Vector2(81,-189),new Vector2(148,43),Slate,Ice,OpenCodex).fontSize=16;
            MenuButton(panel.transform,"RANKING",new Vector2(-81,-189),new Vector2(148,43),Slate,Gold,OpenRanking).fontSize=16;
            MenuButton(panel.transform,"TALENTY (PD)",new Vector2(-243,-189),new Vector2(148,43),Slate,Ice,OpenTraining).fontSize=16;
            shopBack=MenuButton(panel.transform,"WRÓĆ",new Vector2(243,-189),new Vector2(148,43),Gold,Ink,()=>{shopCard.SetActive(false);ReturnToLobby();});shopBack.fontSize=16;
            shopCard.SetActive(false);
        }
        void BuildHeroes(){
            var panel=Panel(overlay.transform,"Kult bohaterów",Mid,Mid,Vector2.zero,new Vector2(800,500),Ink);heroCard=panel.gameObject;
            heroTitle=Label(panel.transform,"KULT BOHATERÓW",24,Gold,Vector2.zero,new Vector2(220,42));heroTitle.fontStyle=FontStyle.Bold;
            heroFunds=Label(panel.transform,"",15,ivory,Vector2.zero,new Vector2(220,25));
            for(int i=0;i<HeroRules.Count;i++){
                int index=i;heroSigils[i]=MakeClassSigil(i);
                heroRoster[i]=MenuButton(panel.transform,HeroRules.Name(i).ToUpperInvariant(),Vector2.zero,new Vector2(200,42),Slate,ivory,()=>{heroPage=index;RefreshHeroes();});
                heroRoster[i].fontSize=13;heroRoster[i].resizeTextForBestFit=true;heroRoster[i].resizeTextMinSize=11;heroRoster[i].resizeTextMaxSize=13;heroRoster[i].alignment=TextAnchor.MiddleLeft;
                var row=heroRoster[i].transform.parent;
                var mark=heroMarks[i]=Panel(row,"Herb klasy",Mid,Mid,Vector2.zero,new Vector2(35,35),heroColors[i]);mark.sprite=heroSigils[i];mark.raycastTarget=false;
                heroRosterState[i]=Label(row,"",10,Ice,Vector2.zero,new Vector2(148,15));heroRosterState[i].resizeTextForBestFit=true;heroRosterState[i].resizeTextMinSize=9;heroRosterState[i].resizeTextMaxSize=10;heroRosterState[i].alignment=TextAnchor.MiddleLeft;heroRosterState[i].raycastTarget=false;
            }
            heroEmblem=Panel(panel.transform,"Herb wybranej klasy",Mid,Mid,Vector2.zero,new Vector2(76,76),Gold);heroEmblem.raycastTarget=false;
            heroName=Label(panel.transform,"",30,ivory,Vector2.zero,new Vector2(460,48));heroName.fontStyle=FontStyle.Bold;
            heroDetail=Label(panel.transform,"",16,Gold,Vector2.zero,new Vector2(450,28));
            heroPassive=Label(panel.transform,"",14,ivory,Vector2.zero,new Vector2(510,40));
            heroPassive.resizeTextForBestFit=true;heroPassive.resizeTextMinSize=10;heroPassive.resizeTextMaxSize=14;
            for(int i=0;i<4;i++){
                heroStatNames[i]=Label(panel.transform,EditorialUi.StatLabels[i],10,new Color(.73f,.64f,.60f),Vector2.zero,new Vector2(118,20));
                heroStats[i]=Label(panel.transform,"",21,Ice,Vector2.zero,new Vector2(118,32));heroStats[i].fontStyle=FontStyle.Bold;
            }
            heroPowerDetail=Label(panel.transform,"",15,Ice,Vector2.zero,new Vector2(510,65));
            heroPowerDetail.resizeTextForBestFit=true;heroPowerDetail.resizeTextMinSize=11;heroPowerDetail.resizeTextMaxSize=15;
            heroStatus=Label(panel.transform,"",14,ivory,Vector2.zero,new Vector2(510,48));
            heroStatus.resizeTextForBestFit=true;heroStatus.resizeTextMinSize=10;heroStatus.resizeTextMaxSize=14;
            heroAction=MenuButton(panel.transform,"",Vector2.zero,new Vector2(460,48),Gold,Ink,()=>{if(game.Profile.HeroUnlocked(heroPage))game.EquipHero(heroPage);else if(game.BuyHero(heroPage))game.EquipHero(heroPage);RefreshHeroes();});
            heroMastery=MenuButton(panel.transform,"",Vector2.zero,new Vector2(214,52),Slate,Ice,()=>{game.BuyHeroMastery(heroPage);RefreshHeroes();});
            heroMastery.fontSize=13;heroMastery.resizeTextForBestFit=true;heroMastery.resizeTextMinSize=10;heroMastery.resizeTextMaxSize=13;
            heroBack=MenuButton(panel.transform,"← WRÓĆ",Vector2.zero,new Vector2(200,46),Slate,ivory,()=>{heroCard.SetActive(false);if(heroFromWorkshop)OpenWorkshop();else ReturnToLobby();});
            heroBack.fontSize=14;heroAction.fontSize=18;heroAction.resizeTextForBestFit=true;heroAction.resizeTextMinSize=11;heroAction.resizeTextMaxSize=18;heroCard.SetActive(false);
        }
        Sprite MakeClassSigil(int hero){
            const int n=96;var tex=assets.Own(new Texture2D(n,n,TextureFormat.RGBA32,false));tex.filterMode=FilterMode.Bilinear;
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float dx=(x-47.5f)/47.5f,dy=(y-47.5f)/47.5f,r=Mathf.Sqrt(dx*dx+dy*dy),a=Mathf.Atan2(dy,dx);
                bool rim=Mathf.Abs(r-.84f)<.024f||(r>.72f&&r<.79f&&Mathf.Abs(Mathf.Sin(a*7))<.19f);
                bool glyph=hero==0?Mathf.Abs(dx)<.045f&&Mathf.Abs(dy)<.62f||Mathf.Abs(dy+.27f)<.035f&&Mathf.Abs(dx)<.28f:
                    hero==1?Mathf.Abs(dy-(Mathf.Abs(dx)*.8f-.18f))<.045f&&Mathf.Abs(dx)<.60f||Mathf.Abs(dy-(Mathf.Abs(dx)*.8f+.17f))<.045f&&Mathf.Abs(dx)<.35f:
                    hero==2?r<.55f&&Mathf.Abs(Mathf.Sin(a*4))<.15f||Mathf.Abs(r-.24f)<.04f:
                    hero==3?Mathf.Abs(Mathf.Abs(dx)+Mathf.Abs(dy)-.54f)<.05f||Mathf.Abs(dx)<.036f&&Mathf.Abs(dy)<.62f:
                    hero==4?Mathf.Abs(Mathf.Sqrt((dx+.17f)*(dx+.17f)+(dy+.03f)*(dy+.03f))-.48f)<.05f&&dx<.20f||Mathf.Abs(dx-.18f)<.04f&&dy<.20f&&dy>-.60f:
                    hero==5?Mathf.Abs(Mathf.Sqrt(dx*dx+(dy*1.65f)*(dy*1.65f))-.55f)<.048f||r<.20f||Mathf.Abs(dx)<.03f&&Mathf.Abs(dy)<.57f:
                    Mathf.Abs(Mathf.Abs(dx)*.9f+Mathf.Abs(dy-.04f)-.56f)<.047f||Mathf.Abs(dy+.18f)<.044f&&Mathf.Abs(dx)<.40f||Mathf.Abs(dx)<.032f&&Mathf.Abs(dy)<.5f;
                pixels[y*n+x]=new Color32(255,255,255,(byte)(glyph?255:rim?155:0));
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return assets.Own(Sprite.Create(tex,new Rect(0,0,n,n),Mid,100));
        }
        void LayoutHeroes(){
            var size=menuRoot.rect.size;if(size.x<=16||size.y<=16)return;
            bool tall=EditorialUi.Portrait(size.x,size.y);heroTall=tall;heroLayoutReady=true;
            var card=(RectTransform)heroCard.transform;card.sizeDelta=new Vector2(tall?520:800,tall?900:500);
            Place(heroTitle.rectTransform,new EditorialUi.Cell(tall?0:-274,tall?417:212,tall?470:224,42));
            Place(heroFunds.rectTransform,new EditorialUi.Cell(tall?0:-274,tall?374:175,tall?470:220,30));
            for(int i=0;i<HeroRules.Count;i++){
                var cell=EditorialUi.HeroRow(i,tall);
                Place((RectTransform)heroRoster[i].transform.parent,cell);
                Place(heroRoster[i].rectTransform,new EditorialUi.Cell(18,7,cell.W-52,21));
                Place(heroRosterState[i].rectTransform,new EditorialUi.Cell(18,-10,cell.W-52,13));
                Place(heroMarks[i].rectTransform,new EditorialUi.Cell(-cell.W*.5f+22,0,32,32));
            }
            Place(heroEmblem.rectTransform,new EditorialUi.Cell(tall?-173:-98,tall?70:141,76,76));
            Place(heroName.rectTransform,new EditorialUi.Cell(tall?50:138,tall?79:207,tall?350:450,44));
            Place(heroDetail.rectTransform,new EditorialUi.Cell(tall?50:152,tall?37:142,tall?350:400,28));
            Place(heroPassive.rectTransform,new EditorialUi.Cell(tall?0:129,tall?-8:95,tall?460:510,42));
            for(int i=0;i<4;i++){
                float x=tall?-116+i%2*232:-64+i*128,y=tall?-54-i/2*55:45;
                Place(heroStatNames[i].rectTransform,new EditorialUi.Cell(x,y,tall?210:120,18));
                Place(heroStats[i].rectTransform,new EditorialUi.Cell(x,y-23,tall?210:120,27));
            }
            Place(heroPowerDetail.rectTransform,new EditorialUi.Cell(tall?0:129,tall?-190:-43,tall?460:510,66));
            Place(heroStatus.rectTransform,new EditorialUi.Cell(tall?0:129,tall?-270:-116,tall?460:510,58));
            Place((RectTransform)heroAction.transform.parent,new EditorialUi.Cell(tall?-118:17,tall?-333:-188,tall?224:214,52),heroAction);
            Place((RectTransform)heroMastery.transform.parent,new EditorialUi.Cell(tall?118:241,tall?-333:-188,tall?224:214,52),heroMastery);
            Place((RectTransform)heroBack.transform.parent,new EditorialUi.Cell(tall?0:-274,tall?-407:-214,tall?460:200,46),heroBack);
            FitCard(heroCard,menuRoot.rect);
        }
        void OpenHeroes(){
            if(!game.AtRest)return;heroPage=game.Profile.selectedHero;heroFromWorkshop=shopCard.activeSelf;
            progressionCard.SetActive(false);menuCard.SetActive(false);shopCard.SetActive(false);heroCard.SetActive(true);heroBack.text=heroFromWorkshop?"← WRÓĆ DO KUŹNI":"← WRÓĆ DO MENU";
            if(progressionReturn&&!heroFromWorkshop)heroBack.text="WRÓĆ DO ROZWOJU";LayoutHeroes();RefreshHeroes();ReflowMenu();if(progressionReturn)FocusMenu(heroRoster[heroPage]);
        }
        public bool VerifySmokeHeroPanel(int hero,bool buy){
            if(!game.SmokeMode||!game.AtRest||hero<0||hero>=HeroRules.Count)return false;
            OpenHeroes();
            // The whole roster is directly navigable; no hidden arrow-only class.
            for(int i=0;i<HeroRules.Count;i++){
                heroRoster[i].transform.parent.GetComponent<Button>().onClick.Invoke();
                if(heroPage!=i||heroEmblem.sprite!=heroSigils[i]||heroDetail.text.IndexOf(EditorialUi.Form(i).ToUpperInvariant(),System.StringComparison.Ordinal)<0)return false;
                for(int stat=0;stat<4;stat++)if(heroStats[stat].text!=EditorialUi.Stat(i,stat))return false;
            }
            heroRoster[hero].transform.parent.GetComponent<Button>().onClick.Invoke();
            bool wasUnlocked=game.Profile.HeroUnlocked(hero);int credits=game.Profile.credits;
            var button=heroAction.transform.parent.GetComponent<Button>();
            if(!button.interactable||!heroCard.activeSelf||!VerifySmokeMenuBounds()||!heroName.text.Contains(HeroRules.Name(hero).ToUpperInvariant()))return false;
            button.onClick.Invoke();
            return game.Profile.selectedHero==hero&&game.Profile.HeroUnlocked(hero)&&game.Profile.credits==credits-(!wasUnlocked&&buy?HeroRules.Cost(hero):0)&&heroAction.text=="WYBRANO"&&!button.interactable;
        }
        public bool VerifySmokeHeroMastery(){
            if(!game.SmokeMode||!game.AtRest)return false;
            game.Profile.credits=500;codexCard.SetActive(false);OpenHeroes();heroPage=0;RefreshHeroes();
            int before=game.Profile.HeroMasteryRank(0),cost=game.Profile.HeroMasteryCost(0),credits=game.Profile.credits;
            var button=heroMastery.transform.parent.GetComponent<Button>();
            // Verify that the real class dossier displays a class-specific, earned path independently of paid mastery.
            var profile=game.Profile;profile.RepairHeroes();int priorPath=profile.heroAffinity[0];profile.heroAffinity[0]=61;RefreshHeroes();
            bool pathVisible=heroStatus.text.Contains("ŚCIEŻKA 1/3")&&heroStatus.text.Contains("61 XP")&&heroStatus.text.Contains("180 XP")&&heroStatus.text.Contains("+36 PD")&&heroStatus.text.Contains("ULT +1 co 3")&&VerifySmokeMenuBounds();
            profile.heroAffinity[0]=priorPath;RefreshHeroes();if(!pathVisible)return false;
            Debug.Log("EMBER CLASS PATH PASS: earned affinity, next reward and class ULT cadence displayed separately from mastery");
            if(cost<0||!button.interactable||!VerifySmokeMenuBounds())return false;
            button.onClick.Invoke();
            return game.Profile.HeroMasteryRank(0)==before+1&&game.Profile.credits==credits-cost&&heroMastery.text.Contains((before+1)+"/3")&&VerifySmokeMenuBounds();
        }
        void RefreshHeroes(){
            var p=game.Profile;bool unlocked=p.HeroUnlocked(heroPage),selected=p.selectedHero==heroPage;
            int achievement=HeroRules.RequiredAchievement(heroPage);bool earned=achievement<0||p.HasAchievement(achievement);
            heroName.text=HeroRules.Name(heroPage).ToUpperInvariant();heroDetail.text="BROŃ STARTOWA  •  "+EditorialUi.Form(heroPage).ToUpperInvariant();
            heroEmblem.sprite=heroSigils[heroPage];heroEmblem.color=heroColors[heroPage];heroPowerDetail.text=("ULT  /  "+ClassPower.Name(heroPage))+"\n"+ClassPower.Describe(heroPage)+"\n"+perks[(int)RelicRules.AwakeningGift(heroPage)]+" • "+RelicRules.Awakening(heroPage);
            heroPassive.text="PASYWNE: "+EditorialUi.Passive(heroPage);
            var classGift=ClassMastery.Gift(heroPage);if((int)classGift>=0)heroPassive.text+="\nDAR W PRÓBIE: "+perks[(int)classGift]+" • +"+EditorialUi.RunGiftBonus(heroPage)+"% BRONI / RANGA";
            for(int i=0;i<heroStats.Length;i++){heroStats[i].text=EditorialUi.Stat(heroPage,i);heroStats[i].color=heroStats[i].text.StartsWith("+")?Ice:ivory;}
            heroFunds.text="SALDO  "+p.credits+" PD";
            heroStatus.text=unlocked?(selected?"AKTYWNA KLASA":"ODBLOKOWANO"):"KOSZT  "+HeroRules.Cost(heroPage)+" PD"+(earned?"":"\n"+ArenaCodex.Achievement(achievement)+" — "+ArenaCodex.Objective(achievement));
            if(unlocked){
                int xp=p.HeroAffinityXP(heroPage),rank=p.HeroAffinityRank(heroPage),cadence=ClassAffinity.KillCadence(rank);
                heroStatus.text+="  •  ŚCIEŻKA "+rank+"/3  •  "+xp+" XP\n"+ClassAffinity.NextText(xp);
                heroStatus.text+="\n"+(cadence>0?(cadence==1?"ULT +1 / cel":"ULT +1 co "+cadence+" cele")+"  •  BOSS +"+rank:"RANGI PRZYSPIESZAJĄ ULT");
            }
            int masteryRank=p.HeroMasteryRank(heroPage),masteryCost=p.HeroMasteryCost(heroPage);
            heroMastery.text="MISTRZ. "+masteryRank+"/3  +"+EditorialUi.MasteryBonus(heroPage,masteryRank)+"%\n"+(masteryCost<0?(unlocked?"MAKSIMUM":"ODBLOKUJ KLASĘ"):masteryCost+" PD  •  +"+EditorialUi.MasteryBonus(heroPage,1)+"% BRONI START.");
            heroMastery.transform.parent.GetComponent<Button>().interactable=masteryCost>=0&&p.credits>=masteryCost;
            heroAction.text=selected?"WYBRANO":unlocked?"WYBIERZ":"ODBLOKUJ / "+HeroRules.Cost(heroPage)+" PD";
            heroAction.transform.parent.GetComponent<Button>().interactable=!selected&&(unlocked||earned&&p.credits>=HeroRules.Cost(heroPage));
            for(int i=0;i<HeroRules.Count;i++){
                bool owned=p.HeroUnlocked(i);heroRosterState[i].text=p.selectedHero==i?"AKTYWNA":owned?"DOSTĘPNA":HeroRules.Cost(i)+" PD / BLOKADA";
                heroRoster[i].transform.parent.GetComponent<Image>().color=i==heroPage?new Color(.31f,.16f,.075f):Slate;
                heroRoster[i].color=i==heroPage?Gold:ivory;heroRosterState[i].color=owned?Ice:new Color(.76f,.64f,.58f);
            }
        }
        void SetFps(bool show){fpsEnabled=show;fpsLabel.gameObject.SetActive(show);if(!game.SmokeMode){PlayerPrefs.SetInt("emberarena.showfps",show?1:0);PlayerPrefs.Save();}if(show)fpsLabel.text=measuredFps+" FPS • "+game.Renderer.Width+"×"+game.Renderer.Height;}
        public bool VerifySmokeFps(){if(!game.SmokeMode)return false;SetFps(true);return fpsLabel.gameObject.activeSelf&&fpsLabel.text.Contains("FPS");}
        void BuildRunStats(){
            var panel=Panel(overlay.transform,"Statystyki próby",Mid,Mid,Vector2.zero,new Vector2(700,515),Ink);panel.sprite=plate;statsCard=panel.gameObject;
            Label(panel.transform,"DARY I STATYSTYKI",29,Gold,new Vector2(0,214),new Vector2(660,50)).fontStyle=FontStyle.Bold;
            Label(panel.transform,"AKTYWNE DARY",17,Ice,new Vector2(-164,166),new Vector2(304,30));Label(panel.transform,"OBECNA PRÓBA",17,Ice,new Vector2(164,166),new Vector2(304,30));
            statsDary=Label(panel.transform,"",15,ivory,new Vector2(-164,-15),new Vector2(304,330));statsDary.alignment=TextAnchor.UpperLeft;
            statsRun=Label(panel.transform,"",14,ivory,new Vector2(164,-15),new Vector2(304,330));statsRun.alignment=TextAnchor.UpperLeft;
            MenuButton(panel.transform,"WRÓĆ DO PAUZY",new Vector2(0,-220),new Vector2(300,43),Gold,Ink,()=>{statsCard.SetActive(false);menuCard.SetActive(true);}).fontSize=16;statsCard.SetActive(false);
        }
        void OpenRunStats(){
            if(!game.Paused)return;menuCard.SetActive(false);statsCard.SetActive(true);var r=game.Relics;var a=new System.Text.StringBuilder();
            for(int i=0;i<perks.Length;i++){int rank=r.Rank((PerkKind)i);if(rank>0)a.Append(perks[i]).Append(" ×").Append(rank).AppendLine();}
            if(a.Length==0)a.AppendLine("Brak aktywnych darów.");
            for(int i=0;i<RelicRules.SynergyCount;i++)if(r.HasSynergy(i))a.AppendLine("• "+RelicRules.SynergyName(i));
            a.AppendLine().AppendLine("RELIKTY CZASOWE");bool active=false;string[] names={"Zasłona","Przyspieszenie","Grawitacja"};for(int i=0;i<3;i++){float left=r.Remaining((RelicKind)i);if(left>0){active=true;a.Append(names[i]).Append(" / ").Append(Mathf.CeilToInt(left)).AppendLine(" s");}}if(!active)a.AppendLine("Brak aktywnych reliktów.");
            statsDary.text=a.ToString();statsRun.text="CZAS  "+game.GameTime.ToString("0.0")+" s\nETAP  "+game.Stages.Stage+"/5 / FALA "+game.WaveNumber+"\nRANGA  "+RunRanking.Rank(game.RankedScore)+" / "+game.RankedScore+" PKT\nPŻ  "+game.Vitality.Hp+" / "+game.Vitality.Capacity+"\nPOKONANI  "+game.Score.Kills+" / BOSSY "+game.Rewards.Bosses+"\nKLEJNOTY  "+game.Rules.Gems+" / MOC "+game.Rules.Level+"\nNAJLEPSZA SERIA  ×"+game.Score.PeakCombo+"\nDARY WYBRANE  "+r.Picks+"\nPD DO ZAPISU  "+game.Rewards.Preview(game.GameTime)+(r.Pact==PactKind.None?"":"\n"+PactRules.Name(r.Pact)+"\n"+PactRules.Terms(r.Pact));
            var d=game.Diagnostics;
            statsRun.text+="\nEWOLUCJA  "+Seconds(d.FirstEvolution)+"  /  ULT GOT. "+Seconds(d.FirstReady)+"\nULT UŻYTE  "+Seconds(d.FirstCast)+"\nPD 60/120/180 s  "+Points(d.PointsAt(0))+" / "+Points(d.PointsAt(1))+" / "+Points(d.PointsAt(2));
            if(d.Frames>=10){
                int cap=game.DiagnosticCap>0?game.DiagnosticCap:60;
                statsRun.text+="\nKLATKI  "+d.Frames+" / P50 "+d.P50Ms.ToString("0.0")+" ms\nP95 "+d.P95Ms.ToString("0.0")+" ms"+(game.DiagnosticCap>0?" • spóźn. "+d.LatePercent(cap).ToString("0")+"% ("+cap+" FPS)":" • bez limitu FPS");
            }else statsRun.text+="\nKLATKI  za mało próbek";
            ReflowMenu();
        }
        static string Seconds(float value)=>value<0?"—":value.ToString("0.0")+" s";
        static string Points(int value)=>value<0?"—":value.ToString();
        public bool VerifySmokeStats(){if(!game.SmokeMode)return false;OpenRunStats();return statsCard.activeSelf&&statsRun.text.Contains("RANGA")&&statsDary.text.Contains("RELIKTY")&&statsRun.text.Contains("PD 60/120/180")&&statsRun.text.Contains("KLATKI")&&(game.Diagnostics.Frames<10||statsRun.text.Contains("P95"))&&statsRun.preferredHeight<=statsRun.rectTransform.rect.height+1&&VerifySmokeMenuBounds();}
        void BuildCodex(){
            var panel=Panel(overlay.transform,"Kodeks Otchłani",Mid,Mid,Vector2.zero,new Vector2(740,500),Ink);panel.sprite=plate;codexCard=panel.gameObject;
            Label(panel.transform,"KODEKS OTCHŁANI",29,Gold,new Vector2(0,211),new Vector2(700,46)).fontStyle=FontStyle.Bold;
            MenuButton(panel.transform,"BESTIARIUSZ",new Vector2(-226,162),new Vector2(215,40),Slate,Ice,()=>{codexTab=0;codexPage=0;RefreshCodex();}).fontSize=16;
            MenuButton(panel.transform,"OSIĄGNIĘCIA",new Vector2(0,162),new Vector2(215,40),Slate,Gold,()=>{codexTab=1;codexPage=0;RefreshCodex();}).fontSize=16;
            MenuButton(panel.transform,"KRONIKA",new Vector2(226,162),new Vector2(215,40),Slate,Gold,()=>{codexTab=2;codexPage=0;RefreshCodex();}).fontSize=16;
            codexSummary=Label(panel.transform,"",15,Ice,new Vector2(-130,115),new Vector2(436,30));
            codexTitleButton=MenuButton(panel.transform,"TYTUŁ",new Vector2(220,115),new Vector2(230,34),Slate,Gold,CycleCodexTitle);codexTitleButton.fontSize=13;
            for(int i=0;i<5;i++){
                var row=Panel(panel.transform,"Kodeks wpis "+i,Mid,Mid,new Vector2(0,70-i*55),new Vector2(680,51),new Color(.095f,.07f,.12f,.96f));row.sprite=plate;codexRows[i]=row.gameObject;
                var link=specimenLinks[i]=row.gameObject.AddComponent<Button>();link.targetGraphic=row;int slot=i;link.onClick.AddListener(()=>OpenSpecimen(codexPage*5+slot));
                codexName[i]=Label(row.transform,"",17,ivory,new Vector2(-86,12),new Vector2(470,25));codexName[i].alignment=TextAnchor.MiddleLeft;codexName[i].fontStyle=FontStyle.Bold;
                codexDetail[i]=Label(row.transform,"",13,new Color(.83f,.79f,.80f),new Vector2(-86,-10),new Vector2(470,25));codexDetail[i].alignment=TextAnchor.MiddleLeft;
                codexStatus[i]=Label(row.transform,"",15,Ice,new Vector2(255,0),new Vector2(165,43));codexStatus[i].fontStyle=FontStyle.Bold;
            }
            MenuButton(panel.transform,"‹",new Vector2(-270,-218),new Vector2(100,42),Slate,ivory,()=>ChangeCodexPage(-1)).fontSize=22;
            codexPageText=Label(panel.transform,"",15,Ice,new Vector2(-135,-218),new Vector2(130,36));
            MenuButton(panel.transform,"›",new Vector2(0,-218),new Vector2(100,42),Slate,ivory,()=>ChangeCodexPage(1)).fontSize=22;
            MenuButton(panel.transform,"WRÓĆ DO KUŹNI",new Vector2(205,-218),new Vector2(235,42),Gold,Ink,OpenWorkshop).fontSize=15;BuildSpecimen(panel.transform);codexCard.SetActive(false);
        }
        void OpenCodex(){if(!game.AtRest)return;CloseSpecimen();shopCard.SetActive(false);rankingCard.SetActive(false);menuCard.SetActive(false);trainingCard.SetActive(false);codexCard.SetActive(true);codexTab=0;codexPage=0;RefreshCodex();ReflowMenu();}
        void BuildSpecimen(Transform parent){
            var panel=Panel(parent,"Karta istoty / atlas",Mid,Mid,Vector2.zero,new Vector2(740,500),new Color(.037f,.023f,.031f,1));panel.sprite=plate;specimenCard=panel.gameObject;
            specimenName=Label(panel.transform,"",28,Gold,Vector2.zero,Vector2.one);specimenName.fontStyle=FontStyle.Bold;
            specimenRole=Label(panel.transform,"",14,Ice,Vector2.zero,Vector2.one);
            var image=new GameObject("Prawdziwy model 3D",typeof(RectTransform),typeof(RawImage),typeof(BestiaryPreview));image.transform.SetParent(panel.transform,false);specimenImage=image.GetComponent<RawImage>();specimenImage.rectTransform.anchorMin=specimenImage.rectTransform.anchorMax=Mid;specimenPreview=image.GetComponent<BestiaryPreview>();specimenPreview.Setup(game,specimenImage);
            specimenLegend=Label(panel.transform,"",13,Ice,Vector2.zero,Vector2.one);
            specimenAttack=Label(panel.transform,"",17,ivory,Vector2.zero,Vector2.one);specimenWeak=Label(panel.transform,"",17,Gold,Vector2.zero,Vector2.one);specimenTactic=Label(panel.transform,"",17,Ice,Vector2.zero,Vector2.one);specimenMastery=Label(panel.transform,"",15,ivory,Vector2.zero,Vector2.one);
            foreach(var text in new[]{specimenAttack,specimenWeak,specimenTactic,specimenMastery}){text.alignment=TextAnchor.MiddleLeft;text.resizeTextForBestFit=true;text.resizeTextMinSize=13;text.resizeTextMaxSize=text.fontSize;text.verticalOverflow=VerticalWrapMode.Truncate;}
            var progress=Panel(panel.transform,"Ślad mistrzostwa",Mid,Mid,Vector2.zero,Vector2.one,new Color(.17f,.09f,.12f));specimenTrack=progress.rectTransform;specimenProgress=Panel(progress.transform,"Odczytane ślady",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,Gold);specimenProgress.raycastTarget=false;specimenProgress.rectTransform.anchorMax=Vector2.up;
            specimenLeft=MenuButton(panel.transform,"↶",Vector2.zero,new Vector2(82,40),Slate,Gold,()=>specimenPreview.Rotate(-35));specimenLeft.fontSize=22;
            specimenRight=MenuButton(panel.transform,"↷",Vector2.zero,new Vector2(82,40),Slate,Gold,()=>specimenPreview.Rotate(35));specimenRight.fontSize=22;
            specimenMarks=MenuButton(panel.transform,"PUNKTY",Vector2.zero,new Vector2(120,40),Slate,Ice,()=>specimenPreview.ToggleMarkers());specimenMarks.fontSize=14;
            specimenBack=MenuButton(panel.transform,"‹  SPIS ISTOT",Vector2.zero,new Vector2(220,42),Gold,Ink,CloseSpecimen);specimenBack.fontSize=16;
            specimenCard.SetActive(false);
        }
        void LayoutSpecimen(bool tall){
            if(!specimenCard)return;specimenTall=tall;var card=(RectTransform)codexCard.transform;card.sizeDelta=tall?new Vector2(480,760):new Vector2(740,500);((RectTransform)specimenCard.transform).sizeDelta=card.sizeDelta;
            Place(specimenName.rectTransform,tall?new EditorialUi.Cell(0,335,448,42):new EditorialUi.Cell(0,212,700,42));
            Place(specimenRole.rectTransform,tall?new EditorialUi.Cell(0,298,440,29):new EditorialUi.Cell(0,178,700,27));
            Place(specimenImage.rectTransform,tall?new EditorialUi.Cell(0,151,248,248):new EditorialUi.Cell(-196,0,290,290));
            Place(specimenLegend.rectTransform,tall?new EditorialUi.Cell(0,13,440,29):new EditorialUi.Cell(-196,-161,305,28));
            Place((RectTransform)specimenLeft.transform.parent,tall?new EditorialUi.Cell(-152, -24,84,38):new EditorialUi.Cell(-292,-196,78,40),specimenLeft);
            Place((RectTransform)specimenMarks.transform.parent,tall?new EditorialUi.Cell(0,-24,160,38):new EditorialUi.Cell(-196,-196,105,40),specimenMarks);
            Place((RectTransform)specimenRight.transform.parent,tall?new EditorialUi.Cell(152,-24,84,38):new EditorialUi.Cell(-100,-196,78,40),specimenRight);
            Place(specimenAttack.rectTransform,tall?new EditorialUi.Cell(0,-82,440,66):new EditorialUi.Cell(160,115,360,68));
            Place(specimenWeak.rectTransform,tall?new EditorialUi.Cell(0,-150,440,66):new EditorialUi.Cell(160,39,360,68));
            Place(specimenTactic.rectTransform,tall?new EditorialUi.Cell(0,-218,440,66):new EditorialUi.Cell(160,-37,360,68));
            Place(specimenMastery.rectTransform,tall?new EditorialUi.Cell(0,-273,440,43):new EditorialUi.Cell(160,-106,360,48));
            Place(specimenTrack,tall?new EditorialUi.Cell(0,-308,440,10):new EditorialUi.Cell(160,-140,360,10));
            Place((RectTransform)specimenBack.transform.parent,tall?new EditorialUi.Cell(0,-350,440,42):new EditorialUi.Cell(160,-196,360,42),specimenBack);
            FitCard(codexCard,menuRoot.rect);
        }
        void OpenSpecimen(int index){
            if(!game.AtRest||codexTab!=0||index<0||index>=ArenaCodex.EnemyCount)return;
            specimenIndex=index;var kind=(EnemyKind)index;int kills=game.Profile.KillsOf(kind);specimenCard.SetActive(true);
            specimenName.text=ArenaCodex.Name(kind).ToUpperInvariant();specimenRole.text="ATLAS / "+BestiaryRules.Threat(kind);
            specimenAttack.text="SYGNAŁ ZAGROŻENIA\n"+BestiaryRules.Attack(kind);specimenWeak.text="SŁABY PUNKT\n"+BestiaryRules.Weak(kind);specimenTactic.text="JAK PRZETRWAĆ\n"+ArenaCodex.Tactic(kind);
            specimenMastery.text="MISTRZOSTWO  "+BestiaryRules.Rank(kind,kills)+"/3 • "+BestiaryRules.Mastery(kind,kills)+"\nPOKONANI "+kills+(BestiaryRules.Rank(kind,kills)==3?" / PEŁNE ARCHIWUM":" / CEL "+BestiaryRules.Next(kind,kills));specimenProgress.rectTransform.anchorMax=new Vector2(BestiaryRules.Progress(kind,kills),1);
            specimenLegend.text=BestiaryRules.HasWeakPoint(kind)?"Złote punkty: położenie słabości":"Brak osobnego słabego punktu";
            specimenMarks.transform.parent.GetComponent<Button>().interactable=BestiaryRules.HasWeakPoint(kind);
            LayoutSpecimen(EditorialUi.Portrait(menuRoot.rect.width,menuRoot.rect.height));specimenPreview.Show(kind);
            if(!specimenPreview.Ready)specimenLegend.text="Podgląd 3D niedostępny";
        }
        void CloseSpecimen(){
            if(!specimenCard)return;specimenIndex=-1;specimenCard.SetActive(false);((RectTransform)codexCard.transform).sizeDelta=new Vector2(740,500);if(codexCard.activeInHierarchy)FitCard(codexCard,menuRoot.rect);
        }
        int CodexItems=>codexTab==2?bellTitles.Length+LoreClock.Count:codexTab==0?ArenaCodex.EnemyCount:ArenaCodex.AchievementCount;
        int CodexPages=>(CodexItems+4)/5;
        void ChangeCodexPage(int delta){codexPage=(codexPage+CodexPages+delta)%CodexPages;RefreshCodex();}
        void CycleCodexTitle(){if(!game.AtRest)return;int n=game.Profile.equippedTitle;for(int i=0;i<=ArenaCodex.AchievementCount;i++){n++;if(n>=ArenaCodex.AchievementCount)n=-1;if(n==-1||game.Profile.HasAchievement(n)){game.SelectTitle(n);break;}}RefreshCodex();}
        void RefreshCodex(){
            var p=game.Profile;codexSummary.text=codexTab==2?"DZWON I SZEPTY  /  FRAGMENTY":codexTab==0?"ODKRYTE "+p.Discovered+" / "+ArenaCodex.EnemyCount+"  •  WYBIERZ ISTOTĘ":"ODZNACZENIA "+p.Achievements+" / "+ArenaCodex.AchievementCount;
            codexTitleButton.text="TYTUŁ: "+p.Title;codexTitleButton.transform.parent.gameObject.SetActive(codexTab==1);
            codexPageText.text=(codexPage+1)+" / "+CodexPages;
            for(int i=0;i<5;i++){
                int index=codexPage*5+i;bool shown=index<CodexItems;codexRows[i].SetActive(shown);specimenLinks[i].interactable=codexTab==0;if(!shown)continue;
                if(codexTab==2){
                    if(index>=bellTitles.Length){
                        int loreIndex=index-bellTitles.Length;bool heard=p.KnowsLore(loreIndex);
                        codexName[i].text=LoreTitles[loreIndex];codexDetail[i].text=heard?LoreRecords[loreIndex]:"Szukaj szeptów podczas prób.";
                        codexStatus[i].text=heard?"ODKRYTO":"NIEZNANE";codexStatus[i].color=heard?Ice:Gold;continue;
                    }
                    bool known=p.KnowsVerse(index);
                    codexName[i].text=bellTitles[index];codexDetail[i].text=known?bellRecords[index]:"Jeszcze nie słyszysz tej części opowieści.";
                    codexStatus[i].text=known?"ODCZYTANO":bellKeys[index];codexStatus[i].color=known?Ice:Gold;
                    continue;
                }
                if(codexTab==0){var kind=(EnemyKind)index;int count=p.KillsOf(kind);codexName[i].text=ArenaCodex.Name(kind);codexDetail[i].text=ArenaCodex.Tactic(kind);codexStatus[i].text=(count>0?"POK. "+count:"NIEODKRYTY")+"  ›";codexStatus[i].color=count>0?Ice:new Color(.65f,.60f,.62f);}
                else{bool achieved=p.HasAchievement(index);codexName[i].text=ArenaCodex.Achievement(index);codexDetail[i].text=ArenaCodex.Objective(index);codexStatus[i].text=achieved?"ZDOBYTE":"+"+ArenaCodex.Reward(index)+" PD";codexStatus[i].color=achieved?Gold:Ice;}
            }
        }
        public bool VerifyLoreCodex(){
            if(!game.SmokeMode||!game.AtRest)return false;
            OpenCodex();codexTab=2;codexPage=1;RefreshCodex();
            return codexCard.activeSelf&&codexStatus[0].text=="ODKRYTO"&&codexStatus[1].text=="NIEZNANE"&&VerifySmokeMenuBounds();
        }
        public bool VerifySmokeBestiaryPixels()=>specimenPreview&&specimenPreview.VerifyRenderedPixels();
        public bool VerifySmokeCodex(bool achievement){
            if(!game.SmokeMode)return false;OpenCodex();codexTab=achievement?1:0;int found=-1;var p=game.Profile;
            if(achievement){for(int i=0;i<ArenaCodex.AchievementCount;i++)if(p.HasAchievement(i)){found=i;break;}if(found<0||!game.SelectTitle(found))return false;}
            else {for(int i=0;i<ArenaCodex.EnemyCount;i++)if(p.KillsOf((EnemyKind)i)>0){found=i;break;}if(found<0)return false;}
            codexPage=found/5;RefreshCodex();var restored=JsonUtility.FromJson<EmberProfile>(JsonUtility.ToJson(p));restored.RepairCodex();
            bool verified=codexCard.activeSelf&&VerifySmokeMenuBounds()&&restored.achievementMask==p.achievementMask&&restored.equippedTitle==p.equippedTitle&&restored.Discovered==p.Discovered&&(achievement?codexStatus[found%5].text=="ZDOBYTE"&&codexTitleButton.text.Contains(ArenaCodex.Achievement(found)):codexStatus[found%5].text.StartsWith("POK. "+p.KillsOf((EnemyKind)found))&&restored.KillsOf((EnemyKind)found)==p.KillsOf((EnemyKind)found));
            if(!verified||achievement)return verified;
            int before=game.Pool.ActiveEnemies;string profile=JsonUtility.ToJson(p);specimenLinks[found%5].onClick.Invoke();
            if(specimenIndex!=found||!specimenPreview.VisualOnly()||!VerifySmokeMenuBounds()||game.Pool.ActiveEnemies!=before)return false;
            CloseSpecimen();OpenSpecimen((int)EnemyKind.AbyssKnight);
            if(!specimenPreview.VisualOnly()||specimenPreview.MarkerCount!=1||!specimenWeak.text.Contains("plecach"))return false;
            specimenPreview.Rotate(35);LayoutSpecimen(true);if(!VerifySmokeMenuBounds())return false;LayoutSpecimen(EditorialUi.Portrait(menuRoot.rect.width,menuRoot.rect.height));
            return JsonUtility.ToJson(p)==profile&&game.Pool.ActiveEnemies==before&&VerifySmokeMenuBounds();
        }
        Text rankingTitle,rankingFoot,rankingBack;
        readonly Text[] missions=new Text[CampaignCatalog.Count];
        bool rankingFromForge;
        void BuildRanking(){
            var card=Panel(overlay.transform,"Sala pamięci",Mid,Mid,Vector2.zero,new Vector2(700,458),Ink);card.sprite=plate;rankingCard=card.gameObject;
            rankingTitle=Label(card.transform,"",29,Gold,new Vector2(0,185),new Vector2(660,50));rankingTitle.fontStyle=FontStyle.Bold;
            rankingHint=Label(card.transform,"",15,Ice,new Vector2(0,140),new Vector2(660,38));
            rankingBody=Label(card.transform,"",19,ivory,new Vector2(0,-4),new Vector2(625,240));rankingBody.alignment=TextAnchor.MiddleCenter;
            for(int i=0;i<missions.Length;i++){
                int id=i;
                var position=new Vector2((i%3-1)*216,74-i/3*78);
                var t=missions[i]=MenuButton(card.transform,"Misja "+(i+1),position,new Vector2(208,69),Slate,ivory,()=>ChooseMission(id));
                t.fontSize=15;t.resizeTextForBestFit=true;t.resizeTextMinSize=12;t.resizeTextMaxSize=15;
            }
            rankingFoot=Label(card.transform,"",14,ivory,new Vector2(0,-145),new Vector2(660,30));
            rankingBack=MenuButton(card.transform,"WRÓĆ",new Vector2(0,-190),new Vector2(290,43),Gold,Ink,()=>{
                rankingCard.SetActive(false);
                if(rankingFromForge)OpenWorkshop();
                else{ReturnToLobby();FocusMenu(prologueButton);}
            });
            rankingBack.fontSize=16;rankingCard.SetActive(false);
        }
        void ChooseMission(int id){
            if(!game.SelectCampaignMission(id))return;
            rankingCard.SetActive(false);progressionReturn=false;
            ReturnToLobby();RefreshRunOptions(true);FocusMenu(actionLabel);
        }
        void OpenRanking(){
            if(!game.AtRest)return;
            rankingFromForge=shopCard.activeSelf;
            shopCard.SetActive(false);trainingCard.SetActive(false);menuCard.SetActive(false);rankingCard.SetActive(true);
            bool campaign=game.SelectedMode==RunOptions.Campaign;
            rankingBack.text=rankingFromForge?"WRÓĆ DO KUŹNI":"WRÓĆ DO MENU";
            rankingBody.gameObject.SetActive(!campaign);
            foreach(var t in missions)t.transform.parent.gameObject.SetActive(campaign);
            if(campaign){
                var p=game.Profile.campaign;var m=CampaignCatalog.At(game.SelectedCampaignMission);
                rankingTitle.text="KAMPANIA   /   WYBÓR MISJI";
                rankingHint.text=p.TotalStars+"/27 GWIAZD   •   "+p.Completed+"/9 MISJI\n"+m.Name+"   /   najlepszy czas "+(p.BestMillisAt(m.Index)>0?(p.BestMillisAt(m.Index)/1000f).ToString("F1")+" s":"—");
                for(int i=0;i<missions.Length;i++){
                    var t=missions[i];var mission=CampaignCatalog.At(i);bool open=p.Unlocked(i),selected=i==m.Index;
                    var button=t.transform.parent.GetComponent<Button>();
                    button.interactable=open;button.image.color=selected?Gold:Slate;
                    t.color=selected?Ink:open?ivory:new Color(.65f,.64f,.69f);
                    t.text=mission.Act+"."+mission.Level+"  "+mission.Name+"\n"+(open?p.StarsAt(i)+"/3  GWIAZD":"ZAMKNIĘTA");
                }
                rankingFoot.text="Wybierz misję, aby sprawdzić jej cel w menu. Ukończ ją, aby odblokować następną.";
                ReflowMenu();FocusMenu(missions[m.Index]);return;
            }
            rankingTitle.text="SALA PAMIĘCI / TOP 5";
            rankingFoot.text="Medale za 30 / 60 / 120 / 180 sekund. Wynik osobny od PD.";
            FocusMenu(rankingBack);
            var data=game.Profile.Records(game.SelectedMode,game.SelectedDifficulty,game.SelectedDay,game.Profile.selectedHero);rankingHint.text=RunOptions.ModeName(game.SelectedMode)+" / "+RunOptions.DifficultyName(game.SelectedDifficulty)+" / "+HeroRules.Name(game.Profile.selectedHero)+"\n"+(data.Length==0?"Zakończ próbę, aby zapisać pierwszy wynik.":"Najlepszy wynik: "+data[0].score+" PKT  •  RANGA "+RunRanking.Rank(data[0].score));
            var lines=new System.Text.StringBuilder();for(int i=0;i<5;i++){if(i<data.Length){var r=data[i];lines.Append(i+1).Append(".  ").Append(RunRanking.Rank(r.score)).Append("  /  ").Append(r.score).Append(" PKT  •  ").Append(r.seconds.ToString("0.0")).Append(" s  •  ETAP ").Append(r.stage).Append("  •  ").Append(RunRanking.MedalName(r.seconds));}else lines.Append(i+1).Append(".  —");if(i<4)lines.AppendLine();}
            rankingBody.text=lines.ToString();ReflowMenu();
        }
        public bool VerifySmokeMissionMenu(){
            if(!game.SmokeMode||game.SelectedMode!=RunOptions.Campaign)return false;
            OpenRanking();
            for(int i=0;i<missions.Length;i++){
                var button=missions[i].transform.parent.GetComponent<Button>();
                if(!button.gameObject.activeSelf||button.interactable!=game.Profile.campaign.Unlocked(i))return false;
            }
            missions[0].transform.parent.GetComponent<Button>().onClick.Invoke();
            return !rankingCard.activeSelf&&menuCard.activeSelf&&game.SelectedCampaignMission==0&&reason.text.Contains(CampaignCatalog.At(0).Name);
        }
        public bool VerifySmokeRanking(){if(!game.SmokeMode)return false;OpenRanking();return rankingCard.activeSelf&&game.Profile.topRuns.Length>0&&rankingBody.text.Contains(game.Profile.topRuns[0].score+" PKT");}
        void OpenWorkshop(){if(!game.AtRest)return;progressionCard.SetActive(false);CloseSpecimen();heroCard.SetActive(false);codexCard.SetActive(false);rankingCard.SetActive(false);menuCard.SetActive(false);trainingCard.SetActive(false);shopCard.SetActive(true);RefreshWorkshop();if(progressionReturn){ReflowMenu();FocusMenu(shopBack);}}
        public void OpenSmokeCores(){if(game.SmokeMode){forgePage=2;OpenWorkshop();}}
        public void OpenSmokeSigils(){if(game.SmokeMode){forgePage=1;OpenWorkshop();}}
        public bool VerifyEchoPreview(){
            if(!game.SmokeMode||!game.AtRest)return false;
            codexCard.SetActive(false);ShowDetails(2);SetPage(3);ReflowMenu();
            var prior=game.Profile;
            string original=game.ExportEcho();
            if(original==null||ShowEchoPreview(original+"!")||!game.PreviewEcho(original,out var incoming))return false;
            incoming.profile.experience+=500;incoming.profile.credits+=75;
            string code=EchoTransfer.Pack(JsonUtility.ToJson(incoming));
            if(!ShowEchoPreview(code)||game.Profile!=prior||!echoConfirm.transform.parent.gameObject.activeInHierarchy)return false;
            echoCancel.transform.parent.GetComponent<Button>().onClick.Invoke();
            return game.Profile==prior&&pendingEcho==null&&ShowEchoPreview(code)&&VerifySmokeMenuBounds();
        }
        public bool VerifyEchoRestore(){
            if(!game.SmokeMode||pendingEcho==null)return false;
            var prior=game.Profile;
            echoConfirm.transform.parent.GetComponent<Button>().onClick.Invoke();
            if(game.Profile.experience!=prior.experience+500||game.Profile.credits!=prior.credits+75||
                !echoUndo.transform.parent.gameObject.activeInHierarchy||!game.Profile.KnowsVerse(4))return false;
            echoUndo.transform.parent.GetComponent<Button>().onClick.Invoke();
            echoConfirm.transform.parent.GetComponent<Button>().onClick.Invoke();
            return game.Profile.experience==prior.experience&&game.Profile.credits==prior.credits&&
                game.Profile.selectedHero==prior.selectedHero&&game.Profile.variantRuns.Length==prior.variantRuns.Length&&
                game.Profile.bellLore==prior.bellLore&&game.Profile.achievementMask==prior.achievementMask;
        }
        public bool VerifyBellCodex(){
            if(!game.SmokeMode||!game.AtRest)return false;
            OpenCodex();codexTab=2;codexPage=0;RefreshCodex();
            return codexCard.activeSelf&&VerifySmokeMenuBounds()&&codexStatus[4].text=="ODCZYTANO";
        }
        public void OpenSmokeWorkshop(){if(game.SmokeMode)OpenWorkshop();}
        void RefreshWorkshop(){
            var p=game.Profile;
            bool sigils=forgePage==1;
            sigilPage.text=forgePage==2?"ULEPSZENIA  ›":sigils?"RDZENIE BRONI  ›":"SYGNETY  ›";
            shopBalance.text=p.credits+" PD    /    "+(forgePage==2?"RDZENIE   •   poziom "+p.Level+"   •   jeden aktywny":sigils?"SYGNETY   •   aktywny tylko jeden":"TRWAŁE ULEPSZENIA   •   zakupy zachowują poziom");
            for(int i=0;i<EmberProfile.ShopItems;i++){
                if(forgePage==2){
                    int id=i+1,level=EmberProfile.CoreLevel(id);
                    bool owned=p.OwnsCore(id),equipped=p.activeCore==id;
                    string title=i==0?"ODŁAMEK LUSTRA":i==1?"GŁÓD RYKOSZETU":"KONTRA ASTRALNA";
                    string hint=i==0?"Zbij pocisk. Salwa do 1,65 s zyska 4 ostrza.":i==1?"Po zabiciu strzał odbija raz do 8 m (55% mocy).":"Idealny unik wysyła 3 gwiazdy za celem.";
                    shopRows[i].color=equipped?Gold:ivory;
                    shopRows[i].text=title+(equipped?"   •   AKTYWNY":"")+"\n"+hint;
                    shopPrices[i].text=p.Level<level?"POZ. "+level:equipped?"ZDEJMIJ":owned||id==1?"ZAŁÓŻ":EmberProfile.CoreCost(id)+" PD";
                    shopBuy[i].interactable=p.Level>=level&&(owned||p.credits>=EmberProfile.CoreCost(id));
                    continue;
                }
                if(sigils){
                    int id=i+1,costPd=EmberProfile.SigilPrice(id);
                    bool owned=p.OwnsSigil(id),equipped=p.activeSigil==id;
                    shopRows[i].color=equipped?Gold:ivory;
                    shopRows[i].text=runeNames[i]+(equipped?"    •    AKTYWNY":"")+"\n"+runeHints[i];
                    shopPrices[i].text=equipped?"ZDEJMIJ":owned?"ZAŁÓŻ":costPd+" PD";
                    shopBuy[i].interactable=owned||p.credits>=costPd;
                    continue;
                }
                shopRows[i].color=ivory;
                string name=i==0?"SERCE OTCHŁANI":i==1?"ZAPAS KRYSZTAŁÓW":"PIERWSZA TARCZA";
                string effect=i==0?"Start: "+p.StartingHp+" PŻ  (+15 / ranga)":i==1?"Start: "+p.StartingGems+" klejnoty  (+2 / ranga)":p.StartingWard?"Osłona pierwszego trafienia aktywna":"Trwała runa: osłona pierwszego trafienia";
                shopRows[i].text=name+"  "+p.shopRanks[i]+"/"+p.ShopCap(i)+"\n"+effect;
                int cost=p.ShopCost(i);shopPrices[i].text=cost<0?"MAKS.":"KUP • "+cost+" PD";
                shopBuy[i].interactable=cost>=0&&p.credits>=cost;
            }
        }
        public void OpenSmokeTraining(){if(game.SmokeMode)OpenTraining();}
        void OpenTraining(){
            if(!game.AtRest)return;
            confirmRefund=false;progressionCard.SetActive(false);menuCard.SetActive(false);shopCard.SetActive(false);trainingCard.SetActive(true);RefreshTraining();if(progressionReturn){ReflowMenu();FocusMenu(trainingBack);}
        }
        void RefreshTraining(){
            var p=game.Profile;
            bankLabel.text="POZ. "+p.Level+"  •  PD ŁĄCZNIE "+p.experience+"  •  PUNKTY TALENTÓW "+p.Points;
            for(int i=0;i<talents.Length;i++){
                int rank=p.ranks[i];
                string effect=i==0?"Obrażenia +"+(rank*6)+"%  •  +6% / pkt":i==1?"Prędkość +"+(rank*3)+"%  •  +3% / pkt":
                    i==2?"Zasięg +"+rank+" m  •  +1 m / pkt":i==3?"Unik co "+p.DashSeconds.ToString("0.00")+" s  •  −0,16 s / pkt":
                    rank==0?"Klejnot za co 12. zabójstwo":"Klejnot za co "+p.BountyInterval+". zabójstwo";
                training[i].text=talents[i]+"   "+rank+"/5     "+effect;
                trainingButtons[i].interactable=p.Points>0&&rank<EmberProfile.MaxRank;
            }
            records.text="Śmierci "+p.deaths+"    /    Pokonani "+p.totalKills+"    /    Bossowie "+p.bosses+"    /    Seria ×"+p.bestCombo;
            refund.text="ODZYSKAJ PUNKTY";
            refund.transform.parent.GetComponent<Button>().interactable=p.Points<p.Level-1;
        }
        static string CampaignGoal(CampaignMission m){
            return "Przetrwaj "+m.Seconds+" s / pokonaj "+m.Kills+
                (m.Gems>0?" / klejnoty "+m.Gems:"")+(m.Evades>0?" / perfekcyjne uniki "+m.Evades:"")+(m.Bells>0?" / Dzwon "+m.Bells:"")+(m.Boss.HasValue?" / "+ArenaCodex.Name(m.Boss.Value):"");
        }
        void RefreshRunOptions(bool explain=false){
            if(!modeSelect||!difficultySelect)return;
            if(prologueButton&&game.AtRest)prologueButton.text=game.SelectedMode==RunOptions.Campaign?"MISJE":game.MainMenu?"PROLOG":"WYNIKI";
            modeSelect.text=RunOptions.ModeName(game.SelectedMode).ToUpperInvariant();
            if(game.SelectedMode==RunOptions.Campaign){
                var p=game.Profile.campaign;var m=CampaignCatalog.At(game.SelectedCampaignMission);
                difficultySelect.text="MISJA "+(m.Index+1)+"/9";
                modeSelect.transform.parent.GetComponent<Button>().interactable=game.AtRest;
                difficultySelect.transform.parent.GetComponent<Button>().interactable=game.AtRest&&p.Completed>0;
                recordLabel.text="GWIAZDKI "+p.TotalStars+"/27 / UKOŃCZONE "+p.Completed+"/9";
                if(explain&&game.AtRest)reason.text="AKT "+m.Act+"/3 • "+m.Name+"\n"+CampaignGoal(m)+"\nGWIAZDKI "+p.StarsAt(m.Index)+"/3 • "+m.ParSeconds+" s • STRATY DO "+m.DamageLimit+" PŻ";
                return;
            }
            difficultySelect.text=RunOptions.DifficultyName(game.SelectedDifficulty).ToUpperInvariant();
            modeSelect.transform.parent.GetComponent<Button>().interactable=game.AtRest;difficultySelect.transform.parent.GetComponent<Button>().interactable=game.AtRest;
            if(explain&&game.AtRest)reason.text=RunOptions.Description(game.SelectedMode,game.SelectedDifficulty);
            if(game.SelectedMode!=0||game.SelectedDifficulty!=0||game.Profile.selectedHero!=0){float record=0;foreach(var row in game.Profile.Records(game.SelectedMode,game.SelectedDifficulty,game.SelectedDay,game.Profile.selectedHero))record=Mathf.Max(record,row.seconds);recordLabel.text="REKORD TRYBU  "+record.ToString("F1")+" s";}
            else recordLabel.text="REKORD PŻ  "+game.BestTime.ToString("F1")+" s   /   KLASYK "+game.ClassicBest.ToString("F1")+" s";
        }
        public bool VerifySmokeRunOptions(){if(!game.SmokeMode||!game.AtRest)return false;RefreshRunOptions();modeSelect.transform.parent.GetComponent<Button>().onClick.Invoke();difficultySelect.transform.parent.GetComponent<Button>().onClick.Invoke();return game.SelectedMode==RunOptions.Rush&&game.SelectedDifficulty==1&&modeSelect.text.Contains("RYTUAŁ")&&difficultySelect.text=="GROZA";}
        void RefreshAccount(){
            RefreshRunOptions();
            var p=game.Profile;if(prologueButton){prologueButton.text=game.Paused?"STATYSTYKI":game.SelectedMode==RunOptions.Campaign?"MISJE":game.MainMenu?"PROLOG":"WYNIKI";}
            account.text="POZ. "+p.Level+"  •  "+(p.Required>0?p.Current+"/"+p.Required+" XP":"MAKS.")+"  •  SALDO "+p.credits+" PD";
            SetAccountProgress();
            heroShortcut.transform.parent.gameObject.SetActive(EditorialUi.MainActionVisible(EditorialUi.Heroes,game.AtRest));progressionShortcut.transform.parent.gameObject.SetActive(EditorialUi.MainActionVisible(EditorialUi.Progression,game.AtRest));
            stateKicker.text=game.Paused?"PRÓBA / PAUZA":game.MainMenu?"WROTA / 01":"KRONIKA / WYNIK";
            modeHeading.text=game.AtRest?"TRYB  /  ZMIEŃ":"BIEŻĄCY TRYB";
            difficultyHeading.text=game.AtRest?"TRUDNOŚĆ  /  ZMIEŃ":"BIEŻĄCA TRUDNOŚĆ";
            menuFooter.text=game.Paused?"WZNÓW WALKĘ LUB ZAKOŃCZ PRÓBĘ Z NAGRODĄ":game.MainMenu?"Kapi-Kluska by Piotr Production":"WYNIKI ZAPISANE  •  ULEPSZ POSTAĆ W SKLEPIE";
            menuFooter.fontStyle=game.MainMenu?FontStyle.BoldAndItalic:FontStyle.Bold;
            menuFooter.color=game.MainMenu?Gold:new Color(.75f,.67f,.61f);
            skillLink.text=game.AtRest?"KUŹNIA / "+p.credits+" PD":"ZAKOŃCZ / +"+game.Rewards.Preview(game.GameTime)+" PD";
        }
        Sprite MakeSeal()
        {
            const int w=128;var tex=assets.Own(new Texture2D(w,w,TextureFormat.RGBA32,false));tex.filterMode=FilterMode.Bilinear;var pixels=new Color32[w*w];
            for(int y=0;y<w;y++)for(int x=0;x<w;x++){
                float dx=(x-63.5f)/63.5f,dy=(y-63.5f)/63.5f,r=Mathf.Sqrt(dx*dx+dy*dy),a=Mathf.Atan2(dy,dx);
                bool mark=Mathf.Abs(r-.84f)<.024f||Mathf.Abs(r-.67f)<.018f||(r>.72f&&r<.82f&&Mathf.Abs(Mathf.Sin(a*8))<.14f);
                bool eye=Mathf.Abs(Mathf.Sqrt(dx*dx+(dy*2.15f)*(dy*2.15f))-.48f)<.04f||Mathf.Abs(r-.20f)<.025f||(Mathf.Abs(dx)<.045f&&Mathf.Abs(dy)<.18f);
                if(mark||eye)pixels[y*w+x]=new Color32(255,255,255,255);
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return assets.Own(Sprite.Create(tex,new Rect(0,0,w,w),new Vector2(.5f,.5f),1));
        }
        Sprite MakeGlyph(int n)
        {
            const int w=18,h=30;
            var tex=assets.Own(new Texture2D(w,h,TextureFormat.RGBA32,false));tex.filterMode=FilterMode.Point;var pixels=new Color32[w*h];
            int[] mask={0x3f,0x06,0x5b,0x4f,0x66,0x6d,0x7d,0x07,0x7f,0x6f,0};
            var segments=new int[,]{{4,25,10,3},{14,15,3,10},{14,4,3,10},{4,1,10,3},{1,4,3,10},{1,15,3,10},{4,13,10,3}};
            if(n==10){for(int y=1;y<5;y++)for(int x=7;x<11;x++)pixels[y*w+x]=new Color32(255,255,255,255);}
            else for(int bit=0;bit<7;bit++)if((mask[n]&(1<<bit))!=0)for(int y=segments[bit,1];y<segments[bit,1]+segments[bit,3];y++)for(int x=segments[bit,0];x<segments[bit,0]+segments[bit,2];x++)pixels[y*w+x]=new Color32(255,255,255,255);
            tex.SetPixels32(pixels);tex.Apply(false,true);return assets.Own(Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,.5f),1));
        }
        void Digits(Transform root,Image[] output,Vector2 center,float size,float spacing)
        {
            for(int i=0;i<output.Length;i++){var image=Panel(root,"Digit",new Vector2(.5f,.5f),new Vector2(.5f,.5f),center+new Vector2((i-3.5f)*spacing*1.6f,0),new Vector2(size*.6f,size),ivory);image.raycastTarget=false;image.sprite=glyphs[i==4?10:0];output[i]=image;}
        }
        void Number(Image[] output,int value,ref int last)
        {
            value=Mathf.Clamp(value,0,9999999);if(last==value)return;last=value;int n=value;
            for(int i=7;i>=0;i--){if(i==4)continue;int digit=n%10;n/=10;if(output[i].sprite!=glyphs[digit])output[i].sprite=glyphs[digit];}
        }
        Image Panel(Transform parent,string label,Vector2 min,Vector2 max,Vector2 pos,Vector2 size,Color c)
        {
            var o=new GameObject(label,typeof(RectTransform),typeof(Image));o.transform.SetParent(parent,false);var r=o.GetComponent<RectTransform>();r.anchorMin=min;r.anchorMax=max;r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;var i=o.GetComponent<Image>();i.color=c;return i;
        }
        Text Label(Transform parent,string value,int size,Color color,Vector2 pos,Vector2 bounds)
        {
            var o=new GameObject("Label",typeof(RectTransform),typeof(Text));o.transform.SetParent(parent,false);var r=o.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=bounds;
            var t=o.GetComponent<Text>();t.font=assets.Font;t.text=value;t.color=color;t.fontSize=size;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return t;
        }
        RectTransform DragZone(Transform root,string label,Vector2 min,Vector2 max,MobileHoldTrigger.Kind kind,PlayerController player,Color c)
        {
            var zone=Panel(root,label,min,max,Vector2.zero,Vector2.zero,c);
            var trigger=zone.gameObject.AddComponent<MobileHoldTrigger>();trigger.Player=player;trigger.Control=kind;
            var zoneCaption=Label(zone.transform,label,15,new Color(.8f,.9f,.96f,.75f),new Vector2(0,kind==MobileHoldTrigger.Kind.Move?-112:55),new Vector2(160,28));if(kind==MobileHoldTrigger.Kind.Look){lookCaption=zoneCaption;lookCaption.rectTransform.sizeDelta=new Vector2(100,28);}
            if(kind==MobileHoldTrigger.Kind.Move){var ring=Panel(zone.transform,"Touch joystick ring",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-55),new Vector2(100,100),new Color(.65f,.92f,.9f,.8f));ring.sprite=pressFrame;ring.raycastTarget=false;var knob=Panel(ring.transform,"Touch joystick thumb",new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(42,42),new Color(.8f,1,.95f,.95f));knob.sprite=touchDisc;knob.raycastTarget=false;trigger.ThumbBase=ring.rectTransform;trigger.ThumbKnob=knob.rectTransform;}
            return zone.rectTransform;
        }
        void ButtonZone(Transform root,string label,Vector2 at,Vector2 size,MobileHoldTrigger.Kind kind,PlayerController player)
        {
            var btn=Panel(root,label,at,at,Vector2.zero,size,new Color(.54f,.34f,.20f,.94f));
            var trigger=btn.gameObject.AddComponent<MobileHoldTrigger>();trigger.Player=player;trigger.Control=kind;
            // Image defaults to a rectangular touch target (threshold zero). Do not invoke the setter on the GPU-only generated disc texture.
            btn.sprite=touchDisc;
            int slot=touchButtons.Count;
            Color accent=kind==MobileHoldTrigger.Kind.Fire?new Color(1,.35f,.13f):
                kind==MobileHoldTrigger.Kind.Dash||kind==MobileHoldTrigger.Kind.Homing?Ice:
                kind==MobileHoldTrigger.Kind.Ultimate?new Color(.84f,.55f,1):Gold;
            btn.color=kind==MobileHoldTrigger.Kind.Fire?new Color(.89f,.22f,.13f,.98f):new Color(.47f,.43f,.52f,.94f);
            // Separately lit icon, text and linear charge indicator. Decoration never steals touches.
            var icon=Panel(btn.transform,"Forged action glyph",new Vector2(.32f,MobileActionStyle.IconBottom),new Vector2(.68f,MobileActionStyle.IconTop),Vector2.zero,Vector2.zero,accent);
            icon.sprite=MakeActionIcon(slot);icon.preserveAspect=true;icon.raycastTarget=false;
            var track=Panel(btn.transform,"Charge channel",new Vector2(.15f,MobileActionStyle.ChargeBottom),new Vector2(.85f,MobileActionStyle.ChargeTop),Vector2.zero,Vector2.zero,new Color(.015f,.012f,.02f,.95f));track.raycastTarget=false;
            var rim=actionRims[slot]=Panel(track.transform,"Readiness",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,accent);
            rim.sprite=chargeRim;rim.type=Image.Type.Filled;rim.fillMethod=Image.FillMethod.Horizontal;
            rim.fillOrigin=(int)Image.OriginHorizontal.Left;rim.raycastTarget=false;
            var press=Panel(btn.transform,"Press",Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-4,-4),Color.white);
            press.sprite=pressFrame;press.enabled=false;press.raycastTarget=false;trigger.PressedRing=press;
            if(kind==MobileHoldTrigger.Kind.AutoFire)autoButton=btn;
            var caption=Label(btn.transform,kind==MobileHoldTrigger.Kind.Pause?"PAUZA":label,label=="ATAK"?20:16,ivory,Vector2.zero,size-new Vector2(8,6));caption.rectTransform.anchorMin=new Vector2(.075f,MobileActionStyle.LabelBottom);caption.rectTransform.anchorMax=new Vector2(.925f,MobileActionStyle.LabelTop);caption.rectTransform.offsetMin=caption.rectTransform.offsetMax=Vector2.zero;caption.resizeTextForBestFit=true;caption.resizeTextMinSize=10;caption.resizeTextMaxSize=label=="ATAK"?20:16;caption.fontStyle=FontStyle.Bold;var outline=caption.gameObject.AddComponent<Outline>();outline.effectColor=new Color(0,0,0,.92f);outline.effectDistance=new Vector2(1,-1);
            caption.raycastTarget=false;
            if(kind==MobileHoldTrigger.Kind.AutoFire){autoCaption=caption;autoCaption.resizeTextMaxSize=13;}
            if(kind==MobileHoldTrigger.Kind.Dash){dashButton=caption;btn.color=new Color(.24f,.73f,.70f,.97f);}
            if(kind==MobileHoldTrigger.Kind.Homing){homingButton=btn;homingLabel=caption;homingLabel.fontSize=13;}if(kind==MobileHoldTrigger.Kind.Ultimate){ultimateButton=btn;ultimateCaption=caption;ultimateCaption.fontSize=13;btn.gameObject.SetActive(false);}if(kind==MobileHoldTrigger.Kind.CombatBell){bellButton=btn;bellCaption=caption;bellCaption.fontSize=13;}touchButtons.Add(btn.rectTransform);touchAnchors.Add(at);touchSizes.Add(size);
        }
        void UpdateActionRims(){
            if(!touch.activeSelf||!autoCaption||!game.Player.Weapon)return;
            var player=game.Player;
            int next=player.AutoFire?1:0;
            if(next!=autoState){
                autoState=next;autoCaption.text=next==1?"AUTO\nWŁ.":"AUTO\nWYŁ.";
                autoButton.color=next==1?new Color(.14f,.78f,.76f,.98f):new Color(.42f,.38f,.46f,.90f);
                actionRims[8].color=next==1?Ice:new Color(.65f,.62f,.72f,.68f);
            }
            actionRims[0].fillAmount=player.Weapon.FocusReady;
            actionRims[1].fillAmount=game.Rules.HomingReady?player.Weapon.AltReady:0;
            actionRims[4].fillAmount=1-game.Dash.Recharge/game.Profile.DashSeconds;
            actionRims[6].fillAmount=game.Ultimate.Charge*.01f;
            actionRims[7].fillAmount=game.CombatBell.Charge*.01f;
        }
        Sprite MakeActionDisc(bool rimOnly=false){
            const int n=128;var tex=assets.Own(new Texture2D(n,n,TextureFormat.RGBA32,false));tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;
            var px=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=(x-(n-1)*.5f)/((n-1)*.5f),v=(y-(n-1)*.5f)/((n-1)*.5f);
                float edge=MobileActionStyle.Edge(u,v),cut=Mathf.Clamp01(edge*60);
                float bevel=MobileActionStyle.FaceHeight(u,v);
                float dx=MobileActionStyle.FaceHeight(u+.025f,v)-MobileActionStyle.FaceHeight(u-.025f,v),dy=MobileActionStyle.FaceHeight(u,v+.025f)-MobileActionStyle.FaceHeight(u,v-.025f);
                Vector3 normal=new Vector3(-dx*3,-dy*3,1).normalized;
                float light=Mathf.Clamp01(Vector3.Dot(normal,new Vector3(-.38f,.62f,.72f).normalized));
                float line=Mathf.Clamp01(1-Mathf.Abs(edge-.045f)*80);
                float etched=Mathf.Clamp01(1-Mathf.Abs(edge-.19f)*95);
                if(rimOnly)px[y*n+x]=new Color(1,1,1,Mathf.Max(line,etched*.65f)*cut);
                else{
                    float grain=.014f*Mathf.Sin(x*1.72f+y*.53f)+.011f*Mathf.Sin(y*.93f);
                    float tone=Mathf.Clamp01(.16f+.15f*light+.28f*(1-bevel)*light+.37f*line+.13f*etched+.065f*v+grain);
                    px[y*n+x]=new Color(tone,tone*.93f,tone*.87f,cut*.97f);
                }
            }
            tex.SetPixels32(px);tex.Apply(false,true);return assets.Own(Sprite.Create(tex,new Rect(0,0,n,n),Mid,100,0,SpriteMeshType.FullRect));
        }
        Sprite MakeChargeBar(){
            var tex=assets.Own(new Texture2D(8,8,TextureFormat.RGBA32,false));tex.filterMode=FilterMode.Bilinear;var pixels=new Color32[64];
            for(int y=0;y<8;y++)for(int x=0;x<8;x++)pixels[y*8+x]=new Color(.74f+.26f*y/7f,.74f+.26f*y/7f,.74f+.26f*y/7f,1);
            tex.SetPixels32(pixels);tex.Apply(false,true);return assets.Own(Sprite.Create(tex,new Rect(0,0,8,8),Mid,100,0,SpriteMeshType.FullRect));
        }
        // Each engraved icon has a genuinely distinct silhouette, independent of tint.
        Sprite MakeActionIcon(int slot){
            float[][] paths={
                new[]{.22f,.13f,.64f,.55f,.81f,.82f,.47f,.67f,.13f,.32f,.22f,.13f,.42f,.34f,.13f,.42f},
                new[]{.50f,.10f,.83f,.50f,.50f,.90f,.17f,.50f,.50f,.10f,.50f,.90f},
                new[]{.18f,.46f,.50f,.80f,.82f,.46f,.50f,.76f,.50f,.14f},
                new[]{.14f,.62f,.78f,.62f,.62f,.80f,.78f,.62f,.62f,.44f,.14f,.38f,.32f,.56f,.14f,.38f,.32f,.20f,.82f,.38f},
                new[]{.12f,.25f,.42f,.74f,.79f,.50f,.48f,.50f,.88f,.20f},
                new[]{.35f,.18f,.35f,.82f,.35f,.18f,.65f,.18f,.65f,.82f},
                new[]{.50f,.09f,.64f,.35f,.90f,.50f,.64f,.65f,.50f,.91f,.36f,.65f,.10f,.50f,.36f,.35f,.50f,.09f},
                new[]{.14f,.24f,.27f,.41f,.30f,.70f,.50f,.84f,.70f,.70f,.73f,.41f,.86f,.24f,.14f,.24f},
                new[]{.12f,.50f,.28f,.73f,.62f,.80f,.86f,.55f,.68f,.18f,.31f,.20f,.12f,.50f,.50f,.50f,.78f,.50f}
            };
            const int n=64;var tex=assets.Own(new Texture2D(n,n,TextureFormat.RGBA32,false));tex.filterMode=FilterMode.Bilinear;var pixels=new Color32[n*n];float[] p=paths[slot];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                var q=new Vector2((x+.5f)/n,(y+.5f)/n);float d=1;
                for(int j=0;j+3<p.Length;j+=2){var a=new Vector2(p[j],p[j+1]);var ab=new Vector2(p[j+2],p[j+3])-a;float k=Mathf.Clamp01(Vector2.Dot(q-a,ab)/Mathf.Max(.0001f,ab.sqrMagnitude));d=Mathf.Min(d,Vector2.Distance(q,a+ab*k));}
                float alpha=Mathf.Clamp01((.064f-d)*80);float tone=.61f+.39f*Mathf.Clamp01(1-d/.064f);
                pixels[y*n+x]=new Color(tone,tone,tone,alpha);
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return assets.Own(Sprite.Create(tex,new Rect(0,0,n,n),Mid,100,0,SpriteMeshType.FullRect));
        }
        Sprite MakeTouchCircle(bool filled){
            const int size=64;var tex=assets.Own(new Texture2D(size,size,TextureFormat.RGBA32,false));tex.filterMode=FilterMode.Bilinear;
            var pixels=new Color32[size*size];for(int y=0;y<size;y++)for(int x=0;x<size;x++){float dx=(x-31.5f)/31.5f,dy=(y-31.5f)/31.5f,d=Mathf.Sqrt(dx*dx+dy*dy);float alpha=filled?Mathf.Clamp01((.92f-d)*10):Mathf.Clamp01((.07f-Mathf.Abs(d-.86f))*18);pixels[y*size+x]=new Color32(255,255,255,(byte)(alpha*255));}
            tex.SetPixels32(pixels);tex.Apply(false,true);return assets.Own(Sprite.Create(tex,new Rect(0,0,size,size),new Vector2(.5f,.5f),1));
        }
        static void SetSafeRoot(RectTransform root,Rect area,Vector2Int size){if(!root||size.x<=0||size.y<=0)return;root.anchorMin=new Vector2(area.xMin/size.x,area.yMin/size.y);root.anchorMax=new Vector2(area.xMax/size.x,area.yMax/size.y);root.offsetMin=root.offsetMax=Vector2.zero;}
        void ApplySafeArea(){
            if(!safeRoot||Screen.width<=0||Screen.height<=0)return;Rect area=Screen.safeArea;var size=new Vector2Int(Screen.width,Screen.height);
            if(area==lastSafe&&size==lastScreen)return;lastSafe=area;lastScreen=size;
            scaler.matchWidthOrHeight=MobileDisplayRules.WidthMatch(Mathf.RoundToInt(area.width),Mathf.RoundToInt(area.height))?0:1;
            SetSafeRoot(safeRoot,area,size);SetSafeRoot(menuRoot,area,size);if(touch){ApplyTouchLayout();ReflowCombat();}
        }
        // Real EventSystem raycasts and independent pointer ownership; does not inject OS touch events.
        bool RoutePointer(RectTransform zone,int id,MobileHoldTrigger.Kind kind,out PointerEventData data,out GameObject target){
            data=new PointerEventData(EventSystem.current){pointerId=id,position=RectTransformUtility.WorldToScreenPoint(null,zone.TransformPoint(zone.rect.center)),button=PointerEventData.InputButton.Left};target=null;
            var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
            foreach(var hit in hits){var go=ExecuteEvents.GetEventHandler<IPointerDownHandler>(hit.gameObject);if(!go)continue;var control=go.GetComponent<MobileHoldTrigger>();if(!control||control.Control!=kind){if(kind==MobileHoldTrigger.Kind.Homing)Debug.Log("EMBER homing raycast wrong="+go.name+" requested="+data.position+" playing="+game.Playing+" zone="+zone.rect+" hits="+hits.Count);return false;}target=go;data.pointerPressRaycast=hit;ExecuteEvents.Execute(target,data,ExecuteEvents.pointerDownHandler);ExecuteEvents.Execute(target,data,ExecuteEvents.initializePotentialDrag);return !data.useDragThreshold;}
            return false;
        }
        public bool VerifySmokePointers(){
            if(!game.SmokeMode||!EventSystem.current)return false;var p=game.Player;int previous=p.TouchLayout;bool all=true;
            foreach(int layout in new[]{0,1,2,3}){
                p.SetTouchLayout(layout);ApplyTouchLayout();SetTouch(true);Canvas.ForceUpdateCanvases();bool hudFit=VerifySanityLayout(),radialFit=VerifyRadialBounds();all&=hudFit&&radialFit;Debug.Log("EMBER MOBILE LAYOUT "+layout+" HUD="+hudFit+" radial="+radialFit+" safe="+safeRoot.rect.size);
                bool autoBefore=p.AutoFire;
                for(int press=0;press<2;press++){
                    bool routed=RoutePointer(touchButtons[8],108,MobileHoldTrigger.Kind.AutoFire,out var autoData,out var autoTarget);
                    if(autoTarget)ExecuteEvents.Execute(autoTarget,autoData,ExecuteEvents.pointerUpHandler);
                    all&=routed&&p.AutoFire==(press==0?!autoBefore:autoBefore);
                }
                bool m=RoutePointer(moveZone,101,MobileHoldTrigger.Kind.Move,out var move,out var moveTarget);
                bool l=RoutePointer(lookZone,102,MobileHoldTrigger.Kind.Look,out var look,out var lookTarget);
                bool f=RoutePointer(touchButtons[0],103,MobileHoldTrigger.Kind.Fire,out var fire,out var fireTarget);
                Debug.Log("EMBER MOBILE POINTERS "+layout+" move="+m+" look="+l+" fire="+f);if(m&&l&&f){move.position+=new Vector2(20,65);move.delta=new Vector2(20,65);ExecuteEvents.Execute(moveTarget,move,ExecuteEvents.dragHandler);look.position+=new Vector2(24,7);look.delta=new Vector2(24,7);ExecuteEvents.Execute(lookTarget,look,ExecuteEvents.dragHandler);all&=p.TouchMove.y>.2f&&p.TouchLook.x>10&&p.TouchFire;ExecuteEvents.Execute(moveTarget,move,ExecuteEvents.pointerUpHandler);all&=p.TouchMove==Vector2.zero&&p.TouchFire;ExecuteEvents.Execute(fireTarget,fire,ExecuteEvents.pointerUpHandler);all&=!p.TouchFire;ExecuteEvents.Execute(lookTarget,look,ExecuteEvents.pointerUpHandler);}
                else all=false;
                foreach(var trigger in touch.GetComponentsInChildren<MobileHoldTrigger>(true))trigger.Release();p.TouchLook=Vector2.zero;
            }
            p.SetTouchLayout(previous);ApplyTouchLayout();return all;
        }
        bool VerifyRadialBounds(){
            var screen=safeRoot.rect;var boxes=new System.Collections.Generic.List<Rect>();
            if(touchButtons.Count!=EditorialUi.TouchCount)return false;
            foreach(var rim in actionRims)if(!rim||rim.raycastTarget||rim.sprite!=chargeRim||rim.fillMethod!=Image.FillMethod.Horizontal)return false;
            foreach(var btn in touchButtons){
                var image=btn.GetComponent<Image>();
                if(!image||image.sprite!=touchDisc||!image.raycastTarget||image.alphaHitTestMinimumThreshold!=0)return false; var icon=btn.Find("Forged action glyph");var charge=btn.Find("Charge channel");var label=btn.GetComponentInChildren<Text>();if(!icon||!charge||!label||icon.GetComponent<Image>().raycastTarget||charge.GetComponent<Image>().raycastTarget||HudRect((RectTransform)icon).Overlaps(HudRect(label.rectTransform))||HudRect((RectTransform)charge).Overlaps(HudRect(label.rectTransform)))return false;
                Rect r=HudRect(btn);
                if(r.xMin<screen.xMin-.5f||r.xMax>screen.xMax+.5f||r.yMin<screen.yMin-.5f||r.yMax>screen.yMax+.5f)return false;
                foreach(var other in boxes)if(r.Overlaps(other))return false;boxes.Add(r);
            }
            return true;
        }
        void Update(){
            fpsWindow+=Time.unscaledDeltaTime;fpsFrames++;if(fpsWindow>=.5f){measuredFps=Mathf.RoundToInt(fpsFrames/fpsWindow);fpsWindow=0;fpsFrames=0;if(fpsEnabled)fpsLabel.text=measuredFps+" FPS • "+game.Renderer.Width+"×"+game.Renderer.Height;}
            ApplySafeArea();
            ReflowMenu();
            if(deathWash&&deathWash.gameObject.activeSelf){
                float left=deathUntil-Time.unscaledTime;
                if(left<=0)deathWash.gameObject.SetActive(false);
                else deathWash.color=new Color(.35f,.012f,.06f,Mathf.Clamp01(left/.55f)*.38f);
            }
            if(menuCard&&menuCard.activeInHierarchy){
                if(!game.Player.ReduceMotion){
                    crest.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.unscaledTime*.72f)*8);
                    float pulse=.5f+.5f*Mathf.Sin(Time.unscaledTime*1.6f);
                    crest.color=Color.Lerp(new Color(.82f,.55f,.19f),new Color(1,.92f,.65f),pulse);
                }else{crest.rectTransform.localRotation=Quaternion.identity;crest.color=Gold;}
            }
            if(perkCard&&perkCard.activeInHierarchy&&!game.Player.ReduceMotion){
                for(int i=0;i<perkChoices.Length;i++)if(perkChoices[i].gameObject.activeSelf){
                    float pulse=1f+Mathf.Sin(Time.unscaledTime*2.2f+i*.8f)*.012f;
                    perkChoices[i].transform.localScale=Vector3.one*pulse;
                }
            }
        }
        public void ReflowMenu(){
            if(!overlay||!overlay.activeInHierarchy||!menuRoot)return;
            var bounds=menuRoot.rect;
            if(bounds.width<=16||bounds.height<=16)return;
            FitCard(detailCard,bounds);FitCard(perkCard,bounds);FitCard(trainingCard,bounds);FitCard(shopCard,bounds);FitCard(rankingCard,bounds);FitCard(statsCard,bounds);FitCard(codexCard,bounds);FitCard(heroCard,bounds);FitCard(progressionCard,bounds);
            if(menuCard&&menuCard.activeInHierarchy)UpdateMenuLayout();
            bool tall=EditorialUi.Portrait(bounds.width,bounds.height);
            if(codexCard.activeInHierarchy&&specimenCard.activeSelf&&specimenTall!=tall)LayoutSpecimen(tall);
            if(heroCard.activeInHierarchy&&(!heroLayoutReady||heroTall!=tall))LayoutHeroes();
            if(progressionCard.activeInHierarchy&&(!progressionLayoutReady||progressionTall!=tall))LayoutProgression();
            if(detailCard.activeInHierarchy&&optionsOpen&&(!detailLayoutReady||detailTall!=tall))LayoutSettings();
        }
        public bool VerifySmokeMenuBounds(){
            if(!game.SmokeMode||!overlay.activeInHierarchy)return true;
            var corners=new Vector3[4];var bounds=menuRoot.rect;
            foreach(var card in new[]{menuCard,detailCard,perkCard,trainingCard,shopCard,rankingCard,statsCard,codexCard,heroCard,progressionCard}){
                if(!card||!card.activeInHierarchy)continue;
                ((RectTransform)card.transform).GetWorldCorners(corners);
                foreach(var corner in corners){
                    Vector3 local=menuRoot.InverseTransformPoint(corner);
                    if(local.x<bounds.xMin-.5f||local.x>bounds.xMax+.5f||local.y<bounds.yMin-.5f||local.y>bounds.yMax+.5f)return false;
                }
            }
            if(heroCard.activeInHierarchy&&!VerifyHeroRoster())return false;
            if(progressionCard.activeInHierarchy&&!VerifyProgressionCard())return false;
            if(detailCard.activeInHierarchy&&optionsOpen){
                if(!VerifyOptionRows())return false;
                if(!optionsVerified&&pendingEcho==null){
                    if(!VerifyAllOptionTabs())return false;
                    optionsVerified=true;Debug.Log("EMBER OPTIONS PASS: five navigable categories, safe-area rows and labels");
                }
            }
            if(!menuCard.activeInHierarchy)return true;
            if(!VerifyDeckComposition())return false;
            if(!menuDeckSafeAreasVerified&&game.MainMenu){
                if(!VerifySimulatedMenuAreas())return false;
                menuDeckSafeAreasVerified=true;Debug.Log("EMBER MENU DECK PASS: live card, touch targets, text metrics and simulated safe areas");
            }
            return true;
        }
        bool VerifyProgressionCard(){
            var controls=new System.Collections.Generic.List<RectTransform>();
            for(int i=EditorialUi.ProgressionClasses;i<EditorialUi.ProgressionCount;i++)controls.Add(progressionNodes[i]);
            if(!VerifyEditorialRects((RectTransform)progressionCard.transform,controls))return false;
            for(int i=0;i<EditorialUi.ProgressionClasses;i++){
                var t=progressionLabels[i];var size=t.rectTransform.rect.size;var gen=t.GetGenerationSettings(size);gen.resizeTextForBestFit=false;gen.fontSize=t.resizeTextMinSize;gen.verticalOverflow=VerticalWrapMode.Overflow;
                if(new TextGenerator().GetPreferredHeight(t.text,gen)/t.pixelsPerUnit>size.y+2)return false;
            }
            return true;
        }
        // Native smoke uses real button handlers, EventSystem raycasts and
        // synthetic safe rectangles. It is read-only with respect to the profile.
        public bool VerifySmokeProgression(){
            if(!game.SmokeMode||!game.AtRest||!menuCard.activeInHierarchy||!EventSystem.current)return false;
            var p=game.Profile;int xp=p.experience,pd=p.credits,hero=p.selectedHero,points=p.Points;
            var target=progressionShortcut.transform.parent.gameObject;
            var node=(RectTransform)target.transform;
            Canvas.ForceUpdateCanvases();
            var pointer=new PointerEventData(EventSystem.current){pointerId=21,position=RectTransformUtility.WorldToScreenPoint(null,node.TransformPoint(node.rect.center)),button=PointerEventData.InputButton.Left};
            var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
            bool found=false;foreach(var hit in hits)if(hit.gameObject==target||hit.gameObject.transform.IsChildOf(target.transform)){found=true;break;}
            if(!found)return false;
            ExecuteEvents.Execute(target,pointer,ExecuteEvents.pointerClickHandler);Canvas.ForceUpdateCanvases();
            if(!progressionCard.activeSelf||menuCard.activeSelf||!VerifySmokeMenuBounds())return false;
            if(progressionLabels[EditorialUi.ProgressionFunds].text.IndexOf(pd+" PD",System.StringComparison.Ordinal)<0||
               progressionLabels[EditorialUi.ProgressionTalents].text.IndexOf(points+" wolne",System.StringComparison.Ordinal)<0||
               progressionLabels[EditorialUi.ProgressionActive].text.IndexOf(HeroRules.Name(hero).ToUpperInvariant(),System.StringComparison.Ordinal)<0||
               EventSystem.current.currentSelectedGameObject!=progressionNodes[EditorialUi.ProgressionClasses].gameObject)return false;
            Vector2 min=menuRoot.anchorMin,max=menuRoot.anchorMax,low=menuRoot.offsetMin,high=menuRoot.offsetMax;
            var screen=new Vector2Int(Screen.width,Screen.height);var safe=Screen.safeArea;
            float narrow=Mathf.Min(safe.width*.92f,safe.height*.58f);bool fit=true;
            try{
                foreach(var area in new[]{new Rect(safe.x+safe.width*.05f,safe.y+safe.height*.04f,safe.width*.90f,safe.height*.92f),new Rect(safe.center.x-narrow*.5f,safe.y+safe.height*.035f,narrow,safe.height*.93f)}){
                    SetSafeRoot(menuRoot,area,screen);Canvas.ForceUpdateCanvases();LayoutProgression();Canvas.ForceUpdateCanvases();fit&=VerifySmokeMenuBounds();
                    var nav=progressionNodes[EditorialUi.ProgressionClasses].GetComponent<Button>().navigation;
                    fit&=progressionTall?nav.selectOnDown==progressionNodes[EditorialUi.ProgressionTraining].GetComponent<Button>():nav.selectOnRight==progressionNodes[EditorialUi.ProgressionTraining].GetComponent<Button>();
                }
            }finally{
                menuRoot.anchorMin=min;menuRoot.anchorMax=max;menuRoot.offsetMin=low;menuRoot.offsetMax=high;Canvas.ForceUpdateCanvases();LayoutProgression();Canvas.ForceUpdateCanvases();
            }
            if(!fit)return false;
            ExecuteEvents.Execute(progressionNodes[EditorialUi.ProgressionClasses].gameObject,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);
            if(!heroCard.activeSelf||progressionCard.activeSelf)return false;
            heroBack.transform.parent.GetComponent<Button>().onClick.Invoke();
            if(!progressionCard.activeSelf||heroCard.activeSelf)return false;
            progressionNodes[EditorialUi.ProgressionTraining].GetComponent<Button>().onClick.Invoke();
            if(!trainingCard.activeSelf||progressionCard.activeSelf)return false;
            trainingBack.transform.parent.GetComponent<Button>().onClick.Invoke();
            if(!progressionCard.activeSelf||trainingCard.activeSelf)return false;
            progressionNodes[EditorialUi.ProgressionForge].GetComponent<Button>().onClick.Invoke();
            if(!shopCard.activeSelf||progressionCard.activeSelf)return false;
            shopBack.transform.parent.GetComponent<Button>().onClick.Invoke();
            if(!progressionCard.activeSelf||shopCard.activeSelf)return false;
            progressionNodes[EditorialUi.ProgressionBack].GetComponent<Button>().onClick.Invoke();
            if(!menuCard.activeSelf||progressionCard.activeSelf||p.experience!=xp||p.credits!=pd||p.selectedHero!=hero||p.Points!=points)return false;
            // Leave the actual overview open for the integration harness to capture.
            progressionShortcut.transform.parent.GetComponent<Button>().onClick.Invoke();
            return progressionCard.activeSelf&&VerifySmokeMenuBounds();
        }
        public void CloseSmokeProgression(){if(game.SmokeMode&&progressionCard.activeSelf)progressionNodes[EditorialUi.ProgressionBack].GetComponent<Button>().onClick.Invoke();}
        bool VerifyHeroRoster(){
            var controls=new System.Collections.Generic.List<RectTransform>();
            foreach(var row in heroRoster)controls.Add((RectTransform)row.transform.parent);
            controls.Add((RectTransform)heroAction.transform.parent);controls.Add((RectTransform)heroMastery.transform.parent);controls.Add((RectTransform)heroBack.transform.parent);
            return VerifyEditorialRects((RectTransform)heroCard.transform,controls);
        }
        bool VerifyOptionRows(){
            var controls=new System.Collections.Generic.List<RectTransform>();
            foreach(var tab in settingsTabs)controls.Add((RectTransform)tab.transform.parent);
            controls.Add((RectTransform)detailBack.transform.parent);
            if(optionPage==3){
                foreach(var t in new[]{echoCopy,echoPaste,echoUndo,echoConfirm,echoCancel})if(t.transform.parent.gameObject.activeSelf)controls.Add((RectTransform)t.transform.parent);
            }else foreach(var t in settingsPages[optionPage])controls.Add((RectTransform)t.transform.parent);
            return VerifyEditorialRects((RectTransform)detailCard.transform,controls);
        }
        bool VerifyAllOptionTabs(){
            int prior=optionPage;
            foreach(var tab in settingsTabs){tab.transform.parent.GetComponent<Button>().onClick.Invoke();Canvas.ForceUpdateCanvases();if(!VerifyOptionRows()){SetPage(prior);return false;}}
            SetPage(prior);Canvas.ForceUpdateCanvases();return VerifyOptionRows();
        }
        bool VerifyEditorialRects(RectTransform root,System.Collections.Generic.List<RectTransform> controls){
            var bounds=root.rect;var boxes=new System.Collections.Generic.List<Rect>();
            var corners=new Vector3[4];
            foreach(var node in controls){
                if(!node||!node.gameObject.activeInHierarchy)return false;
                node.GetWorldCorners(corners);var lo=root.InverseTransformPoint(corners[0]);var hi=root.InverseTransformPoint(corners[2]);var box=Rect.MinMaxRect(lo.x,lo.y,hi.x,hi.y);
                if(box.xMin<bounds.xMin+4||box.xMax>bounds.xMax-4||box.yMin<bounds.yMin+4||box.yMax>bounds.yMax-4||box.height<38||box.width<120)return false;
                foreach(var other in boxes)if(other.Overlaps(box))return false;boxes.Add(box);
                var button=node.GetComponent<Button>();if(!button||!button.targetGraphic.raycastTarget)return false;
                foreach(var label in node.GetComponentsInChildren<Text>()){
                    if(label.raycastTarget||!label.gameObject.activeInHierarchy)return false;
                    if(string.IsNullOrEmpty(label.text))continue;
                    var size=label.rectTransform.rect.size;var gen=label.GetGenerationSettings(size);gen.resizeTextForBestFit=false;gen.fontSize=label.resizeTextForBestFit?label.resizeTextMinSize:label.fontSize;gen.verticalOverflow=VerticalWrapMode.Overflow;
                    if(new TextGenerator().GetPreferredHeight(label.text,gen)/label.pixelsPerUnit>size.y+2)return false;
                }
            }
            return true;
        }
        bool VerifySimulatedMenuAreas(){
            // Real RectTransforms and font metrics are used even for a synthetic
            // portrait/cutout viewport, without altering device orientation.
            Vector2 min=menuRoot.anchorMin,max=menuRoot.anchorMax,low=menuRoot.offsetMin,high=menuRoot.offsetMax;
            var size=new Vector2Int(Screen.width,Screen.height);var safe=Screen.safeArea;
            float narrow=Mathf.Min(safe.width*.92f,safe.height*.58f);bool valid=true;
            try{
                foreach(var area in new[]{new Rect(safe.x+safe.width*.05f,safe.y+safe.height*.04f,safe.width*.90f,safe.height*.92f),
                    new Rect(safe.center.x-narrow*.5f,safe.y+safe.height*.035f,narrow,safe.height*.93f)}){
                    SetSafeRoot(menuRoot,area,size);Canvas.ForceUpdateCanvases();UpdateMenuLayout();Canvas.ForceUpdateCanvases();
                    bool fit=VerifyDeckComposition();valid&=fit;
                    if(!fit)Debug.LogError("EMBER MENU DECK: invalid simulated safe area "+menuRoot.rect.size);
                }
            }finally{
                menuRoot.anchorMin=min;menuRoot.anchorMax=max;menuRoot.offsetMin=low;menuRoot.offsetMax=high;Canvas.ForceUpdateCanvases();UpdateMenuLayout();Canvas.ForceUpdateCanvases();
            }
            return valid&&VerifyDeckComposition();
        }
        bool VerifyDeckComposition(){
            RectTransform root=(RectTransform)menuCard.transform;var bounds=root.rect;var worldCorners=new Vector3[4];
            var boxes=new System.Collections.Generic.List<Rect>();
            foreach(var target in deckTargets){
                if(!target||!target.gameObject.activeInHierarchy)continue;
                target.GetWorldCorners(worldCorners);Vector3 lo=root.InverseTransformPoint(worldCorners[0]),hi=root.InverseTransformPoint(worldCorners[2]);
                var box=Rect.MinMaxRect(lo.x,lo.y,hi.x,hi.y);
                if(box.xMin<bounds.xMin+MenuDeckLayout.Margin||box.xMax>bounds.xMax-MenuDeckLayout.Margin||box.yMin<bounds.yMin+MenuDeckLayout.Margin||box.yMax>bounds.yMax-MenuDeckLayout.Margin||box.width<120||box.height<39)return false;
                foreach(var other in boxes)if(box.Overlaps(other))return false;
                boxes.Add(box);var button=target.GetComponent<Button>();var label=target.GetComponentInChildren<Text>();
                if(!button||!button.targetGraphic.raycastTarget||!label||label.raycastTarget||!label.resizeTextForBestFit||label.resizeTextMinSize<12||label.rectTransform.rect.width>box.width+.1f||label.rectTransform.rect.height>box.height+.1f)return false;
            }
            // Verify the minimum supported text size can fit all live content;
            // TextGenerator uses Unity's real font metrics rather than character counts.
            var generator=new TextGenerator();
            foreach(var text in deckTexts){
                if(!text||!text.gameObject.activeInHierarchy||string.IsNullOrEmpty(text.text))continue;
                var size=text.rectTransform.rect.size;var gen=text.GetGenerationSettings(size);
                gen.resizeTextForBestFit=false;gen.fontSize=text.resizeTextMinSize;gen.verticalOverflow=VerticalWrapMode.Overflow;
                if(generator.GetPreferredHeight(text.text,gen)/text.pixelsPerUnit>size.y+2)return false;
            }
            // Most submenu screens use the same checked FitCard path; the main
            // deck uniquely has a two-state shop/finish control and safe docking.
            for(int id=0;id<mainNodes.Length;id++)if(EditorialUi.MainActionVisible(id,true)){
                var node=mainNodes[id];if(!node||!node.GetComponent<Button>()||node.gameObject.activeInHierarchy!=EditorialUi.MainActionVisible(id,game.AtRest))return false;
            }
            return boxes.Count==EditorialUi.MainActionCount(game.AtRest)&&root.rect.width*root.localScale.x<=menuRoot.rect.width-MenuDeckLayout.Margin*2+.01f&&root.rect.height*root.localScale.y<=menuRoot.rect.height-MenuDeckLayout.Margin*2+.01f;
        }
        static void FitCard(GameObject card,Rect bounds){
            if(!card||!card.activeSelf)return;
            var rect=(RectTransform)card.transform;
            float scale=Mathf.Min(1,Mathf.Min((bounds.width-16)/rect.rect.width,(bounds.height-16)/rect.rect.height));
            if(!Mathf.Approximately(scale,rect.localScale.x))rect.localScale=Vector3.one*scale;
        }
        void SetAccountProgress(){
            var p=game.Profile;float width=mainNodes[EditorialUi.Progress].rect.width;
            expFill.rectTransform.sizeDelta=new Vector2(width*(p.Required==0?1:Mathf.Clamp01((float)p.Current/p.Required)),0);
        }
        void UpdateMenuLayout(){
            if(!menuCard||!game)return;
            var r=menuCard.GetComponent<RectTransform>();float width=menuRoot.rect.width,height=menuRoot.rect.height;
            if(width<=16||height<=16)return;
            bool tall=EditorialUi.Portrait(width,height);float dw=EditorialUi.Width(tall),dh=EditorialUi.Height(tall);
            if(!mainLayoutReady||tall!=mainTall){
                mainTall=tall;mainLayoutReady=true;r.sizeDelta=new Vector2(dw,dh);
                for(int i=0;i<mainNodes.Length;i++){
                    var node=mainNodes[i];var cell=EditorialUi.MainCell(i,tall,game.AtRest);
                    var button=node.GetComponent<Button>();Place(node,cell,button?node.GetComponentInChildren<Text>():null);
                }
                Place(mainSidebar.rectTransform,tall?new EditorialUi.Cell(0,-211,492,304):new EditorialUi.Cell(-242,0,254,472));
                Place(mainArt.rectTransform,tall?new EditorialUi.Cell(0,246,160,130):new EditorialUi.Cell(82,179,340,104));
                menuTitle.fontSize=tall?40:28;menuTitle.resizeTextMaxSize=menuTitle.fontSize;menuTitle.resizeTextMinSize=tall?32:21;
                menuFooter.alignment=tall?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;SetAccountProgress();
            }
            r.anchoredPosition=Vector2.zero;r.localScale=Vector3.one*EditorialUi.Scale(width,height,dw,dh);
        }
        public void SetTouch(bool visible){
            if(touch)touch.SetActive(visible);
            ReflowCombat();
        }
        void ReflowCombat(){
            if(!healthPanel||!timerNode||!powerNode||!touch)return;
            bool mobile=touch.activeSelf;if(bellDesktop)bellDesktop.gameObject.SetActive(!mobile);
            // Keep the entire lower crosshair/weapon envelope clear. Persistent
            // stats occupy two thin upper rails; alerts stay transient in centre.
            timerNode.anchoredPosition=new Vector2(0,-23);bestNode.anchoredPosition=new Vector2(0,-54);
            powerNode.anchoredPosition=new Vector2(108,-25);relicNode.anchoredPosition=new Vector2(108,-68);
            modeLabel.rectTransform.anchoredPosition=new Vector2(108,-101);stepState.rectTransform.anchoredPosition=new Vector2(0,-23);
            dashFill.rectTransform.anchoredPosition=new Vector2(-85,-37);
            stageNode.anchoredPosition=new Vector2(108,-166);ultimateNode.anchoredPosition=new Vector2(108,-219);
            float top=mobile?83:23;
            healthPanel.rectTransform.anchoredPosition=new Vector2(-106,-top);
            sanityPanel.rectTransform.anchoredPosition=new Vector2(-106,-(top+39));
            combatScore.rectTransform.anchoredPosition=new Vector2(-122,-(top+86));
            bossRail.rectTransform.anchoredPosition=new Vector2(0,-91);
            threatLabel.rectTransform.anchoredPosition=new Vector2(0,-135);
            eventCard.rectTransform.anchoredPosition=new Vector2(0,-180);
        }
        // Feedback uses unscaled time so a brief dramatic slow-motion never stretches the hit marker.
        public bool MarkHit(bool weak=false){
            hitUntil=Time.unscaledTime+.15f;if(!weak)return false;
            float now=Time.unscaledTime;criticalUntil=now+.26f;UpdateCriticalMarker(now);
            if(now<nextCriticalCue)return false;
            nextCriticalCue=now+.12f;return true;
        }
        public void ClearHitFeedback(){ClearDamageNumbers();counterHeal=0;previousDash=-99;stageUntil=checkpointUntil=loreUntil=contractUntil=0;lastStageKey=-1;lastLore=-1;hitUntil=criticalUntil=nextCriticalCue=0;UpdateCriticalMarker(Time.unscaledTime);}
        public bool CriticalVisible=>criticalCaption&&criticalCaption.gameObject.activeSelf;
        void UpdateCriticalMarker(float now){
            float left=criticalUntil-now;bool visible=left>0;
            if(criticalCaption.gameObject.activeSelf!=visible){criticalCaption.gameObject.SetActive(visible);for(int i=0;i<criticalMarker.Length;i++)criticalMarker[i].gameObject.SetActive(visible);}
            if(!visible)return;
            float alpha=Mathf.Clamp01(left/.11f);var tint=new Color(1,.86f,.36f,alpha);
            criticalCaption.color=tint;for(int i=0;i<criticalMarker.Length;i++)criticalMarker[i].color=tint;
        }
        public bool VerifySmokeEvolution(string expected)=>game.SmokeMode&&modeLabel.text==expected;
        public bool VerifySmokeEliteStatus(int count)=>game.SmokeMode&&combatScore.text.Contains("ELITA "+count);
        public bool VerifySmokeVitality(int hp)=>game.SmokeMode&&healthText.text.Contains(hp+" / "+game.Vitality.Capacity)&&(game.Player.ReduceMotion||damageVignette.color.a>0);
        public void MarkGem(){gemPulse=.34f;}
                public bool SmokeHomingPress(bool pressed){
            if(!game.SmokeMode||!EventSystem.current)return false;
            if(pressed){SetTouch(true);Canvas.ForceUpdateCanvases();bool routed=RoutePointer(homingButton.rectTransform,104,MobileHoldTrigger.Kind.Homing,out smokeHomingPointer,out smokeHomingTarget);Debug.Log("EMBER homing pointer routed="+routed+" target="+(smokeHomingTarget?smokeHomingTarget.name:"null")+" input="+game.Player.TouchHoming+" caption="+homingLabel.text.Replace("\\n","/"));return routed&&game.Player.TouchHoming;}
            if(smokeHomingTarget)ExecuteEvents.Execute(smokeHomingTarget,smokeHomingPointer,ExecuteEvents.pointerUpHandler);
            smokeHomingTarget=null;return !game.Player.TouchHoming;
        }
        public bool VerifyHomingCaption(string expected)=>game.SmokeMode&&homingLabel&&homingLabel.text==expected;
        public bool VerifySmokeUltimatePress(){
            if(!game.SmokeMode||!game.Ultimate.Ready||!ultimateStatus.text.Contains("GOTOWE"))return false;
            SetTouch(true);Canvas.ForceUpdateCanvases();
            bool routed=RoutePointer(ultimateButton.rectTransform,105,MobileHoldTrigger.Kind.Ultimate,out var data,out var target);
            if(target)ExecuteEvents.Execute(target,data,ExecuteEvents.pointerUpHandler);
            return routed&&!game.Ultimate.Ready;
        }
        int lastArchiveKey=-1;
        void UpdateArchive(){
            var a=game.ArchiveClock;bool shown=game.Presentation.LibraryActive&&a.Phase!=ArenaEventPhase.Idle;
            if(archiveText.gameObject.activeSelf!=shown)archiveText.gameObject.SetActive(shown);if(!shown)return;
            int time=Mathf.CeilToInt(a.Remaining),dwell=Mathf.FloorToInt(a.Dwell*4),key=(int)a.Phase*10000+time*100+dwell+(a.Rewarded?50:0);
            if(lastArchiveKey==key)return;lastArchiveKey=key;
            archiveText.text=a.Rewarded?"ARCHIWUM +12 SPOKOJU\n+10 PD":a.Phase==ArenaEventPhase.Warning?"PRZESUNIĘCIE ZNAKU\n"+time+" s":"WEJDŹ W FIOLETOWY ZNAK\n"+Mathf.RoundToInt(a.Dwell/LibraryClock.HoldSeconds*100)+"%  /  "+time+" s";
            archiveText.color=a.Rewarded?Gold:a.Phase==ArenaEventPhase.Warning?Gold:new Color(.83f,.63f,1);
        }
        void UpdateCombatBell(){
            var bell=game.CombatBell;bool cue=bell.FeedbackActive(game.GameTime);
            int cost=(game.Playing||game.Paused)?game.Relics.BellSanityCost:CombatBellRules.SanityCost;int key=cost*100000+bell.Charge+(cue?1000+bell.Affected:0);if(key==lastBellKey)return;lastBellKey=key;
            string value=cue?"FALA "+bell.Affected:bell.Ready?"GOTOWY":bell.Charge+"%";
            string label=cost==CombatBellRules.SanityCost?"DZWON":"DZWON −"+cost;bellDesktop.text="[B] "+label+"  "+value;bellDesktop.color=bell.Ready||cue?Gold:new Color(.65f,.49f,.31f);
            bellCaption.text=label+"\n"+value;bellButton.color=bell.Ready||cue?new Color(.97f,.71f,.27f,.98f):new Color(.48f,.36f,.20f,.82f);
        }
        public bool VerifySmokeQuietBellLabel()=>game.SmokeMode&&bellCaption.text.Contains("DZWON −5")&&bellDesktop.text.Contains("DZWON −5")&&bellCaption.text.Contains("GOTOWY");
        public bool VerifySmokeBellPress(){
            if(!game.SmokeMode||!game.CombatBell.Ready||!bellCaption.text.Contains("GOTOWY"))return false;
            SetTouch(true);Canvas.ForceUpdateCanvases();
            bool routed=RoutePointer(bellButton.rectTransform,207,MobileHoldTrigger.Kind.CombatBell,out var data,out var target);
            if(target)ExecuteEvents.Execute(target,data,ExecuteEvents.pointerUpHandler);
            return routed&&!game.CombatBell.Ready;
        }
        public bool VerifySmokeBellCue()=>game.SmokeMode&&bellCaption.text.Contains("FALA "+game.CombatBell.Affected)&&bellButton.color.r>bellButton.color.b;
        void UpdateUltimate(){
            var power=game.Ultimate;bool shown=power.Available;
            if(ultimateStatus.transform.parent.gameObject.activeSelf!=shown)ultimateStatus.transform.parent.gameObject.SetActive(shown);
            if(ultimateButton.gameObject.activeSelf!=shown)ultimateButton.gameObject.SetActive(shown);
            bool awakened=game.Relics.Awakened(power.Hero);
            bool cue=power.FeedbackActive(game.GameTime);int key=(awakened?8000:0)+power.Hero*101+power.Charge+(game.Player.TouchMode?1000:0)+(cue?2000:0)+(power.Hero==0&&game.Sanity.Value>=99.99f?4000:0);if(key==lastPowerKey)return;lastPowerKey=key;
            if(!shown)return;
            ultimateStatus.text=(game.Player.TouchMode?"":"[U] ")+ClassPower.Name(power.Hero)+"\n"+(cue?(power.Hero==3&&awakened?"OSŁONA / 5 LANC":power.CueText()):power.Ready?(power.Hero==0&&game.Sanity.Value>=99.99f?"PEŁNA POCZYTALNOŚĆ":"GOTOWE"):power.Charge+"%");
            ultimateStatus.color=cue?heroColors[power.Hero]:power.Ready?Gold:Ice;ultimateCaption.text=(awakened?"ULT+":"ULT")+"\n"+(cue?"AKTYWNE":power.Ready?"GOTOWE":power.Charge+"%");
            ultimateButton.color=power.Ready?new Color(.94f,.66f,.28f,.97f):new Color(.37f,.43f,.52f,.8f);
        }
        public bool VerifySmokeClassCue()=>game.SmokeMode&&ultimateStatus.text.Contains(game.Ultimate.CueText())&&ultimateStatus.transform.parent.gameObject.activeSelf;
        void UpdateSanityHud(){
            var sanity=game.Sanity;int points=Mathf.FloorToInt(sanity.Value),key=points+101*sanity.Stage;
            if(key==lastSanityKey)return;lastSanityKey=key;
            var tint=sanity.Stage==2?new Color(1,.63f,.93f):sanity.Stage==1?new Color(.88f,.58f,1):new Color(.71f,.49f,.95f);
            sanityText.color=sanityFill.color=tint;
            sanityText.text="POCZYTALNOŚĆ "+points+"%"+(sanity.Stage==2?"\nMAGNES −15%":sanity.Stage==1?"\nNIEPOKÓJ":"");
            sanityFill.rectTransform.sizeDelta=new Vector2(174*points/100f,0);
        }
        Rect HudRect(RectTransform node){
            var corners=new Vector3[4];node.GetWorldCorners(corners);
            var lo=safeRoot.InverseTransformPoint(corners[0]);var hi=safeRoot.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(lo.x,lo.y,hi.x,hi.y);
        }
        CaptionBox ToCaptionBox(RectTransform node){
            var r=HudRect(node);var bounds=safeRoot.rect;
            return new CaptionBox(r.xMin-bounds.xMin,r.yMin-bounds.yMin,r.width,r.height);
        }
        System.Collections.Generic.List<CaptionBox> CaptionObstacles(){
            var bounds=safeRoot.rect;float w=bounds.width,h=bounds.height;
            var list=new System.Collections.Generic.List<CaptionBox>(25);
            void Reserve(float x,float y,float a,float b)=>list.Add(new CaptionBox(x-a*.5f,y-b*.5f,a,b));
            // These fixed groups include the objective, sanity, score and boss/event text,
            // even when a particular panel is hidden, so the subtitle doesn't jump around.
            list.Add(new CaptionBox(0,h-230,225,230));list.Add(new CaptionBox(w-250,h-(touch.activeSelf?235:178),250,touch.activeSelf?235:178));
            Reserve(w*.5f,h-35,230,70);Reserve(w*.5f,h-91,330,52);Reserve(w*.5f,h-135,340,30);Reserve(w*.5f,h-180,300,45);
            Reserve(w*.5f,h*.5f,116,112);Reserve(w*.5f,14,248,19);
            if(touch.activeSelf){
                // Include even the currently locked Ultimate. Reserve actual button corners
                // and visible joystick/camera artwork, not the transparent drag surfaces.
                foreach(var box in CaptionLayout.TouchArtwork(w,h,game.Player.TouchLayout))list.Add(box);
                foreach(var button in touchButtons)list.Add(ToCaptionBox(button));
                foreach(Transform child in moveZone)if(child is RectTransform r)list.Add(ToCaptionBox(r));
                foreach(Transform child in lookZone)if(child is RectTransform r)list.Add(ToCaptionBox(r));
            }
            return list;
        }
        // The small map must not cover the persistent left/right readouts.
        // Every real HUD panel remains reserved, even when hidden. The empty
        // space below the rails is a fallback when the preferred flank is full.
        void AddMapObstacles(System.Collections.Generic.List<CaptionBox> blocked){
            void Add(RectTransform r){if(r)blocked.Add(ToCaptionBox(r));}
            Add(powerNode);Add(relicNode);Add(stageNode);Add(ultimateNode);Add(timerNode);Add(bestNode);
            Add(modeLabel.rectTransform);Add(stepState.rectTransform);Add(dashFill.rectTransform);Add(combatScore.rectTransform);Add(runXp.rectTransform);
            Add(healthPanel.rectTransform);Add(sanityPanel.rectTransform);Add(eventCard.rectTransform);Add(threatLabel.rectTransform);Add(bossRail.rectTransform);Add(focusRail.rectTransform);
        }
        void PlaceCaption(RectTransform node,CaptionBox box){
            var bounds=safeRoot.rect;node.anchorMin=node.anchorMax=new Vector2(.5f,0);node.pivot=Mid;
            node.sizeDelta=new Vector2(box.W,box.H);
            node.anchoredPosition=new Vector2(box.X+box.W*.5f-bounds.width*.5f,box.Y+box.H*.5f);
        }
        void ReflowCaptions(bool force=false){
            if(!verseCard||!edgeWarning||!touch||!safeRoot)return;
            var size=safeRoot.rect.size;if(size.x<1||size.y<1)return;
            int layout=touch.activeSelf?game.Player.TouchLayout:-1;
            Vector2 thumbPosition=captionThumb?captionThumb.anchoredPosition:Vector2.zero;
            if(!force&&size==captionArea&&layout==captionLayout&&thumbPosition==captionThumbPosition)return;
            captionArea=size;captionLayout=layout;captionThumbPosition=thumbPosition;
            var blockers=CaptionObstacles();
            captionsFit=CaptionLayout.TryPlace(size.x,size.y,blockers,out var card,out var warning);
            if(minimap){
                AddMapObstacles(blockers);blockers.Add(captionsFit?card:ToCaptionBox(verseCard.rectTransform));blockers.Add(captionsFit?warning:ToCaptionBox(edgeWarning.rectTransform));
                bool fits=minimap.UserEnabled&&mapLayoutSize==size&&TacticalMapRules.Clear(minimapBox,size.x,size.y,blockers);
                if(!fits&&minimap.UserEnabled)fits=TacticalMapRules.TryPlacePreferred(size.x,size.y,blockers,out minimapBox);
                mapLayoutSize=size;minimap.Place(size.x,minimapBox,fits);
            }
            if(!captionsFit)return;
            PlaceCaption(verseCard.rectTransform,card);PlaceCaption(edgeWarning.rectTransform,warning);
            float scale=card.H/80f;
            verseName.rectTransform.anchoredPosition=new Vector2(0,29*scale);verseName.rectTransform.sizeDelta=new Vector2(card.W-12,16*scale);
            verse.rectTransform.anchoredPosition=new Vector2(0,-9*scale);verse.rectTransform.sizeDelta=new Vector2(card.W-14,56*scale);
            verseName.fontSize=Mathf.Max(9,Mathf.RoundToInt(11*scale));
            verse.fontSize=Mathf.Max(10,Mathf.RoundToInt((card.W<240?13:14)*scale));
            edgeWarning.fontSize=warning.W<240||warning.H<34?13:15;
        }
        public bool VerifySmokeTacticalMap(Vector3 visible,Vector3 unseen,Vector3 distant){
            if(!game.SmokeMode||!minimap||!game.Playing)return false;
            bool before=touch.activeSelf;SetTouch(true);Canvas.ForceUpdateCanvases();ReflowCaptions(true);Canvas.ForceUpdateCanvases();minimap.RefreshNow();
            bool marker=minimap.SmokeContains(visible),rear=minimap.SmokeContains(unseen),far=minimap.SmokeContains(distant),elite=minimap.SmokeHasVisibleRole(1);bool pass=minimap.gameObject.activeInHierarchy&&minimap.TargetCount>0&&marker&&!rear&&!far&&elite;
            var box=ToCaptionBox(minimap.Area);var blockers=CaptionObstacles();AddMapObstacles(blockers);blockers.Add(ToCaptionBox(verseCard.rectTransform));blockers.Add(ToCaptionBox(edgeWarning.rectTransform));
            bool clear=TacticalMapRules.Clear(box,safeRoot.rect.width,safeRoot.rect.height,blockers);pass&=clear;if(!pass){Debug.LogError($"MINIMAP detail: marker={marker} rear={rear} far={far} elite={elite} clear={clear} rect={box.X},{box.Y},{box.W},{box.H} safe={safeRoot.rect.size}");for(int i=0;i<blockers.Count;i++)if(box.Overlaps(blockers[i],6))Debug.LogError($"MINIMAP overlap {i}: {blockers[i].X},{blockers[i].Y},{blockers[i].W},{blockers[i].H}");}
            Debug.Log("EMBER MINIMAP "+(pass?"PASS":"FAIL")+": actual UI icon count "+minimap.TargetCount+", visible elite, hidden rear and fogged targets, safe controls and captions "+box.W+" px");
            if(!pass)SetTouch(before);return pass;
        }
        public bool VerifySmokeCacheMap(bool visible,Vector3 position){
            if(!game.SmokeMode||!minimap||!game.Playing)return false;
            Canvas.ForceUpdateCanvases();ReflowCaptions(true);Canvas.ForceUpdateCanvases();minimap.RefreshNow();
            return minimap.gameObject.activeInHierarchy&&minimap.SmokeCacheMarker(visible,position);
        }
        public bool VerifySmokeMapGoals(int expected){
            if(!game.SmokeMode||!minimap)return false;Canvas.ForceUpdateCanvases();ReflowCaptions(true);Canvas.ForceUpdateCanvases();minimap.RefreshNow();bool pass=minimap.gameObject.activeInHierarchy&&minimap.GoalCount==expected;if(!pass)Debug.LogError($"EMBER PORTAL MAP detail: active={minimap.gameObject.activeInHierarchy} fitted={minimap.Fitted} goals={minimap.GoalCount}/{expected} playing={game.Playing} area={safeRoot.rect.size} touch={touch.activeSelf}");return pass;
        }
        void LateUpdate(){ReflowCaptions();UpdateDamageNumbers();}
        bool VerifyCaptionRects(){
            var card=ToCaptionBox(verseCard.rectTransform);var warning=ToCaptionBox(edgeWarning.rectTransform);
            var size=safeRoot.rect.size;
            if(!captionsFit||!card.Inside(size.x,size.y)||!warning.Inside(size.x,size.y)||card.Overlaps(warning,4))return false;
            foreach(var reserved in CaptionObstacles())if(card.Overlaps(reserved,4)||warning.Overlaps(reserved,4))return false;
            return verse.preferredHeight<=verse.rectTransform.rect.height+1&&verseName.preferredHeight<=verseName.rectTransform.rect.height+1&&
                edgeWarning.preferredHeight<=edgeWarning.rectTransform.rect.height+1&&!verseCard.raycastTarget&&!verse.raycastTarget;
        }
        // A QA frame changes Canvas render mode and its resolved transforms. Reflow
        // and assert on the actual compositor layout, not merely the pre-capture HUD.
        public bool VerifyCaptureCaptionLayout(){
            if(!game.SmokeMode||!game.Playing||!verseCard.gameObject.activeInHierarchy)return true;
            ReflowCaptions(true);Canvas.ForceUpdateCanvases();
            bool valid=VerifyCaptionRects();
            if(!valid)Debug.LogError("EMBER CAPTION CAPTURE: "+safeRoot.rect.size+" card="+HudRect(verseCard.rectTransform)+" edge="+HudRect(edgeWarning.rectTransform));
            return valid;
        }
        public bool VerifySmokeCaptionLayout(){
            if(!game.SmokeMode||!verseCard.gameObject.activeSelf||!EventSystem.current)return false;
            int oldLayout=game.Player.TouchLayout;bool oldTouch=touch.activeSelf,oldVoice=game.Bell.VoiceOn,oldUlt=ultimateButton.gameObject.activeSelf;
            string oldName=verseName.text,oldLine=verse.text,oldWarning=edgeWarning.text;
            int longest=0;for(int i=1;i<bellDialogue.Length;i++)if(bellDialogue[i].Length>bellDialogue[longest].Length)longest=i;
            verseName.text=bellSpeakers[longest];verse.text=bellDialogue[longest];edgeWarning.text="UWAGA / KRAWĘDŹ ARENY";ultimateButton.gameObject.SetActive(true);
            bool valid=true;var screen=new Vector2Int(Screen.width,Screen.height);var safe=Screen.safeArea;
            try{
                foreach(var simulated in new[]{safe,new Rect(safe.x+safe.width*.04f,safe.y+safe.height*.02f,safe.width*.92f,safe.height*.96f)}){
                    SetSafeRoot(safeRoot,simulated,screen);
                    for(int layout=0;layout<ArenaControlRules.LayoutCount;layout++){
                        game.Player.SetTouchLayout(layout);ApplyTouchLayout();SetTouch(true);Canvas.ForceUpdateCanvases();ReflowCaptions(true);Canvas.ForceUpdateCanvases();
                        game.Bell.SetVoice(false);valid&=verseCard.gameObject.activeSelf&&VerifyCaptionRects();
                        foreach(string line in EmberVoices.ModeLines){
                            verse.text=line;Canvas.ForceUpdateCanvases();valid&=VerifyCaptionRects();
                        }
                        verse.text=bellDialogue[longest];
                        game.Bell.SetVoice(true);valid&=VerifyCaptionRects();
                        bool jump=RoutePointer(touchButtons[2],106,MobileHoldTrigger.Kind.Jump,out var data,out var target);
                        if(target)ExecuteEvents.Execute(target,data,ExecuteEvents.pointerUpHandler);
                        valid&=jump;
                        if(!valid)Debug.LogError("EMBER CAPTION LAYOUT: "+layout+" "+safeRoot.rect.size+" card="+HudRect(verseCard.rectTransform)+" edge="+HudRect(edgeWarning.rectTransform)+" text="+verse.preferredHeight);
                    }
                }
            }finally{
                game.Bell.SetVoice(oldVoice);game.Player.SetTouchLayout(oldLayout);ApplyTouchLayout();SetTouch(oldTouch);ultimateButton.gameObject.SetActive(oldUlt);
                verseName.text=oldName;verse.text=oldLine;edgeWarning.text=oldWarning;SetSafeRoot(safeRoot,safe,screen);Canvas.ForceUpdateCanvases();ReflowCaptions(true);
            }
            Canvas.ForceUpdateCanvases();
            return valid&&VerifyCaptionRects();
        }
        public bool VerifySmokeLoreCaption(){
            if(!game.SmokeMode||!game.Playing)return false;
            MarkLore(6,true);BellOverlay();Canvas.ForceUpdateCanvases();ReflowCaptions(true);Canvas.ForceUpdateCanvases();
            bool ok=verseCard.gameObject.activeSelf&&verse.text==LoreRecords[6]&&VerifyCaptionRects();
            lastLore=-1;loreUntil=0;BellOverlay();return ok;
        }
        bool VerifySanityLayout(){
            var sanity=HudRect(sanityPanel.rectTransform);var health=HudRect(healthPanel.rectTransform);
            var score=HudRect(combatScore.rectTransform);var xp=HudRect(runXp.rectTransform);
            if(sanity.Overlaps(health)||sanity.Overlaps(score)||sanity.Overlaps(xp)||score.Overlaps(health))return false;
            if(touch.activeSelf)foreach(var button in touchButtons)
                if(button.gameObject.activeSelf&&(sanity.Overlaps(HudRect(button))||xp.Overlaps(HudRect(button)))){if(game.SmokeMode)Debug.Log("EMBER HUD overlap "+button.name+" "+HudRect(button)+" xp="+xp+" sanity="+sanity);return false;}
            return true;
        }
        public bool VerifySmokeRally(int amount)=>game.SmokeMode&&lastRecoverable==amount&&rallyFill.gameObject.activeSelf==(amount>0)
            &&rallyTimer.gameObject.activeSelf==(amount>0)
            &&(amount==0||Mathf.Abs(rallyTimer.rectTransform.sizeDelta.x-174*game.Vitality.RallyFraction)<.01f)
            &&Mathf.Abs(rallyFill.rectTransform.sizeDelta.x-healthFill.rectTransform.sizeDelta.x-174*amount/(float)game.Vitality.Capacity)<.01f&&healthText.text.Contains(game.Vitality.Hp+" / "+game.Vitality.Capacity)&&(amount==0||healthText.text.Contains("+"+amount));
        public bool VerifySmokeResourceColors()=>game.SmokeMode&&healthFill.color.r>healthFill.color.g&&healthFill.color.r>healthFill.color.b&&sanityFill.color.b>=sanityFill.color.r&&sanityFill.color.b>sanityFill.color.g&&(!game.Rules.HomingReady||homingButton.color.b>homingButton.color.r);
        public bool VerifySmokeCounterHeal(int amount)=>game.SmokeMode&&counterHeal==amount&&stepState.text.Contains("+"+amount+" PŻ");
        public bool VerifySmokeSanity(){
            if(!game.SmokeMode||!sanityText.text.Contains("MAGNES −15%"))return false;
            bool prior=touch.activeSelf;SetTouch(false);Canvas.ForceUpdateCanvases();bool valid=VerifySanityLayout();
            SetTouch(true);Canvas.ForceUpdateCanvases();valid&=VerifySanityLayout();
            SetTouch(prior);return valid;
        }
        public void Tick(float time,float record){UpdateSanityHud();UpdateActionRims();
            UpdateUltimate();UpdateCombatBell();UpdateArchive();UpdateArenaEvent();UpdateStage(time);if(assistLabel.gameObject.activeSelf!=game.Player.AssistLocked)assistLabel.gameObject.SetActive(game.Player.AssistLocked);
            var vitality=game.Vitality;
            if(lastHp!=vitality.Hp||lastCapacity!=vitality.Capacity||lastRecoverable!=vitality.RecoverableHp){
                lastHp=vitality.Hp;lastCapacity=vitality.Capacity;lastRecoverable=vitality.RecoverableHp;
                healthText.text=(vitality.LowHealth&&lastRecoverable==0?"NISKIE ":"")+"PŻ "+lastHp+" / "+vitality.Capacity+(lastRecoverable>0?"  +"+lastRecoverable:"");
                healthText.color=vitality.LowHealth?new Color(1,.48f,.37f):ivory;
                healthFill.color=vitality.LowHealth?new Color(1,.19f,.17f):vitality.Wounded?new Color(.92f,.27f,.24f):new Color(.80f,.24f,.27f);
                healthFill.rectTransform.sizeDelta=new Vector2(174*lastHp/(float)vitality.Capacity,0);
                rallyFill.rectTransform.sizeDelta=new Vector2(174*(lastHp+lastRecoverable)/(float)lastCapacity,0);rallyFill.gameObject.SetActive(lastRecoverable>0);
                rallyTimer.gameObject.SetActive(lastRecoverable>0);
            }
            if(lastRecoverable>0)rallyTimer.rectTransform.sizeDelta=new Vector2(174*vitality.RallyFraction,2);
            float danger=vitality.DangerFraction*.24f;
            float pulse=game.Player.ReduceMotion?0:vitality.Flash*.45f;
            damageVignette.color=new Color(.73f,.025f,.06f,Mathf.Max(danger,pulse));
            UpdateCriticalMarker(Time.unscaledTime);float hitPulse=Mathf.Max(0,hitUntil-Time.unscaledTime);gemPulse=Mathf.Max(0,gemPulse-Time.deltaTime);
            var mode=game.Player.Weapon.Mode;Color modeTint=game.Player.Weapon.DropWeaponActive?(game.WeaponDrops.ActiveWeapon==DropWeaponKind.RiftRepeater?new Color(.22f,.86f,1):game.WeaponDrops.ActiveWeapon==DropWeaponKind.GravityMaul?new Color(.78f,.42f,1):new Color(.28f,1,.56f)):mode==FocusMode.Lance?new Color(.25f,.9f,1):mode==FocusMode.Scythe?new Color(.35f,1,.50f):mode==FocusMode.EmberStar?Gold:mode==FocusMode.StormOrb?new Color(.78f,.42f,1):ivory;focusRail.gameObject.SetActive(mode!=FocusMode.Daggers||game.Player.Weapon.DropWeaponActive);focusFill.color=modeTint;focusFill.rectTransform.sizeDelta=new Vector2(44*game.Player.Weapon.FocusReady,0);float gap=game.Player.Weapon.Firing?10:6;if(!game.Player.ReduceMotion)gap+=hitPulse*36;if(mode==FocusMode.Scythe&&!game.Player.Weapon.DropWeaponActive)gap+=4;
            if(game.Player.AssistLocked){gap*=.72f;modeTint=Color.Lerp(modeTint,new Color(.16f,1,.85f),.65f);}
            for(int i=0;i<4;i++){reticle[i].rectTransform.anchoredPosition=i==0?new Vector2(-gap,0):i==1?new Vector2(gap,0):i==2?new Vector2(0,-gap):new Vector2(0,gap);reticle[i].color=hitPulse>0?new Color(1,.48f,.12f):modeTint;}
            gemFeedback.color=new Color(.2f,1,.65f,gemPulse/.34f);
            Number(clock,Mathf.FloorToInt(time*1000),ref shown);Number(best,Mathf.FloorToInt(record*1000),ref shownBest);int value=Mathf.FloorToInt(record*1000);if(menuBest!=value){menuBest=value;if(game.RunMode==0&&game.RunDifficulty==0&&game.RunHero==0&&game.SelectedMode==0&&game.SelectedDifficulty==0&&game.Profile.selectedHero==0)recordLabel.text="REKORD PŻ  "+record.ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+" s   /   KLASYK "+game.ClassicBest.ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+" s";}
            int currentMode=game.Player.Weapon.DisplayModeId;if(currentMode!=lastMode){lastMode=currentMode;modeLabel.text=game.Player.Weapon.ModeName;modeLabel.color=game.Player.Weapon.DropWeaponActive?Gold:game.Player.Weapon.Evolved?Gold:new Color(.95f,.77f,.46f);}
            if(time>=threatAt||time==0){threatAt=time+.12f;var pl=game.Player.transform;Vector3 v=game.Pool.Threats(pl.position,pl.forward,pl.right);threatLabel.text=(v.x>.15f?"◀ LEWA  ":"")+(v.z>.15f?"▼ TYŁ  ":"")+(v.y>.15f?"PRAWA ▶":"");}
            UpdateFlow(time);
            var score=game.Score;int edge=Mathf.CeilToInt(ArenaControlRules.EdgeDanger(game.Player.transform.position.x,game.Player.transform.position.z)*10f);
            int wave=game.WaveNumber,eliteCount=game.Pool.ActiveElites;if(lastCombo!=score.Combo||lastKills!=score.Kills||lastWave!=wave||lastEliteCount!=eliteCount){lastCombo=score.Combo;lastKills=score.Kills;lastWave=wave;lastEliteCount=eliteCount;combatScore.text="FALA "+wave+"  •  POK. "+score.Kills+(score.Overdrive?"\nŻAR ×"+score.Combo+"   +25%":score.Combo>1?"\nSERIA ×"+score.Combo:"")+(eliteCount>0?"\nELITA "+eliteCount:"");
                comboBar.color=score.Overdrive?Gold:Ice;
            }
            if(lastEdge!=edge){lastEdge=edge;edgeWarning.text=edge>0?(game.Player.SafeArena?"BARIERA ARENY":"UWAGA / KRAWĘDŹ ARENY"):"";edgeWarning.color=new Color(1,.34f,.12f,.35f+edge*.065f);}
            var effects=game.Relics;int veil=Mathf.CeilToInt(effects.Remaining(RelicKind.Veil)),haste=Mathf.CeilToInt(effects.Remaining(RelicKind.Haste)),gravity=Mathf.CeilToInt(effects.Remaining(RelicKind.Gravity));int status=veil+32*haste+1024*gravity+32768*effects.Picks+(effects.WardReady?16384:0)+((int)effects.Pact<<24);
            if(lastRelic!=status){lastRelic=status;relicText.text="PERKI  "+effects.Picks+(effects.Pact!=PactKind.None?"  /  "+PactRules.ShortName(effects.Pact):effects.WardReady?"  /  TARCZA":"  /  RELIKTY")+"\n"+(veil>0?"OSŁONA "+veil+"s  ":"")+(haste>0?"PĘD "+haste+"s  ":"")+(gravity>0?"MAGNES "+gravity+"s":"");}
            UpdateBossBar(game.Pool.ActiveBoss);
            var rules=game.Rules;int altMode=game.Player.Weapon.DropWeaponActive?5+(int)game.WeaponDrops.ActiveWeapon:(int)game.Player.Weapon.Mode;if(lastLevel==rules.Level&&lastGems==rules.Gems&&lastCharges==rules.Charges&&lastAltMode==altMode)return;
            lastLevel=rules.Level;lastGems=rules.Gems;lastCharges=rules.Charges;lastAltMode=altMode;
            if(homingButton){homingButton.color=rules.HomingReady?new Color(.25f,.54f,.95f,.96f):new Color(.37f,.41f,.47f,.92f);homingLabel.color=rules.HomingReady?new Color(.72f,.90f,1):new Color(.72f,.76f,.80f);string label=altMode==0?"MOC":"ALT";homingLabel.text=!rules.HomingEnabled?label+"\nPOZ. 3":rules.HomingReady?label+"\n"+rules.Charges:label+"\nBRAK";}
            string power=altMode==0?"HOMING":"ALT";
            string detail=rules.Level==1?rules.Gems+"/10":rules.Level==2?rules.Gems+"/70":rules.Level==3?rules.Charges+"/150 • "+power:"MAX • "+power+": "+rules.Charges;
            progressLabel.text="MOC "+rules.Level+" / 4\n"+detail;
            float fraction=rules.Level==1?rules.Gems/10f:rules.Level==2?(rules.Gems-10)/60f:rules.Level==3?rules.Charges/150f:1;
            progressFill.rectTransform.sizeDelta=new Vector2(180*Mathf.Clamp01(fraction),0);
        }
        Image bossTrail;
        int bossGeneration;
        float trailingHp,holdDamageUntil;
        bool bossFury;
        void UpdateBossBar(EnemyBase boss){
            if(!boss){
                if(lastBoss>=0){bossRail.gameObject.SetActive(false);lastBoss=-1;}
                if(previousPhase!=""){phaseLabel.text=previousPhase="";}
                return;
            }
            string phase=boss.PhaseLabel;
            if(phase!=previousPhase)phaseLabel.text=previousPhase=phase;
            int hp=Mathf.CeilToInt(boss.HealthFraction*100);
            bool fresh=lastBoss<0||bossGeneration!=boss.SpawnGeneration;
            float prior=trailingHp;
            if(fresh||game.Player.ReduceMotion||hp>lastBoss){trailingHp=hp;holdDamageUntil=0;}
            else if(hp<lastBoss&&trailingHp==lastBoss)holdDamageUntil=Time.unscaledTime+.16f;
            else if(game.Playing&&Time.unscaledTime>=holdDamageUntil)
                trailingHp=Mathf.MoveTowards(trailingHp,hp,Time.unscaledDeltaTime*55f);
            if(fresh||prior!=trailingHp)bossTrail.rectTransform.sizeDelta=new Vector2(2.48f*trailingHp,0);
            if(!fresh&&lastBoss==hp&&bossFury==boss.Enraged&&lastBossTitle==boss.BossTitle)return;
            bossGeneration=boss.SpawnGeneration;lastBoss=hp;lastBossTitle=boss.BossTitle;bossFury=boss.Enraged;
            bossRail.gameObject.SetActive(true);bossFill.rectTransform.sizeDelta=new Vector2(2.48f*hp,0);
            bossText.text=lastBossTitle+(bossFury?" • FURIA":"")+"  "+hp+"%";
            bossFill.color=bossFury?new Color(1,.28f,.12f):boss.Kind==EnemyKind.TideLord?new Color(.14f,.83f,.8f):
                boss.Kind==EnemyKind.VeilBoss?new Color(1,.49f,.12f):new Color(.65f,.2f,.98f);
        }
        void BellOverlay(){
            var bell=game.Bell;
            int id=bell.CurrentLine;
            int speech=game.Prologue?game.Prologue.SpeechCaption:-1;
            if(speech>=0)loreUntil=0;
            int shown=id>=0?id:speech>=0?200+speech:lastLore>=0&&Time.unscaledTime<loreUntil?100+lastLore:-1;
            if(shown!=previousVerse){
                previousVerse=shown;verseCard.gameObject.SetActive(shown>=0);
                if(id>=0){verseName.text=bellSpeakers[id];verse.text=bellDialogue[id];}
                else if(shown>=200&&speech<EmberVoices.ModeClips.Length){
                    verseName.text=RunOptions.ModeName(speech).ToUpperInvariant();
                    verse.text=EmberVoices.ModeLines[speech];
                }
                else if(shown>=200){
                    var boss=game.Pool.ActiveBoss;
                    verseName.text=boss?boss.BossTitle:"GŁOS OTCHŁANI";
                    verse.text=EmberVoices.BossLines[speech-EmberVoices.ModeClips.Length];
                }
                else if(shown>=100){verseName.text="SZEPT OTCHŁANI";verse.text=LoreRecords[shown-100];}
            }
            var player=game.Player.transform;
            for(int i=0;i<3;i++){
                var m=sealMarkers[i];bool show=bell.Showing(i);
                if(show!=m.gameObject.activeSelf)m.gameObject.SetActive(show);
                if(!show)continue;
                var delta=bell.Position(i)-player.position;
                float angle=-Mathf.Atan2(Vector3.Dot(player.right,delta),Vector3.Dot(player.forward,delta))*Mathf.Rad2Deg;
                var turn=Quaternion.Euler(0,0,angle);
                m.rectTransform.localRotation=turn;
                m.rectTransform.anchoredPosition=turn*(Vector3.up*(i==2?86:64));
            }
        }
        bool newLore;
        public void MarkLore(int index,bool discovered){lastLore=index;newLore=discovered;loreUntil=Time.unscaledTime+8f;lastStageKey=-1;}
        float contractUntil;int lastContractReward;
        public void MarkContract(int reward){lastContractReward=reward;contractUntil=Time.unscaledTime+3f;lastStageKey=-1;}
        public void MarkCheckpoint(){checkpointUntil=Time.unscaledTime+2.8f;lastStageKey=-1;}
        public void MarkStage(){stageUntil=Time.unscaledTime+2.2f;lastStageKey=-1;}
        void UpdateStage(float time){
            BellOverlay();
            var campaign=game.Campaign;
            if(campaign!=null){
                int campaignKey=170000000+campaign.Mission.Index*100000+(int)campaign.Phase*10000+campaign.SecondsLeft*100+campaign.KillsLeft;
                campaignKey=unchecked(campaignKey*31+campaign.GemsLeft*64+campaign.EvadesLeft*8+campaign.BellsLeft);
                campaignKey=unchecked(campaignKey*131+(campaign.OnTime?campaign.ParTimeLeft:-1));
                campaignKey=unchecked(campaignKey*131+Mathf.Min(campaign.DamageTaken,campaign.Mission.DamageLimit+1));
                if(lastStageKey==campaignKey)return;lastStageKey=campaignKey;
                string goals=campaign.Phase==CampaignPhase.BossReady?"POKONAJ "+ArenaCodex.Name(campaign.Mission.Boss.Value).ToUpperInvariant():
                    campaign.Phase==CampaignPhase.Complete?"MISJA UKOŃCZONA":campaign.Phase==CampaignPhase.Failed?"MISJA NIEUKOŃCZONA":
                    campaign.SecondsLeft+" s / "+PolishCountRules.Format(campaign.KillsLeft,"wróg","wrogowie","wrogów")+
                    (campaign.GemsLeft>0?" / "+PolishCountRules.Format(campaign.GemsLeft,"klejnot","klejnoty","klejnotów"):"")+
                    (campaign.EvadesLeft>0?" / "+PolishCountRules.Format(campaign.EvadesLeft,"unik","uniki","uników"):"")+
                    (campaign.BellsLeft>0?" / "+PolishCountRules.Format(campaign.BellsLeft,"dzwon","dzwony","dzwonów"):"");
                string par=campaign.OnTime?campaign.ParTimeLeft+" s":"—";
                string loss=campaign.WithinDamageLimit?campaign.DamageTaken+"/"+campaign.Mission.DamageLimit:"—";
                stageText.text="M"+(campaign.Mission.Index+1)+"/9 • czas "+par+" • straty "+loss+"\n"+goals;
                stageText.color=campaign.Phase==CampaignPhase.Complete?Gold:campaign.Phase==CampaignPhase.BossReady?Ice:ivory;return;
            }
            int countdown=game.BossCountdown(out var upcoming);
            if(countdown>0&&!game.Bell.Rules.Visible){
                int warningKey=-900000-(int)upcoming*10-countdown;
                if(lastStageKey==warningKey)return;
                lastStageKey=warningKey;
                stageText.text="NADCHODZI   /   "+countdown+" s\n"+ArenaCodex.Name(upcoming).ToUpperInvariant()+
                    (game.Expedition.Risky?"\nRYZYKO +15% OBRAŻEŃ":"");
                stageText.color=Gold;return;
            }
            var expedition=game.Expedition;
            if(expedition.Enabled){
                int expeditionKey=100000000+expedition.Act*100000+(int)expedition.Phase*10000+expedition.SecondsLeft*100+expedition.KillsLeft+(expedition.Risky?500000:0);
                if(lastStageKey==expeditionKey)return;lastStageKey=expeditionKey;
                string scene=expedition.Scene==0?"KATEDRA":expedition.Scene==2?"ZATOPIONE MIASTO":"OTCHŁAŃ";
                stageText.text=expedition.Phase==ExpeditionPhase.Portal?(expedition.FinalAct?"WEJDŹ W TURKUSOWE WYJŚCIE\nPielgrzymka ukończona":"WYBIERZ PORTAL\nTURKUS: +20 PŻ / +10 PD\nZŁOTO: +40 PD / +15% ciosy"):
                    expedition.Phase==ExpeditionPhase.Complete?"PIELGRZYMKA UKOŃCZONA":"AKT "+expedition.Act+"/3 / "+scene+"\n"+(expedition.Phase==ExpeditionPhase.Boss?"POKONAJ "+ArenaCodex.Name(expedition.Boss).ToUpperInvariant():"Przetrwaj "+expedition.SecondsLeft+" s / pokonaj "+PolishCountRules.Format(expedition.KillsLeft,"wroga","wrogów","wrogów"))+(expedition.Risky?"\nRYZYKO +15% OBRAŻEŃ":"");
                stageText.color=expedition.Phase==ExpeditionPhase.Portal?Ice:expedition.Risky?Gold:ivory;return;
            }
            var ritual=game.Bell.Rules;
            if(ritual.Visible){
                int left=Mathf.CeilToInt(ritual.Remaining);
                int ritualKey=-10-(int)ritual.State*100-left-ritual.Shots*1000;
                if(lastStageKey==ritualKey)return;
                lastStageKey=ritualKey;
                stageText.text=ritual.State==TollState.Calling?"WEJDŹ W OKO  /  "+left+" s\nDzwon pod katedrą":
                    ritual.State==TollState.Fork?"WYBIERZ ZNAK  /  "+left+" s\nTarcza + PŻ lub ostrza":
                    ritual.State==TollState.Shelter?"OSŁONA   •   +20 PD\nZdrowie i spokój":
                    ritual.State==TollState.Swarm?"ŁOWY   •   +20 PD\nOstrza: "+ritual.Shots+"   /   "+left+" s":"GŁĘBIA MILCZY\nRytuał wygasł";
                stageText.color=ritual.State==TollState.Shelter?Ice:Gold;return;
            }
            int stage=game.Stages.Stage;
            bool cleared=Time.unscaledTime<stageUntil&&stage>1;
            int seconds=stage==1?Mathf.CeilToInt(Mathf.Max(0,30-time)):stage==4?Mathf.CeilToInt(Mathf.Max(0,150-time)):0;
                        var cp=game.Checkpoints;bool sealCleared=cp.Completed>0&&Time.unscaledTime<checkpointUntil;
            int cpTime=cp.TimeLeft(time),cpKills=cp.KillsLeft(game.Score.Kills),cpBoss=cp.BossesLeft(game.Rewards.Bosses,game.RunMode);
            var contracts=game.Contracts;int contractProgress=contracts.Progress(game.Score.Kills,game.Rules.Gems,game.Dash.PerfectEvades);bool showContract=((int)(time/6)%2)==1;
            bool contractWon=Time.unscaledTime<contractUntil;
            int key=unchecked(stage*1000+seconds+(cleared?100:0)+game.RunMode*10000+cp.Completed*137219+cpTime*311+cpKills*379+cpBoss*851+(sealCleared?214748:0)+(lastLore>=0&&Time.unscaledTime<loreUntil?872133:0)+contracts.Completed*9337+contractProgress*7411+(showContract?1951:0)+(contractWon?55511:0));
            if(lastStageKey==key)return;lastStageKey=key;
            string objective=game.RunMode==RunOptions.Rush?(stage<5?"Pokonaj bossa "+stage+"/4":"Rytuał bez końca"):stage==1?"Przetrwaj "+seconds+" s":stage==2?"Pokonaj Strażnika":stage==3?"Pokonaj Wyrocznię":stage==4?"Przetrwaj "+seconds+" s":"Próba bez końca";
            stageText.text=cleared?"ETAP ZALICZONY\n+20 PD • +20 PŻ":"ETAP "+stage+"/5\n"+objective;
            string seal=sealCleared?"PIECZĘĆ "+cp.Completed+"/6  +"+cp.Reward+" PD":cp.Final?"6/6 • PIECZĘCIE ZDOBYTE":game.RunMode==RunOptions.Rush?"PIECZĘĆ "+(cp.Completed+1)+"/6  • "+PolishCountRules.Format(cpBoss,"boss","bossów","bossów"):"PIECZĘĆ "+(cp.Completed+1)+"/6  • "+(cpTime>0?cpTime+"s ":"")+(cpKills>0?PolishCountRules.Format(cpKills,"cel","cele","celów")+" ":"")+(cpBoss>0?PolishCountRules.Format(cpBoss,"boss","bossów","bossów"):"");
            if(contractWon)seal="WYZWANIE ZALICZONE  +"+lastContractReward+" PD";
            else if(showContract&&!sealCleared)seal="WYZWANIE: "+contracts.Description(game.Score.Kills,game.Rules.Gems,game.Dash.PerfectEvades);
            bool loreNew=newLore&&lastLore>=0&&Time.unscaledTime<loreUntil;
            stageText.text+="\n"+(loreNew?"SZEPT ODKRYTY • KODEKS":seal);
            stageText.color=cleared||sealCleared?Gold:Ice;
        }
        void UpdateArenaEvent(){
            var clock=game.ArenaEvents;
            var weather=game.Weather;
            bool showWeather=clock.Phase==ArenaEventPhase.Idle&&weather.Phase!=AbyssWeatherPhase.Clear&&game.Playing;
            if(showWeather){
                if(!eventCard.gameObject.activeSelf)eventCard.gameObject.SetActive(true);
                int remain=Mathf.CeilToInt(weather.Remaining);
                int weatherKey=20000+(int)weather.Kind*1000+(int)weather.Phase*100+remain;
                bool forecast=weather.Phase==AbyssWeatherPhase.Forecast;
                if(eventKey!=weatherKey){
                    eventKey=weatherKey;bool ash=weather.Kind==AbyssWeatherKind.AshenBlizzard;
                    eventText.text=(ash?"ZAWIEJA POPIOŁU":"KRWAWY DESZCZ")+"   "+(forecast?"ZA ":"")+remain+"s\n"+(ash?"Gęsta mgła / ruch -16%":"Krwawa mgła / ruch -8%");
                    eventText.color=forecast?Gold:ash?Ice:new Color(1,.48f,.36f);eventFill.color=eventText.color;
                }
                eventFill.rectTransform.sizeDelta=new Vector2(270*Mathf.Clamp01(weather.Remaining/(forecast?AbyssWeatherClock.ForecastSeconds:AbyssWeatherClock.ActiveSeconds)),0);
                return;
            }
            bool visible=clock.Phase!=ArenaEventPhase.Idle&&game.Playing;
            if(eventCard.gameObject.activeSelf!=visible)eventCard.gameObject.SetActive(visible);
            if(!visible){eventKey=-1;return;}
            int seconds=Mathf.CeilToInt(clock.Remaining);
            int key=(int)clock.Kind*1000+(int)clock.Phase*100+seconds;
            if(key!=eventKey){
                eventKey=key;bool warning=clock.Phase==ArenaEventPhase.Warning;
                string name=clock.Kind==ArenaEventKind.BloodSurge?"KRWAWY REZONANS":clock.Kind==ArenaEventKind.RiftGravity?"SZCZELINA GRAWITACYJNA":clock.Kind==ArenaEventKind.CrystalEcho?"ECHO KRYSZTAŁÓW":clock.Kind==ArenaEventKind.GemRain?"BURZA KRYSZTAŁÓW":clock.Kind==ArenaEventKind.Frenzy?"SZAŁ ROJU":clock.Kind==ArenaEventKind.Quiet?"MARTWA CISZA":clock.Kind==ArenaEventKind.Debt?"DŁUG KRWI":clock.Kind==ArenaEventKind.EmberHunt?"ŁOWY ŻARU":clock.Kind==ArenaEventKind.BlackTide?"CZARNY PRZYPŁYW":clock.Kind==ArenaEventKind.GraveWeight?"CIĘŻAR GROBU":clock.Kind==ArenaEventKind.SilentFlame?"MILCZĄCY OGIEŃ":"PRZEŁADOWANIE";
                string bonus=clock.Kind==ArenaEventKind.BloodSurge?"+20% tempo czarów":clock.Kind==ArenaEventKind.RiftGravity?"-28% grawitacja":clock.Kind==ArenaEventKind.CrystalEcho?"+4 m magnes":clock.Kind==ArenaEventKind.GemRain?"8 klejnotów w czasie":clock.Kind==ArenaEventKind.Frenzy?"+15% tempo wrogów / więcej klejnotów":clock.Kind==ArenaEventKind.Quiet?"-20% tempo wrogów":clock.Kind==ArenaEventKind.Debt?"+25% moc / +15% otrzym. obrażeń":clock.Kind==ArenaEventKind.EmberHunt?"+8% tempo wrogów / nagroda co 3 cele":clock.Kind==ArenaEventKind.BlackTide?"Wrogowie +12% / 3 ryzyk. klejnoty +6 PŻ":clock.Kind==ArenaEventKind.GraveWeight?"+35% grawitacja / +5 m magnes":clock.Kind==ArenaEventKind.SilentFlame?"-25% tempo / +40% moc":"4 ładunki lub klejnoty / unik";
                eventText.text=name+"   "+(warning?"ZA ":"")+seconds+"s\n"+bonus;
                eventText.color=warning?Gold:clock.Kind==ArenaEventKind.BloodSurge||clock.Kind==ArenaEventKind.SilentFlame?new Color(1,.48f,.36f):clock.Kind==ArenaEventKind.RiftGravity||clock.Kind==ArenaEventKind.GraveWeight?new Color(.74f,.64f,1):Ice;
                eventFill.color=eventText.color;
            }
            eventFill.rectTransform.sizeDelta=new Vector2(270*Mathf.Clamp01(clock.Remaining/(clock.Phase==ArenaEventPhase.Warning?ArenaEventClock.WarningSeconds:ArenaEventClock.ActiveSeconds)),0);
        }
        public bool VerifySmokeArenaEvent(string expected=null)=>game.SmokeMode&&eventCard.gameObject.activeSelf&&eventText.text.Length>0&&(expected==null||eventText.text.Contains(expected));
        int lastFlow;
        void UpdateFlow(float time){
            var dash=game.Dash;
            int xp=game.Rewards.Preview(time);
            if(time==0)riskUntil=bonusUntil=0;
            int flow=time<bonusUntil?3:time<riskUntil?1:game.Relics.Primed>0?2:0;
            if(xp!=previousXp||flow!=lastFlow){
                runXp.color=flow==0?Ice:Gold;
                runXp.text="+"+xp+" PD"+(flow==3?"  /  "+(lastBonus==4?"KONTRA":"ODKRYCIE")+" +"+lastBonus:flow==1?"   /   RYZYKO +3":flow==2?"   /   SALWA +4":"   /   próba");
                previousXp=xp;lastFlow=flow;
            }
            int state=dash.Riposte>0?-2:dash.Dodging?-1:Mathf.CeilToInt(dash.Recharge*10);
            bool touchMode=game.Player.TouchMode;
            if(state!=-2)counterHeal=0;if(state!=previousDash||touchMode!=previousDashTouch){
                stepState.text=state==-2?(counterHeal>0?"KONTRA +50% / +"+counterHeal+" PŻ":"KONTRA   +50%"):state==-1?"USKOK":state>0?"UNIK    "+(state*.1f).ToString("0.0")+" s":game.Player.TouchMode?"UNIK GOTOWY":"[F]  UNIK GOTOWY";
                dashFill.color=state<0?Gold:Ice;previousDash=state;previousDashTouch=touchMode;
            }
            if(dashButton)dashButton.color=dash.Recharge>0?new Color(.6f,.68f,.71f):Ice;
            dashFill.rectTransform.sizeDelta=new Vector2(170*Mathf.Clamp01(1-dash.Recharge/game.Profile.DashSeconds),4);
            comboBar.rectTransform.sizeDelta=new Vector2(150*Mathf.Clamp01(game.Score.Remaining/2.8f),3);
            var p=game.Player.transform;var incoming=game.Pool.IncomingDirection(p.position);
            bool danger=incoming.sqrMagnitude>.001f;
            if(arrow.gameObject.activeSelf!=danger)arrow.gameObject.SetActive(danger);
            if(danger){
                float a=Mathf.Atan2(Vector3.Dot(incoming,p.right),Vector3.Dot(incoming,p.forward));
                arrow.rectTransform.localRotation=Quaternion.Euler(0,0,-a*Mathf.Rad2Deg);
                arrow.rectTransform.anchoredPosition=new Vector2(Mathf.Sin(a),Mathf.Cos(a))*(game.Player.ReduceMotion?69:69+5*Mathf.Sin(time*14));
            }
        }
        void OnDestroy(){if(damageSprite)Destroy(damageSprite);if(damageTexture)Destroy(damageTexture);}
        public void TogglePacts(){
            if(PactMode){ShowPerks();return;}
            if(!game.Relics.PactsAvailable||!perkCard.activeSelf)return;
            PactMode=true;perkTitle.text="ZAWIERASZ PAKT?";perkSubtitle.text="Jeden pakt na próbę. Premia i cena działają do końca.";
            for(int i=0;i<perkChoices.Length;i++)perkChoices[i].gameObject.SetActive(false);
            foreach(var button in pactButtons)button.transform.parent.gameObject.SetActive(true);
            redraw.transform.parent.gameObject.SetActive(false);pactSwitch.transform.parent.gameObject.SetActive(true);
            ((RectTransform)pactSwitch.transform.parent).anchoredPosition=new Vector2(0,-137);
            pactSwitch.text="WRÓĆ DO DARÓW";
        }
        public bool VerifySmokePactPanel(){
            if(!game.SmokeMode||!pactSwitch.transform.parent.gameObject.activeSelf||!game.Relics.PactsAvailable)return false;
            pactSwitch.transform.parent.GetComponent<Button>().onClick.Invoke();if(!PactMode||!pactButtons[0].transform.parent.gameObject.activeSelf)return false;
            pactSwitch.transform.parent.GetComponent<Button>().onClick.Invoke();if(PactMode||!game.Relics.PactsAvailable)return false;
            pactSwitch.transform.parent.GetComponent<Button>().onClick.Invoke();
            return PactMode&&pactButtons[1].transform.parent.gameObject.activeSelf&&pactButtons[2].transform.parent.gameObject.activeSelf&&VerifySmokeMenuBounds();
        }
        public bool VerifySmokePactSelect(){if(!game.SmokeMode||!PactMode)return false;pactButtons[0].transform.parent.GetComponent<Button>().onClick.Invoke();return !PactMode&&game.Relics.Pact==PactKind.Blood;}
        public bool VerifySmokePactStatus()=>game.SmokeMode&&relicText.text.Contains("KREW");
        public void ShowPerks(){
            PactMode=false;
            perkSubtitle.text=EvolutionRules.ShortName(game.Player.Weapon.Mode)+"    /    "+(game.Relics.RedrawEarned?"Cel osiągnięty • +1 zmiana darów":RelicRules.Objective(game.RunMode)+" → +1 zmiana darów");
            foreach(var button in pactButtons)button.transform.parent.gameObject.SetActive(false);
            bool available=game.Relics.PactsAvailable;pactSwitch.transform.parent.gameObject.SetActive(available);
            ((RectTransform)pactSwitch.transform.parent).anchoredPosition=new Vector2(215,-137);
            pactSwitch.text=(game.Player.TouchMode?"":"[P] ")+"PAKTY";
            redraw.transform.parent.gameObject.SetActive(true);((RectTransform)redraw.transform.parent).anchoredPosition=new Vector2(available?-125:0,-137);
            redraw.text=game.Relics.CanReroll?(game.Player.TouchMode?"":"[TAB]   ")+"ZMIEŃ DARY   /   "+game.Relics.Rerolls:"BRAK PRZELOSOWAŃ";
            redraw.transform.parent.GetComponent<Button>().interactable=game.Relics.CanReroll;
            int total=game.Relics.OfferedCount;perkTitle.text=total==1?"WYBIERZ DAR":"WYBIERZ 1 Z "+total+" DARÓW";
            for(int i=0;i<perkChoices.Length;i++)perkChoices[i].gameObject.SetActive(false);
            for(int slot=0;slot<total;slot++){
                var kind=game.Relics.OfferedAt(slot);int i=(int)kind;
                if(i<0||i>=perkChoices.Length)continue;
                var button=perkChoices[i];button.gameObject.SetActive(true);
                int rank=game.Relics.Rank(kind);
                var rect=button.transform as RectTransform;
                rect.anchoredPosition=new Vector2((slot-(total-1)*.5f)*250f,-18f);
                button.interactable=game.Relics.CanChoose(kind);
                perkNames[i].text=(slot+1)+"   "+perks[i]+"  ×"+(rank+1);
                perkEffects[i].text=i==4&&!game.Rules.HomingEnabled?"Zwrot ładunku za zabójstwo\nod III poziomu mocy":effectsText[i];
                if(kind==RelicRules.AwakeningGift(game.RunHero)&&!game.Relics.Awakened(game.RunHero)){
                    perkEffects[i].text+="\nULT+ "+RelicRules.Awakening(game.RunHero);
                }
                perkEffects[i].resizeTextForBestFit=true;perkEffects[i].resizeTextMinSize=10;perkEffects[i].resizeTextMaxSize=14;
                int mask=game.Relics.EvolutionUnlocks(kind),count=0;string shortName="";
                for(int form=0;form<EvolutionRules.Forms;form++)if((mask&(1<<form))!=0){count++;shortName=EvolutionRules.ShortName((FocusMode)form);}
                int synergy=game.Relics.SynergyUnlocks(kind);
                bool mastery=kind==ClassMastery.Gift(game.RunHero);
                perkEvolution[i].text=mastery?(synergy!=0?(count>0?"KLASA + SYNERGIA\n+ EWOLUCJA":"KLASA +6%\nSYNERGIA"):count>0?"KLASA +6%\nEWOLUCJA":"KLASA\n+6% BRONI"):synergy!=0?(count>0?"SYNERGIA +\nEWOLUCJA":"SYNERGIA\nNOWA"):count==0?"":count==1?"EWOLUCJA\n"+shortName:"EWOLUCJE\n×"+count;
                if(perkEvolution[i].text.Length==0&&game.Relics.Ingredient(game.Player.Weapon.Mode,kind))
                    perkEvolution[i].text="DO EWOLUCJI\n"+EvolutionRules.ShortName(game.Player.Weapon.Mode);
                if(!mastery&&count==0){if((synergy&128)!=0)perkEvolution[i].text="MROŹNA KOTWICA\n1,65 s spowolnienia";else if((synergy&256)!=0)perkEvolution[i].text="KRWAWA KONTRA\nIdealny unik +6 PŻ";else if((synergy&512)!=0)perkEvolution[i].text="ZGRANIE ECHA\nDzwon odnawia ALT";}
                rect.localScale=Vector3.one;
            }
            safeRoot.gameObject.SetActive(false);overlay.SetActive(true);menuCard.SetActive(false);
            trainingCard.SetActive(false);shopCard.SetActive(false);detailCard.SetActive(false);perkCard.SetActive(true);ReflowMenu();
        }
        public void ScreenState(string text,string action,bool display)
        {
            bool death=display&&game.AtRest&&!game.MainMenu&&game.Expedition.Phase!=ExpeditionPhase.Complete&&(game.Campaign==null||game.Campaign.Phase!=CampaignPhase.Complete);
            deathWash.gameObject.SetActive(death&&!game.Player.ReduceMotion);
            if(deathWash.gameObject.activeSelf){deathUntil=Time.unscaledTime+.55f;deathWash.color=new Color(.35f,.012f,.06f,.38f);}
            if(!display)PactMode=false;safeRoot.gameObject.SetActive(!display);overlay.SetActive(display);UpdateMenuLayout();if(display){RefreshAccount();trainingCard.SetActive(false);shopCard.SetActive(false);rankingCard.SetActive(false);statsCard.SetActive(false);codexCard.SetActive(false);heroCard.SetActive(false);progressionCard.SetActive(false);progressionReturn=false;menuCard.SetActive(true);detailCard.SetActive(false);perkCard.SetActive(false);reason.text=text;actionLabel.text=action;if(game.MainMenu&&(game.SelectedMode!=0||game.SelectedDifficulty!=0))RefreshRunOptions(true);}
        }
    }
}
