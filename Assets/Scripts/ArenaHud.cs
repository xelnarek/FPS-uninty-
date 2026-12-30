using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace EmberArena
{
    public sealed class ArenaHud:MonoBehaviour
    {
        GameLoopManager game;RetroAssets assets;Canvas canvas;CanvasScaler scaler;RectTransform safeRoot,menuRoot;Rect lastSafe;Vector2Int lastScreen;GameObject touch,overlay,menuCard,detailCard,perkCard;Text reason,actionLabel,progressLabel,detailTitle,detailBody,qualityText,volumeText,relicText,bossText,sensitivityText,motionText,recordLabel,fovText,invertText,layoutText,opacityText,ambientText,paletteText,combatScore,edgeWarning,modeLabel,threatLabel;Image bossRail,bossFill,focusRail,focusFill,homingButton;Text homingLabel;PointerEventData smokeHomingPointer;GameObject smokeHomingTarget;Image[] reticle=new Image[4];readonly Image[] criticalMarker=new Image[4];Text criticalCaption;float hitPulse,gemPulse,criticalUntil,nextCriticalCue,deathUntil; Image deathWash;Image gemFeedback;Image progressFill;int lastLevel=-1,lastGems=-1,lastCharges=-1;
        readonly Sprite[] glyphs=new Sprite[11];readonly Image[] clock=new Image[8],best=new Image[8];
        readonly System.Collections.Generic.List<RectTransform> touchButtons=new System.Collections.Generic.List<RectTransform>();readonly System.Collections.Generic.List<Vector2> touchAnchors=new System.Collections.Generic.List<Vector2>();readonly System.Collections.Generic.List<Vector2> touchSizes=new System.Collections.Generic.List<Vector2>();RectTransform moveZone,lookZone;CanvasGroup touchGroup;int lastCombo=-1,lastKills=-1,lastEdge=-1,lastMode=-1,lastWave=-1,lastEliteCount=-1;float threatAt;
        int shown=-1,shownBest=-1,lastRelic=-1,lastBoss=-1,menuBest=-1;string lastBossTitle;Color copper=new Color(.94f,.38f,.105f);Color ivory=new Color(.97f,.88f,.72f);
        static readonly Color Ink=new Color(.025f,.023f,.061f,.96f),Slate=new Color(.118f,.122f,.205f),
            Gold=new Color(1,.65f,.24f),Ice=new Color(.38f,.94f,.87f);
        readonly Text[] perkNames=new Text[RelicRules.Count],perkEffects=new Text[RelicRules.Count],perkEvolution=new Text[RelicRules.Count],training=new Text[EmberProfile.Skills];
        readonly Button[] perkChoices=new Button[RelicRules.Count],trainingButtons=new Button[EmberProfile.Skills];
        readonly string[] talents={"ŻAR","LEKKI KROK","PRZYCIĄGANIE","REFLEKS","ŻNIWA"};
        readonly string[] perks={"WĘDROWIEC","REZONANS","SKUPIENIE","SZYBKOSTRZAŁ","KONDENSATOR","TARCZA OTCHŁANI","DANINA","POGŁOS","ODWET","FALOCHRON","SÓL GŁĘBIN"};
        readonly string[] effectsText={"+10% szybkości","+2 m zasięgu magnesu","−12% rozrzutu","+15% tempa ataku","Zabójstwo z namierzaniem\nzwraca ładunek","Zatrzymaj jeden cios\naż do końca próby","Co 3. zabójstwo w serii\n+6 PŻ za rangę","Co 3. salwa lub czar\n+6 ostrzy","Idealny unik kasuje kule\nw promieniu 10 m","Unik w barierę kasuje\npociski w zasięgu 10 m","Trafienie w słaby punkt\nspowalnia zwykłe cele"};
        Text account,skillLink,bankLabel,records,runXp,stepState,dashButton,phaseLabel;
        Image expFill,dashFill,comboBar,arrow,crest,healthFill,damageVignette,healthPanel,eventCard,eventFill; Text healthText,eventText,perkTitle; int eventKey=-1; Texture2D damageTexture; Sprite damageSprite; int lastHp=-1;
        GameObject trainingCard,shopCard,rankingCard,statsCard,codexCard,heroCard;Text heroName,heroDetail,heroStatus,heroAction;int heroPage;Text codexSummary,codexPageText,codexTitleButton;int codexTab,codexPage;readonly Text[] codexName=new Text[5],codexDetail=new Text[5],codexStatus=new Text[5];readonly GameObject[] codexRows=new GameObject[5];Text modeSelect,difficultySelect,rankingBody,rankingHint,statsDary,statsRun,fpsLabel,fpsText;
        Text ultimateStatus,ultimateCaption,heroPowerDetail;Image ultimateButton;int lastPowerKey=-1;bool fpsEnabled;float fpsWindow;int fpsFrames,measuredFps; Text aimText,guardText,shopBalance,stageText,assistLabel,prologueButton,darknessText; readonly Text[] shopRows=new Text[EmberProfile.ShopItems],shopPrices=new Text[EmberProfile.ShopItems]; readonly Button[] shopBuy=new Button[EmberProfile.ShopItems]; int lastStageKey=-1;float stageUntil;
        Text[][] settingsPages;
        readonly Text[] settingsTabs=new Text[4];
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
        static readonly string[] bellKeys={"PROLOG","ZNAJDŹ OKO","WEŹ TARCZĘ","WEŹ OSTRZA","OBIE DROGI"};
        Text capSetting,introSetting,sanitySetting,sanityText,hdrSetting,nativeSetting,arenaStyleSetting;Image sanityPanel,sanityFill;int lastSanityKey=-1;
        int optionPage,frameCap;
        Text sigilPage,redraw,heroShortcut,pactSwitch,perkSubtitle;
        readonly Text[] pactButtons=new Text[3];
        public bool PactMode{get;private set;}
        bool sigils;
        float riskUntil;
        readonly string[] runeNames={"PROROK","ISKROWNIK","KRWAWNIK"};
        readonly string[] runeHints={"Dwa przelosowania darów zamiast jednego.","Po klejnocie: 1,65 s na salwę z +4 ostrzami.","Klejnot pod presją przywraca 4 PŻ."};
        public void RiskPickup(){riskUntil=game.GameTime+.8f;}
        bool confirmRefund;
        Text refund;
        int previousXp=-1,previousDash=-1;
        bool previousDashTouch;
        string previousPhase;
        Sprite plate,deckFrame,menuButtonFace;
        Text stateKicker,menuFooter,modeHeading,difficultyHeading;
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
            deckFrame=MakeDeckFrame();menuButtonFace=MakeMenuFace();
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
            damageVignette.sprite=damageSprite;damageVignette.raycastTarget=false;
            fpsEnabled=!game.SmokeMode&&PlayerPrefs.GetInt("emberarena.showfps",0)!=0;fpsLabel=Label(safeRoot,"",11,Ice,new Vector2(0,0),new Vector2(248,19));fpsLabel.rectTransform.anchorMin=fpsLabel.rectTransform.anchorMax=new Vector2(.5f,0);fpsLabel.rectTransform.anchoredPosition=new Vector2(0,14);fpsLabel.raycastTarget=false;fpsLabel.gameObject.SetActive(fpsEnabled);
            var hpPanel=healthPanel=Panel(safeRoot,"Vitality",new Vector2(1,1),new Vector2(1,1),new Vector2(-113,-28),new Vector2(195,38),new Color(.025f,.012f,.02f,.9f));
            hpPanel.raycastTarget=false;hpPanel.sprite=plate;
            healthText=Label(hpPanel.transform,"PŻ 100 / 100",14,ivory,new Vector2(0,6),new Vector2(184,20));healthText.raycastTarget=false;
            var hpRail=Panel(hpPanel.transform,"Vitality track",Mid,Mid,new Vector2(0,-11),new Vector2(174,6),new Color(.17f,.08f,.1f));hpRail.raycastTarget=false;
            healthFill=Panel(hpRail.transform,"Vitality fill",Vector2.zero,new Vector2(0,1),Vector2.zero,Vector2.zero,Gold);
            healthFill.rectTransform.pivot=new Vector2(0,.5f);healthFill.raycastTarget=false;
            sanityPanel=Panel(safeRoot,"Sanity",new Vector2(1,1),new Vector2(1,1),new Vector2(-113,-SanityHudLayout.SanityY(false)),new Vector2(195,SanityHudLayout.SanityHeight),new Color(.045f,.025f,.075f,.9f));
            sanityPanel.raycastTarget=false;sanityPanel.sprite=plate;
            sanityText=Label(sanityPanel.transform,"POCZYTALNOŚĆ 100%",11,Ice,new Vector2(0,3),new Vector2(188,26));sanityText.raycastTarget=false;
            var sanityRail=Panel(sanityPanel.transform,"Sanity track",Mid,Mid,new Vector2(0,-14),new Vector2(174,4),Slate);sanityRail.raycastTarget=false;
            sanityFill=Panel(sanityRail.transform,"Sanity fill",Vector2.zero,new Vector2(0,1),Vector2.zero,Vector2.zero,Ice);
            sanityFill.rectTransform.pivot=new Vector2(0,.5f);sanityFill.raycastTarget=false;
            var timer=Panel(safeRoot,"Clock",new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-29),new Vector2(282,48),new Color(0,0,0,.62f));timer.raycastTarget=false;
            timer.sprite=plate;
            // Keep the millisecond clock on its own canvas so each digit swap
            // doesn't invalidate the geometry of the entire control layer.
            timer.gameObject.AddComponent<Canvas>();
            Digits(timer.transform,clock,new Vector2(2,0),35,12);
            var high=Panel(safeRoot,"Best",new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-75),new Vector2(208,27),new Color(0,0,0,.56f));high.raycastTarget=false;
            Label(high.transform,"PŻ BEST",10,ivory,new Vector2(-72,0),new Vector2(60,25));
            Digits(high.transform,best,new Vector2(28,0),18,9);
            for(int i=0;i<4;i++){reticle[i]=Panel(safeRoot,"Aim ray "+i,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,i<2?new Vector2(6,2):new Vector2(2,6),ivory);reticle[i].raycastTarget=false;}
            Panel(safeRoot,"Aim dot",new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(2,2),ivory).raycastTarget=false;
            var bottom=new Vector2(.5f,0);
            verseCard=Panel(safeRoot,"Głosy zza przypływu",bottom,bottom,new Vector2(0,120),new Vector2(326,80),new Color(.013f,.009f,.028f,.88f));
            verseCard.sprite=plate;verseCard.raycastTarget=false;
            verseName=Label(verseCard.transform,"",11,Gold,new Vector2(0,29),new Vector2(310,16));
            verse=Label(verseCard.transform,"",14,ivory,new Vector2(0,-9),new Vector2(312,56));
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
            var progress=Panel(safeRoot,"Power progression",new Vector2(0,1),new Vector2(0,1),new Vector2(114,-47),new Vector2(204,70),new Color(.025f,.012f,.02f,.82f));progress.raycastTarget=false;
            progressLabel=Label(progress.transform,"",15,ivory,new Vector2(0,10),new Vector2(198,45));
            var rail=Panel(progress.transform,"Power track",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-23),new Vector2(180,5),new Color(.18f,.12f,.10f));rail.raycastTarget=false;
            progressFill=Panel(rail.transform,"Power fill",new Vector2(0,0),new Vector2(0,1),Vector2.zero,Vector2.zero,new Color(1,.48f,.10f));progressFill.rectTransform.pivot=new Vector2(0,.5f);progressFill.raycastTarget=false;
            var relicStatus=Panel(safeRoot,"Relic status",new Vector2(0,1),new Vector2(0,1),new Vector2(114,-111),new Vector2(204,49),new Color(.025f,.012f,.02f,.75f));relicStatus.raycastTarget=false;
            relicText=Label(relicStatus.transform,"",13,new Color(.63f,.91f,.81f),Vector2.zero,new Vector2(198,45));
            bossRail=Panel(safeRoot,"Boss bar",new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-120),new Vector2(248,7),new Color(.09f,.04f,.14f));bossRail.raycastTarget=false;
            bossFill=Panel(bossRail.transform,"Veil health",new Vector2(0,0),new Vector2(0,1),Vector2.zero,Vector2.zero,new Color(.65f,.2f,.98f));bossFill.rectTransform.pivot=new Vector2(0,.5f);bossFill.raycastTarget=false;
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
            var stagePanel=Panel(safeRoot,"Run objective",new Vector2(0,1),new Vector2(0,1),new Vector2(114,-221),new Vector2(204,49),new Color(.025f,.012f,.02f,.82f));
            stagePanel.sprite=plate;stagePanel.raycastTarget=false;
            stageText=Label(stagePanel.transform,"",13,Ice,Vector2.zero,new Vector2(196,45));stageText.raycastTarget=false;
            var powerPanel=Panel(safeRoot,"Ultimate meter",new Vector2(0,1),new Vector2(0,1),new Vector2(114,-276),new Vector2(204,45),new Color(.025f,.012f,.02f,.82f));powerPanel.raycastTarget=false;powerPanel.sprite=plate;
            ultimateStatus=Label(powerPanel.transform,"",12,Ice,Vector2.zero,new Vector2(194,43));powerPanel.gameObject.SetActive(false);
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
            ButtonZone(touch.transform,"ATAK",new Vector2(.91f,.24f),new Vector2(108,96),MobileHoldTrigger.Kind.Fire,player);
            ButtonZone(touch.transform,"MOC",new Vector2(.78f,.15f),new Vector2(110,66),MobileHoldTrigger.Kind.Homing,player);
            ButtonZone(touch.transform,"SKOK",new Vector2(.65f,.14f),new Vector2(92,64),MobileHoldTrigger.Kind.Jump,player);
            ButtonZone(touch.transform,"ZMIANA",new Vector2(.58f,.34f),new Vector2(96,49),MobileHoldTrigger.Kind.Mode,player);
            ButtonZone(touch.transform,"UNIK",new Vector2(.838f,.478f),new Vector2(100,58),MobileHoldTrigger.Kind.Dash,player);
            ButtonZone(touch.transform,"II",new Vector2(.94f,.91f),new Vector2(76,50),MobileHoldTrigger.Kind.Pause,player);
            ButtonZone(touch.transform,"ULT",new Vector2(.59f,.53f),new Vector2(102,58),MobileHoldTrigger.Kind.Ultimate,player);
            ApplyTouchLayout();SetTouch(player.TouchMode);
            var safeMenu=new GameObject("Safe menus",typeof(RectTransform));safeMenu.transform.SetParent(transform,false);menuRoot=safeMenu.GetComponent<RectTransform>();SetSafeRoot(menuRoot,Screen.safeArea,new Vector2Int(Screen.width,Screen.height));
            overlay=new GameObject("State screen",typeof(RectTransform),typeof(Image));
            overlay.transform.SetParent(menuRoot,false);RetroRenderer.Stretch(overlay.GetComponent<RectTransform>());
            overlay.GetComponent<Image>().color=new Color(.012f,.008f,.026f,.27f);
            deathWash=Panel(overlay.transform,"Death transition",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,Color.clear);
            deathWash.raycastTarget=false;deathWash.gameObject.SetActive(false);
            // The deck stays compact enough for a phone, docks beside the 3D
            // arena on wide displays, and keeps the CTA above all navigation.
            var menu=Panel(overlay.transform,"Ember Deck",Mid,Mid,Vector2.zero,new Vector2(MenuDeckLayout.Width,MenuDeckLayout.Height),Color.white);
            menuCard=menu.gameObject;DressDeck(menu);
            var header=Panel(menu.transform,"Obsidian header",Mid,Mid,new Vector2(0,181),new Vector2(506,102),new Color(.12f,.064f,.13f,.64f));header.raycastTarget=false;
            stateKicker=DeckText(menu.transform,"BRAMA OTCHŁANI   /   KATEDRA I",12,Gold,new Vector2(36,219),new Vector2(400,18),true);
            crest=Panel(menu.transform,"Pieczęć",Mid,Mid,new Vector2(-200,178),new Vector2(72,72),Gold);
            crest.sprite=MakeSeal();crest.raycastTarget=false;
            var title=DeckText(menu.transform,"EMBER ABYSS",42,ivory,new Vector2(35,185),new Vector2(398,49),true);
            title.fontStyle=FontStyle.Bold;
            recordLabel=DeckText(menu.transform,"",12,Gold,new Vector2(35,149),new Vector2(398,23),true);
            Line(menu.transform,135,480,new Color(.71f,.42f,.19f,.8f));
            reason=DeckText(menu.transform,"Puść spust, by zebrać klejnoty.\nPo śmierci wydaj PD na runy, klasy i sygnety.",15,ivory,new Vector2(0,104),new Vector2(482,55));
            account=DeckText(menu.transform,"",16,Ice,new Vector2(0,63),new Vector2(482,24),true);
            var xpRail=Panel(menu.transform,"Wspomnienia",Mid,Mid,new Vector2(0,47),new Vector2(MenuDeckLayout.XpWidth,5),Slate);xpRail.raycastTarget=false;
            expFill=Panel(xpRail.transform,"Postęp postaci",new Vector2(0,.5f),new Vector2(0,.5f),Vector2.zero,Vector2.zero,Ice);
            expFill.rectTransform.pivot=new Vector2(0,.5f);expFill.raycastTarget=false;
            actionLabel=DeckButton(menu.transform,"WEJDŹ DO OTCHŁANI",new Vector2(0,MenuDeckLayout.ActionY),new Vector2(480,54),Gold,Ink,game.BeginOrRestart,23);
            // The two selectors are adjacent to the CTA, not hidden below tools.
            modeHeading=DeckText(menu.transform,"TRYB  /  DOTKNIJ, BY ZMIENIĆ",11,Ice,new Vector2(-122,-27),new Vector2(236,15),true);
            difficultyHeading=DeckText(menu.transform,"TRUDNOŚĆ",11,Gold,new Vector2(122,-27),new Vector2(236,15),true);
            modeSelect=DeckButton(menu.transform,"TRYB",new Vector2(-122,MenuDeckLayout.ModeY),new Vector2(236,40),Slate,Ice,()=>{if(game.SetRunOptions((game.SelectedMode+1)%3,game.SelectedDifficulty))RefreshRunOptions(true);},17);
            difficultySelect=DeckButton(menu.transform,"TRUDNOŚĆ",new Vector2(122,MenuDeckLayout.ModeY),new Vector2(236,40),Slate,Gold,()=>{if(game.SetRunOptions(game.SelectedMode,(game.SelectedDifficulty+1)%3))RefreshRunOptions(true);},17);
            DeckText(menu.transform,"PRZEJŚCIA  /  ROZWÓJ I WIEDZA",11,new Color(.74f,.72f,.81f),new Vector2(0,-83),new Vector2(482,12),true);
            skillLink=DeckButton(menu.transform,"KUŹNIA",new Vector2(-82,MenuDeckLayout.DestinationY),new Vector2(316,40),new Color(.08f,.23f,.25f),Ice,()=>{if(game.AtRest)OpenWorkshop();else game.Retire();},17);
            heroShortcut=DeckButton(menu.transform,"KLASY",new Vector2(162,MenuDeckLayout.DestinationY),new Vector2(156,40),Slate,Gold,OpenHeroes,17);
            DeckButton(menu.transform,"JAK GRAĆ",new Vector2(-162,MenuDeckLayout.UtilityY),new Vector2(156,44),Slate,ivory,()=>ShowDetails(1),16);
            prologueButton=DeckButton(menu.transform,"PROLOG",new Vector2(0,MenuDeckLayout.UtilityY),new Vector2(156,44),Slate,Gold,()=>{if(game.Paused)OpenRunStats();else if(game.MainMenu)game.ReplayPrologue();else OpenRanking();},16);
            DeckButton(menu.transform,"OPCJE",new Vector2(162,MenuDeckLayout.UtilityY),new Vector2(156,44),Slate,ivory,()=>ShowDetails(2),16);
            Line(menu.transform,-192,480,new Color(.71f,.42f,.19f,.5f));
            menuFooter=DeckText(menu.transform,"PRZETRWAJ  •  ZDOBYWAJ DARY  •  WRÓĆ SILNIEJSZY",11,new Color(.74f,.72f,.81f),new Vector2(0,-213),new Vector2(482,25),true);
            BuildTraining();BuildWorkshop();BuildRanking();BuildRunStats();BuildCodex();BuildHeroes();
            foreach(var card in new[]{trainingCard,shopCard,rankingCard,statsCard,codexCard,heroCard})DressDeck(card.GetComponent<Image>());
            RefreshAccount();
            detailCard=Panel(overlay.transform,"Detail deck",new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(680,490),Color.white).gameObject;
            DressDeck(detailCard.GetComponent<Image>());
            detailTitle=Label(detailCard.transform,"ARSENAŁ",29,copper,new Vector2(0,196),new Vector2(650,48));detailTitle.fontStyle=FontStyle.Bold;
            detailBody=Label(detailCard.transform,"",17,ivory,new Vector2(0,18),new Vector2(610,225));
            MenuButton(detailCard.transform,"WRÓĆ",new Vector2(0,-223),new Vector2(230,43),new Color(.16f,.12f,.18f),ivory,()=>{detailCard.SetActive(false);menuCard.SetActive(true);});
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
            perkSubtitle=Label(perkCard.transform,"Dobieraj dary parami. Ewolucje działają do końca próby.",15,Ice,new Vector2(0,120),new Vector2(740,30));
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
                Color32 c=edge==0||cut==9?new Color32(9,8,16,255):edge==1||cut==10?new Color32(153,89,44,255):edge==2||cut==11?new Color32(74,38,27,255):edge==3?new Color32(31,22,32,255):edge==5?new Color32(91,52,36,255):new Color32(18,16,27,246);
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
            bool settings=page==2;
            SetPage(settings?optionPage:-1);
            guideRoot.SetActive(!settings);
            detailBody.gameObject.SetActive(settings);
            if(settings){
                detailTitle.text="USTAWIENIA";
                detailBody.rectTransform.anchoredPosition=new Vector2(0,-153);
                detailBody.rectTransform.sizeDelta=new Vector2(610,55);
                RefreshSettings();
            }else ShowGuide(game.Paused?game.RunMode:game.SelectedMode);
        }
        GameObject guideRoot;
        Text guideTitle,guideBody,guideHint;
        readonly Text[] guideTabs=new Text[4];
        int guideIndex;
        static readonly string[] guideNames={"Przetrwanie","Rytuał Strażników","Szept dnia","Trudność","Na telefonie","Na komputerze","Arsenał i ewolucje","Dzwon pod katedrą","Po śmierci"};
        static readonly string[] guideCopy={
            "Przeżyj 30 sekund, potem pokonaj pierwszego i drugiego bossa. Wytrzymaj do 150. sekundy, by wejść w etap bez końca.\n\nKrąż po arenie. Strzelaj do najbliższych czaszek i puszczaj spust między seriami, by przyciągać klejnoty.",
            "Pokonaj czterech bossów, żeby dojść do piątego etapu. Każde zwycięstwo skraca przerwę przed kolejnym starciem.\n\nNajpierw zrób sobie miejsce na unik. Gdy pojawi się boss, poruszaj się w bok i zachowaj moc na jego atak.",
            "Każdy dzień ma swój układ fal i ofert darów. Gra wybiera go według daty UTC. Zasady etapów są takie jak w Przetrwaniu.\n\nPowtórz próbę tą samą postacią na tej samej trudności. Zmień pierwszy dar i porównaj wyniki w rankingu.",
            "Normalny — podstawowe tempo i obrażenia kontaktowe.\nGroza — wrogowie są o 8% szybsi, a kontakt boli o 25% mocniej.\nKoszmar — tempo rośnie o 17%, obrażenia przy kontakcie o 50%.",
            "Przeciągnij kciukiem po polu RUCH. Drugim obracaj kamerę po wolnej części ekranu. Przytrzymaj ATAK, by strzelać.\n\nMOC wystrzeliwuje pociski naprowadzane. ZMIANA przełącza broń. Użyj UNIKU tuż przed trafieniem. ULT działa po naładowaniu.",
            "WASD — ruch     •     Mysz — celowanie     •     Spacja — skok\nLewy przycisk — strzał     •     Prawy lub E — naprowadzanie\nF lub lewy Ctrl — unik     •     U — moc bohatera\nQ lub 1–5 — wybór broni     •     Esc — pauza",
            "Dobieraj dary, by ulepszać odblokowane formy broni.\n\nSztylety — Skupienie II i Szybkostrzał (+20% mocy)\nLanca II — Skupienie i Sól Głębin (dwa promienie)\nSierp III — Wędrowiec i Danina (9 ostrzy)\nGwiazda III — Pogłos i Szybkostrzał (6 promieni)\nOko IV — Odwet i Rezonans II (wybuch w promieniu 3,2 m)",
            "Po 12 sekundach wypatruj fioletowego oka. Masz 14 sekund, by w nie wbiec, a potem 10 na wybór jednej pieczęci.\n\nTarcza leczy i daje osłonę. Ostrza szukają celów przez 8 sekund. Obie drogi dają 20 PD. Możesz ominąć oko bez kary.",
            "Po śmierci zdobyte PD rozwijają postać. Wydaj punkty na talenty, a walutę w Kuźni na ulepszenia. Dary z próby wygasają.\n\nPrzed reinstalacją otwórz Opcje → Profil → Kopiuj kod. Zapisz go poza grą. Po instalacji wybierz Wklej kod i sprawdź podgląd."
        };
        static readonly string[] guideTips={
            "Na początek wybierz Przetrwanie i poziom Normalny.",
            "Za każdy awans etapu odzyskasz do 20 PŻ.",
            "Układ zmienia się o północy czasu UTC. Gra działa offline.",
            "Tryb i trudność zmienisz w menu przed rozpoczęciem próby.",
            "W Opcje → Sterowanie znajdziesz asystę i układ dla lewej ręki.",
            "Krótki nacisk spustu pozwala oddać salwę.",
            "Po dwóch darach możesz zamiast kolejnego wybrać pakt.",
            "W Kuźni otwórz Kodeks i zajrzyj do Kroniki.",
            "Opcja Poprzedni profil pozwala cofnąć ostatni import."
        };
        void BuildGuide(){
            guideRoot=new GameObject("Field guide",typeof(RectTransform));
            guideRoot.transform.SetParent(detailCard.transform,false);
            RetroRenderer.Stretch((RectTransform)guideRoot.transform);
            var labels=new[]{"TRYBY","STEROWANIE","ARSENAŁ","ROZWÓJ"};
            for(int i=0;i<4;i++){
                int tab=i;
                guideTabs[i]=MenuButton(guideRoot.transform,labels[i],new Vector2((i-1.5f)*154,141),new Vector2(150,44),Slate,Ice,
                    ()=>ShowGuide(tab==0?(game.Paused?game.RunMode:game.SelectedMode):tab==1?(game.Player.TouchMode?4:5):tab==2?6:8));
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
        void ShowGuide(int index){
            int n=guideNames.Length;
            guideIndex=(index+n)%n;
            int tab=guideIndex<4?0:guideIndex<6?1:guideIndex<8?2:3;
            for(int i=0;i<guideTabs.Length;i++){
                guideTabs[i].transform.parent.GetComponent<Image>().color=i==tab?Gold:Slate;
                guideTabs[i].color=i==tab?Ink:Ice;
            }
            detailTitle.text="JAK GRAĆ     /     "+(guideIndex+1)+" z "+n;
            guideTitle.text=guideNames[guideIndex];
            guideBody.text=guideCopy[guideIndex];guideHint.text=guideTips[guideIndex];
        }
        public bool VerifyGuide(){
            if(!game.SmokeMode||!guideRoot.activeInHierarchy||guideIndex!=game.SelectedMode)return false;
            for(int i=0;i<guideNames.Length;i++){
                ShowGuide(i);
                if(guideBody.preferredHeight>guideBody.rectTransform.rect.height+1||guideHint.preferredHeight>guideHint.rectTransform.rect.height+1)return false;
            }
            ShowGuide(guideNames.Length);
            return guideIndex==0&&VerifySmokeMenuBounds();
        }
        void BuildOptions(){
            frameCap=HdrQualityRules.CapChoice(PlayerPrefs.GetInt("emberarena.cap",0));
            ApplyCap();
            capSetting=MenuButton(detailCard.transform,"",Mid,new Vector2(288,44),Slate,Ice,()=>{
                frameCap=HdrQualityRules.NextCap(frameCap);ApplyCap();StoreOption("emberarena.cap",frameCap);RefreshSettings();
            });
            hdrSetting=MenuButton(detailCard.transform,"",Mid,new Vector2(288,44),Slate,Ice,()=>{game.Renderer.SetHdr(!game.Renderer.HdrRequested);RefreshSettings();});
            nativeSetting=MenuButton(detailCard.transform,"",Mid,new Vector2(288,44),Slate,Ice,()=>{game.Renderer.SetNativeResolution(!game.Renderer.NativeResolution);RefreshSettings();});
            arenaStyleSetting=MenuButton(detailCard.transform,"",Mid,new Vector2(288,44),Slate,Ice,()=>{game.Presentation.SetMode(1-game.Presentation.Mode);RefreshSettings();});
            introSetting=MenuButton(detailCard.transform,"",Mid,new Vector2(288,44),Slate,Gold,()=>{
                StoreOption(EmberPrologue.PlayKey,(EmberPrologue.PlayMode+1)%3);RefreshSettings();
            });
            bellVoice=MenuButton(detailCard.transform,"",Mid,new Vector2(288,44),Slate,Ice,()=>{
                game.Bell.SetVoice(!game.Bell.VoiceOn);RefreshSettings();
            });
            BuildTransfer();
            string[] names={"OBRAZ","STEROWANIE","DŹWIĘK I INTRO","PROFIL"};
            for(int i=0;i<names.Length;i++){
                int tab=i;
                settingsTabs[i]=MenuButton(detailCard.transform,names[i],new Vector2((i-1.5f)*154,139),new Vector2(150,46),Slate,Ice,()=>SetPage(tab));
                settingsTabs[i].fontSize=15;
            }
            settingsPages=new[]{
                new[]{qualityText,darknessText,hdrSetting,nativeSetting,capSetting,fpsText,motionText,paletteText,sanitySetting,arenaStyleSetting},
                new[]{sensitivityText,fovText,invertText,aimText,layoutText,opacityText,guardText},
                new[]{volumeText,ambientText,introSetting,bellVoice},new Text[0]
            };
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
        void ApplyCap(){
            if(game.SmokeMode)return;
            QualitySettings.vSyncCount=0;Application.targetFrameRate=HdrQualityRules.CapTarget(frameCap,Application.isMobilePlatform,RefreshRate());
        }
        void SetPage(int page){
            if(page>=0)optionPage=page;
            pendingEcho=null;
            TransferPage(page==3);
            for(int i=0;i<settingsPages.Length;i++){
                var title=settingsTabs[i];
                title.transform.parent.gameObject.SetActive(page>=0);
                title.transform.parent.GetComponent<Image>().color=i==page?Gold:Slate;
                title.color=i==page?Ink:Ice;
                for(int j=0;j<settingsPages[i].Length;j++){
                    var t=settingsPages[i][j];var r=(RectTransform)t.transform.parent;
                    r.gameObject.SetActive(i==page);if(i!=page)continue;
                    bool single=j==settingsPages[i].Length-1&&j%2==0;
                    r.anchoredPosition=new Vector2(single?0:j%2==0?-154:154,(page==0?78:73)-j/2*(page==0?44:55));
                    r.sizeDelta=new Vector2(single?606:298,page==0?39:48);
                    t.fontSize=15;t.rectTransform.sizeDelta=r.sizeDelta-new Vector2(10,4);
                }
            }
            if(page==3)detailBody.text="Kod przenosi rozwój, zakupy i rekordy. Ustawienia zostają na urządzeniu.";
            else if(page>=0)detailBody.text=page==0?"HDR renderowania • natywna rozdzielczość wyłącza autoskalowanie.":page==1?
                "Przesuń palcem po wolnym polu, aby obrócić kamerę.":"Prolog można też uruchomić ręcznie z menu głównego.";
        }
        void RefreshSettings(){
            sanitySetting.text="POWIDOKI / SZEPTY  /  "+(game.Renderer.SanityEffects?"WŁ.":"WYŁ.");
            capSetting.text=frameCap==0?(Application.isMobilePlatform?"FPS / MAX "+HdrQualityRules.CapTarget(0,true,RefreshRate()):"FPS / BEZ LIMITU"):"LIMIT / "+HdrQualityRules.CapTarget(frameCap,Application.isMobilePlatform,RefreshRate())+" FPS";
            var renderer=game.Renderer;
            hdrSetting.text="HDR / "+(renderer.HdrActive?"WŁ. FP16":!renderer.HdrRequested?"WYŁ.":!renderer.HdrSupported?"SDR / BRAK WSPARCIA":"SDR / NISKA JAKOŚĆ");
            nativeSetting.text="ROZDZIELCZOŚĆ / "+(renderer.NativeResolution?"NATYWNA":"AUTO");
            arenaStyleSetting.text="ARENA / "+game.Presentation.Name;
            bellVoice.text="GŁOSY KATEDRY / "+(game.Bell.VoiceOn?"WŁ.":"NAPISY");
            introSetting.text="PROLOG   /   "+new[]{"PIERWSZA GRA","ZAWSZE","TYLKO RĘCZNIE"}[EmberPrologue.PlayMode];
            fpsText.text="LICZNIK FPS / "+(fpsEnabled?"WŁ.":"WYŁ.");darknessText.text="MGŁA / "+new[]{"WYŁ.","OTCHŁAŃ","GŁĘBIA"}[game.Renderer.Darkness];qualityText.text="GRAFIKA / "+game.Renderer.QualityName+" / "+game.Renderer.Width+"×"+game.Renderer.Height;volumeText.text="EFEKTY / "+Mathf.RoundToInt(game.Audio.SfxVolume*100)+"%";sensitivityText.text="CZUŁOŚĆ  /  "+Mathf.RoundToInt(game.Player.LookSensitivity*100)+"%";motionText.text="WSTRZĄSY  /  "+(game.Player.ReduceMotion?"OGRANICZONE":"PEŁNE");fovText.text="POLE WIDZENIA / "+Mathf.RoundToInt(game.Player.FieldOfView)+"°";invertText.text="ODWRÓĆ Y / "+(game.Player.InvertY?"TAK":"NIE");layoutText.text="DOTYK / "+new[]{"STANDARD","LEWA RĘKA","MAŁY","SZEROKI"}[game.Player.TouchLayout];opacityText.text="PRZEZROCZ. / "+Mathf.RoundToInt(game.Player.TouchOpacity*100)+"%";ambientText.text="TŁO / "+Mathf.RoundToInt(game.Audio.AmbientVolume*100)+"%";paletteText.text="SKÓRKA / "+game.Player.PaletteName+" ("+game.Player.NextPaletteHint+")";aimText.text="ASYSTA / "+new[]{"WYŁ.","LEKKA","NORMALNA","MOCNA"}[game.Player.AssistLevel];guardText.text="ZNAK BARIERY / "+(game.Player.GuardVisible?"WŁ.":"WYŁ.");}
        void ChangeQuality(){int q=(game.Renderer.Quality+1)%3;game.Renderer.SetQuality(q);StoreOption("emberarena.render",q);RefreshSettings();}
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
            lookZone.anchorMin=new Vector2(left?0:.47f,0);lookZone.anchorMax=new Vector2(left?.53f:1,.68f);
            foreach(var trigger in touch.GetComponentsInChildren<MobileHoldTrigger>(true))trigger.Release();
            for(int i=0;i<touchButtons.Count;i++){var r=touchButtons[i];var a=touchAnchors[i];a.x=ArenaControlRules.TouchX(a.x,layout);r.anchorMin=r.anchorMax=a;r.sizeDelta=touchSizes[i]*ArenaControlRules.ButtonScale(layout);r.anchoredPosition=Vector2.zero;}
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
            const int w=64;
            var tex=assets.Own(new Texture2D(w,w,TextureFormat.RGBA32,false));
            var pixels=new Color32[w*w];
            for(int y=0;y<w;y++)for(int x=0;x<w;x++){
                float u=(x-31.5f)/32,v=(y-31.5f)/32,a=Mathf.Abs(u),r=Mathf.Sqrt(u*u+v*v);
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
                    case 10:mark=Mathf.Abs(a*.9f+Mathf.Abs(v)*.65f-.46f)<.07f||r<.18f;break;
                    case 8:mark=Mathf.Abs(r-.64f)<.055f||Mathf.Abs(a+Mathf.Abs(v)-.46f)<.085f;break;
                    case 5:mark=Mathf.Abs(a-Mathf.Min(.57f,.74f+v*.86f))<.083f&&v<.48f||Mathf.Abs(v-.56f+.26f*a)<.09f&&a<.63f||r<.2f;break;
                    default:mark=Mathf.Abs(v-.7f+1.25f*a)<.21f||Mathf.Abs(v+.1f+1.25f*a)<.12f;break;
                }
                if(mark&&(k==6||r<.86f))pixels[x+y*w]=new Color32(255,255,255,255);
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return assets.Own(Sprite.Create(tex,new Rect(0,0,w,w),Mid));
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
            MenuButton(panel.transform,"WRÓĆ",new Vector2(145,-188),new Vector2(280,44),Gold,Ink,()=>{
                trainingCard.SetActive(false);menuCard.SetActive(true);RefreshAccount();
            }).fontSize=16;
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
                shopPrices[i]=MenuButton(row.transform,"",new Vector2(244,0),new Vector2(125,46),Gold,Ink,()=>{if(sigils?game.SelectSigil(index+1):game.BuyShop(index))RefreshWorkshop();});shopPrices[i].fontSize=15;shopBuy[i]=shopPrices[i].transform.parent.GetComponent<Button>();
            }
            sigilPage=MenuButton(panel.transform,"",new Vector2(-159,-143),new Vector2(308,40),Slate,Ice,()=>{sigils=!sigils;RefreshWorkshop();});
            sigilPage.fontSize=15;
            MenuButton(panel.transform,"KLASY BOHATERÓW",new Vector2(159,-143),new Vector2(308,40),Slate,Gold,OpenHeroes).fontSize=15;
            MenuButton(panel.transform,"KODEKS",new Vector2(81,-189),new Vector2(148,43),Slate,Ice,OpenCodex).fontSize=16;
            MenuButton(panel.transform,"RANKING",new Vector2(-81,-189),new Vector2(148,43),Slate,Gold,OpenRanking).fontSize=16;
            MenuButton(panel.transform,"TALENTY (PD)",new Vector2(-243,-189),new Vector2(148,43),Slate,Ice,OpenTraining).fontSize=16;
            MenuButton(panel.transform,"WRÓĆ",new Vector2(243,-189),new Vector2(148,43),Gold,Ink,()=>{shopCard.SetActive(false);menuCard.SetActive(true);RefreshAccount();}).fontSize=16;
            shopCard.SetActive(false);
        }
        void BuildHeroes(){
            var panel=Panel(overlay.transform,"Kult bohaterów",Mid,Mid,Vector2.zero,new Vector2(700,458),Ink);panel.sprite=plate;heroCard=panel.gameObject;
            Label(panel.transform,"KULT BOHATERÓW",29,Gold,new Vector2(0,185),new Vector2(650,50)).fontStyle=FontStyle.Bold;
            heroName=Label(panel.transform,"",30,Ice,new Vector2(0,117),new Vector2(520,54));
            heroDetail=Label(panel.transform,"",16,ivory,new Vector2(0,43),new Vector2(570,84));
            heroPowerDetail=Label(panel.transform,"",14,Ice,new Vector2(0,-18),new Vector2(600,38));
            heroStatus=Label(panel.transform,"",16,Gold,new Vector2(0,-64),new Vector2(620,42));
            MenuButton(panel.transform,"◀",new Vector2(-285,117),new Vector2(70,50),Slate,Ice,()=>{heroPage=(heroPage+HeroRules.Count-1)%HeroRules.Count;RefreshHeroes();});
            MenuButton(panel.transform,"▶",new Vector2(285,117),new Vector2(70,50),Slate,Ice,()=>{heroPage=(heroPage+1)%HeroRules.Count;RefreshHeroes();});
            heroAction=MenuButton(panel.transform,"",new Vector2(0,-120),new Vector2(430,48),Gold,Ink,()=>{if(game.Profile.HeroUnlocked(heroPage))game.EquipHero(heroPage);else if(game.BuyHero(heroPage))game.EquipHero(heroPage);RefreshHeroes();});
            MenuButton(panel.transform,"WRÓĆ DO KUŹNI",new Vector2(0,-189),new Vector2(300,43),Slate,Ice,OpenWorkshop);
            heroCard.SetActive(false);
        }
        void OpenHeroes(){if(!game.AtRest)return;heroPage=game.Profile.selectedHero;menuCard.SetActive(false);shopCard.SetActive(false);heroCard.SetActive(true);RefreshHeroes();ReflowMenu();}
        public bool VerifySmokeHeroPanel(int hero,bool buy){
            if(!game.SmokeMode||!game.AtRest||hero<0||hero>=HeroRules.Count)return false;
            OpenHeroes();heroPage=hero;RefreshHeroes();
            bool wasUnlocked=game.Profile.HeroUnlocked(hero);int credits=game.Profile.credits;
            var button=heroAction.transform.parent.GetComponent<Button>();
            if(!button.interactable||!heroCard.activeSelf||!VerifySmokeMenuBounds()||!heroName.text.Contains(HeroRules.Name(hero).ToUpperInvariant()))return false;
            button.onClick.Invoke();
            return game.Profile.selectedHero==hero&&game.Profile.HeroUnlocked(hero)&&game.Profile.credits==credits-(!wasUnlocked&&buy?HeroRules.Cost(hero):0)&&heroAction.text=="WYBRANO"&&!button.interactable;
        }
        void RefreshHeroes(){
            var p=game.Profile;bool unlocked=p.HeroUnlocked(heroPage),selected=p.selectedHero==heroPage;
            int achievement=HeroRules.RequiredAchievement(heroPage);bool earned=achievement<0||p.HasAchievement(achievement);
            heroName.text=HeroRules.Name(heroPage).ToUpperInvariant();heroDetail.text=HeroRules.Describe(heroPage);heroPowerDetail.text=(heroPage==0?"":"ULT • "+ClassPower.Name(heroPage)+"\n")+ClassPower.Describe(heroPage);
            heroStatus.text=(heroPage+1)+" / "+HeroRules.Count+"  •  "+p.credits+" PD"+(unlocked?"":earned?"":"\nWYMAGA: "+ArenaCodex.Achievement(achievement));
            heroAction.text=selected?"WYBRANO":unlocked?"WYBIERZ":"ODBLOKUJ / "+HeroRules.Cost(heroPage)+" PD";
            heroAction.transform.parent.GetComponent<Button>().interactable=!selected&&(unlocked||earned&&p.credits>=HeroRules.Cost(heroPage));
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
            a.AppendLine().AppendLine("RELIKTY CZASOWE");bool active=false;string[] names={"Zasłona","Przyspieszenie","Grawitacja"};for(int i=0;i<3;i++){float left=r.Remaining((RelicKind)i);if(left>0){active=true;a.Append(names[i]).Append(" / ").Append(Mathf.CeilToInt(left)).AppendLine(" s");}}if(!active)a.AppendLine("Brak aktywnych reliktów.");
            statsDary.text=a.ToString();statsRun.text="CZAS  "+game.GameTime.ToString("0.0")+" s\nETAP  "+game.Stages.Stage+"/5 / FALA "+game.WaveNumber+"\nRANGA  "+RunRanking.Rank(game.RankedScore)+" / "+game.RankedScore+" PKT\nPŻ  "+game.Vitality.Hp+" / "+game.Vitality.Capacity+"\nPOKONANI  "+game.Score.Kills+" / BOSSY "+game.Rewards.Bosses+"\nKLEJNOTY  "+game.Rules.Gems+" / MOC "+game.Rules.Level+"\nNAJLEPSZA SERIA  ×"+game.Score.PeakCombo+"\nDARY WYBRANE  "+r.Picks+"\nPD DO ZAPISU  "+game.Rewards.Preview(game.GameTime)+(r.Pact==PactKind.None?"":"\n"+PactRules.Name(r.Pact)+"\n"+PactRules.Terms(r.Pact));
            var d=game.Diagnostics;
            statsRun.text+="\nEWOLUCJA  "+Seconds(d.FirstEvolution)+"  /  ULT GOT. "+(game.RunHero==0?"—":Seconds(d.FirstReady))+"\nULT UŻYTE  "+(game.RunHero==0?"—":Seconds(d.FirstCast))+"\nPD 60/120/180 s  "+Points(d.PointsAt(0))+" / "+Points(d.PointsAt(1))+" / "+Points(d.PointsAt(2));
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
                codexName[i]=Label(row.transform,"",17,ivory,new Vector2(-86,12),new Vector2(470,25));codexName[i].alignment=TextAnchor.MiddleLeft;codexName[i].fontStyle=FontStyle.Bold;
                codexDetail[i]=Label(row.transform,"",13,new Color(.83f,.79f,.80f),new Vector2(-86,-10),new Vector2(470,25));codexDetail[i].alignment=TextAnchor.MiddleLeft;
                codexStatus[i]=Label(row.transform,"",15,Ice,new Vector2(255,0),new Vector2(165,43));codexStatus[i].fontStyle=FontStyle.Bold;
            }
            MenuButton(panel.transform,"‹",new Vector2(-270,-218),new Vector2(100,42),Slate,ivory,()=>ChangeCodexPage(-1)).fontSize=22;
            codexPageText=Label(panel.transform,"",15,Ice,new Vector2(-135,-218),new Vector2(130,36));
            MenuButton(panel.transform,"›",new Vector2(0,-218),new Vector2(100,42),Slate,ivory,()=>ChangeCodexPage(1)).fontSize=22;
            MenuButton(panel.transform,"WRÓĆ DO KUŹNI",new Vector2(205,-218),new Vector2(235,42),Gold,Ink,OpenWorkshop).fontSize=15;codexCard.SetActive(false);
        }
        void OpenCodex(){if(!game.AtRest)return;shopCard.SetActive(false);rankingCard.SetActive(false);menuCard.SetActive(false);trainingCard.SetActive(false);codexCard.SetActive(true);codexTab=0;codexPage=0;RefreshCodex();ReflowMenu();}
        int CodexItems=>codexTab==2?bellTitles.Length:codexTab==0?ArenaCodex.EnemyCount:ArenaCodex.AchievementCount;
        int CodexPages=>(CodexItems+4)/5;
        void ChangeCodexPage(int delta){codexPage=(codexPage+CodexPages+delta)%CodexPages;RefreshCodex();}
        void CycleCodexTitle(){if(!game.AtRest)return;int n=game.Profile.equippedTitle;for(int i=0;i<=ArenaCodex.AchievementCount;i++){n++;if(n>=ArenaCodex.AchievementCount)n=-1;if(n==-1||game.Profile.HasAchievement(n)){game.SelectTitle(n);break;}}RefreshCodex();}
        void RefreshCodex(){
            var p=game.Profile;codexSummary.text=codexTab==2?"DZWON POD KATEDRĄ  /  FRAGMENTY":codexTab==0?"ODKRYTE TYPY "+p.Discovered+" / "+ArenaCodex.EnemyCount:"ODZNACZENIA "+p.Achievements+" / "+ArenaCodex.AchievementCount;
            codexTitleButton.text="TYTUŁ: "+p.Title;codexTitleButton.transform.parent.gameObject.SetActive(codexTab==1);
            codexPageText.text=(codexPage+1)+" / "+CodexPages;
            for(int i=0;i<5;i++){
                int index=codexPage*5+i;bool shown=index<CodexItems;codexRows[i].SetActive(shown);if(!shown)continue;
                if(codexTab==2){
                    bool known=p.KnowsVerse(index);
                    codexName[i].text=bellTitles[index];codexDetail[i].text=known?bellRecords[index]:"Jeszcze nie słyszysz tej części opowieści.";
                    codexStatus[i].text=known?"ODCZYTANO":bellKeys[index];codexStatus[i].color=known?Ice:Gold;
                    continue;
                }
                if(codexTab==0){var kind=(EnemyKind)index;int count=p.KillsOf(kind);codexName[i].text=ArenaCodex.Name(kind);codexDetail[i].text=ArenaCodex.Tactic(kind);codexStatus[i].text=count>0?"POK. "+count:"NIEODKRYTY";codexStatus[i].color=count>0?Ice:new Color(.65f,.60f,.62f);}
                else{bool achieved=p.HasAchievement(index);codexName[i].text=ArenaCodex.Achievement(index);codexDetail[i].text=ArenaCodex.Objective(index);codexStatus[i].text=achieved?"ZDOBYTE":"+"+ArenaCodex.Reward(index)+" PD";codexStatus[i].color=achieved?Gold:Ice;}
            }
        }
        public bool VerifySmokeCodex(bool achievement){
            if(!game.SmokeMode)return false;OpenCodex();codexTab=achievement?1:0;int found=-1;var p=game.Profile;
            if(achievement){for(int i=0;i<ArenaCodex.AchievementCount;i++)if(p.HasAchievement(i)){found=i;break;}if(found<0||!game.SelectTitle(found))return false;}
            else {for(int i=0;i<ArenaCodex.EnemyCount;i++)if(p.KillsOf((EnemyKind)i)>0){found=i;break;}if(found<0)return false;}
            codexPage=found/5;RefreshCodex();var restored=JsonUtility.FromJson<EmberProfile>(JsonUtility.ToJson(p));restored.RepairCodex();
            return codexCard.activeSelf&&VerifySmokeMenuBounds()&&restored.achievementMask==p.achievementMask&&restored.equippedTitle==p.equippedTitle&&restored.Discovered==p.Discovered&&(achievement?codexStatus[found%5].text=="ZDOBYTE"&&codexTitleButton.text.Contains(ArenaCodex.Achievement(found)):codexStatus[found%5].text=="POK. "+p.KillsOf((EnemyKind)found)&&restored.KillsOf((EnemyKind)found)==p.KillsOf((EnemyKind)found));
        }
        void BuildRanking(){
            var card=Panel(overlay.transform,"Sala pamięci",Mid,Mid,Vector2.zero,new Vector2(700,458),Ink);card.sprite=plate;rankingCard=card.gameObject;
            Label(card.transform,"SALA PAMIĘCI / TOP 5",29,Gold,new Vector2(0,185),new Vector2(660,50)).fontStyle=FontStyle.Bold;
            rankingHint=Label(card.transform,"",15,Ice,new Vector2(0,140),new Vector2(660,38));
            rankingBody=Label(card.transform,"",19,ivory,new Vector2(0,-4),new Vector2(625,240));rankingBody.alignment=TextAnchor.MiddleCenter;
            Label(card.transform,"Medale: 30 / 60 / 120 / 180 sekund. Wynik osobny od PD.",14,ivory,new Vector2(0,-145),new Vector2(660,30));
            MenuButton(card.transform,"WRÓĆ DO KUŹNI",new Vector2(0,-190),new Vector2(290,43),Gold,Ink,OpenWorkshop).fontSize=16;rankingCard.SetActive(false);
        }
        void OpenRanking(){
            if(!game.AtRest)return;shopCard.SetActive(false);trainingCard.SetActive(false);menuCard.SetActive(false);rankingCard.SetActive(true);
            var data=game.Profile.Records(game.SelectedMode,game.SelectedDifficulty,game.SelectedDay,game.Profile.selectedHero);rankingHint.text=RunOptions.ModeName(game.SelectedMode)+" / "+RunOptions.DifficultyName(game.SelectedDifficulty)+" / "+HeroRules.Name(game.Profile.selectedHero)+"\n"+(data.Length==0?"Zakończ próbę, aby zapisać pierwszy wynik.":"Najlepszy wynik: "+data[0].score+" PKT  •  RANGA "+RunRanking.Rank(data[0].score));
            var lines=new System.Text.StringBuilder();for(int i=0;i<5;i++){if(i<data.Length){var r=data[i];lines.Append(i+1).Append(".  ").Append(RunRanking.Rank(r.score)).Append("  /  ").Append(r.score).Append(" PKT  •  ").Append(r.seconds.ToString("0.0")).Append(" s  •  ETAP ").Append(r.stage).Append("  •  ").Append(RunRanking.MedalName(r.seconds));}else lines.Append(i+1).Append(".  —");if(i<4)lines.AppendLine();}
            rankingBody.text=lines.ToString();ReflowMenu();
        }
        public bool VerifySmokeRanking(){if(!game.SmokeMode)return false;OpenRanking();return rankingCard.activeSelf&&game.Profile.topRuns.Length>0&&rankingBody.text.Contains(game.Profile.topRuns[0].score+" PKT");}
        void OpenWorkshop(){if(!game.AtRest)return;heroCard.SetActive(false);codexCard.SetActive(false);rankingCard.SetActive(false);menuCard.SetActive(false);trainingCard.SetActive(false);shopCard.SetActive(true);RefreshWorkshop();}
        public void OpenSmokeSigils(){if(game.SmokeMode){sigils=true;OpenWorkshop();}}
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
            sigilPage.text=sigils?"‹  ULEPSZENIA":"SYGNETY  ›";
            shopBalance.text=p.credits+" PD    /    "+(sigils?"SYGNETY   •   aktywny tylko jeden":"TRWAŁE ULEPSZENIA   •   zakupy zachowują poziom");
            for(int i=0;i<EmberProfile.ShopItems;i++){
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
            confirmRefund=false;menuCard.SetActive(false);shopCard.SetActive(false);trainingCard.SetActive(true);RefreshTraining();
        }
        void RefreshTraining(){
            var p=game.Profile;
            bankLabel.text="POZIOM "+p.Level+"      /      "+p.experience+" PD      /      WOLNE PUNKTY  "+p.Points;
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
        void RefreshRunOptions(bool explain=false){
            if(!modeSelect||!difficultySelect)return;
            modeSelect.text=RunOptions.ModeName(game.SelectedMode).ToUpperInvariant();difficultySelect.text=RunOptions.DifficultyName(game.SelectedDifficulty).ToUpperInvariant();
            modeSelect.transform.parent.GetComponent<Button>().interactable=game.AtRest;difficultySelect.transform.parent.GetComponent<Button>().interactable=game.AtRest;
            if(explain&&game.AtRest)reason.text=RunOptions.Description(game.SelectedMode,game.SelectedDifficulty);
            if(game.SelectedMode!=0||game.SelectedDifficulty!=0||game.Profile.selectedHero!=0){float record=0;foreach(var row in game.Profile.Records(game.SelectedMode,game.SelectedDifficulty,game.SelectedDay,game.Profile.selectedHero))record=Mathf.Max(record,row.seconds);recordLabel.text="REKORD TRYBU  "+record.ToString("F1")+" s";}
            else recordLabel.text="REKORD PŻ  "+game.BestTime.ToString("F1")+" s   /   KLASYK "+game.ClassicBest.ToString("F1")+" s";
        }
        public bool VerifySmokeRunOptions(){if(!game.SmokeMode||!game.AtRest)return false;RefreshRunOptions();modeSelect.transform.parent.GetComponent<Button>().onClick.Invoke();difficultySelect.transform.parent.GetComponent<Button>().onClick.Invoke();return game.SelectedMode==RunOptions.Rush&&game.SelectedDifficulty==1&&modeSelect.text.Contains("RYTUAŁ")&&difficultySelect.text=="GROZA";}
        void RefreshAccount(){
            RefreshRunOptions();
            var p=game.Profile;if(prologueButton){prologueButton.text=game.Paused?"STATYSTYKI":game.MainMenu?"PROLOG":"WYNIKI";}
            account.text="POZIOM "+p.Level+"  /  "+(p.Required>0?p.Current+" z "+p.Required+" PD":"MAKSYMALNY")+(p.selectedHero==0?"":"  •  "+HeroRules.Name(p.selectedHero));
            expFill.rectTransform.sizeDelta=new Vector2(MenuDeckLayout.XpWidth*(p.Required==0?1:Mathf.Clamp01((float)p.Current/p.Required)),5);
            heroShortcut.transform.parent.gameObject.SetActive(game.AtRest);
            var shopLink=(RectTransform)skillLink.transform.parent;
            shopLink.anchoredPosition=new Vector2(game.AtRest?-82:0,MenuDeckLayout.DestinationY);
            shopLink.sizeDelta=new Vector2(game.AtRest?316:480,40);
            skillLink.rectTransform.sizeDelta=shopLink.sizeDelta-new Vector2(12,4);
            stateKicker.text=game.Paused?"PRÓBA WSTRZYMANA   /   POWRÓT":game.MainMenu?"BRAMA OTCHŁANI   /   KATEDRA I":"KRONIKA PRÓBY   /   WYNIK";
            modeHeading.text=game.AtRest?"TRYB  /  ZMIEŃ":"BIEŻĄCY TRYB";
            difficultyHeading.text=game.AtRest?"TRUDNOŚĆ  /  ZMIEŃ":"BIEŻĄCA TRUDNOŚĆ";
            menuFooter.text=game.Paused?"WZNÓW WALKĘ LUB ZAKOŃCZ PRÓBĘ Z NAGRODĄ":game.MainMenu?"PRZETRWAJ  •  ZDOBYWAJ DARY  •  WRÓĆ SILNIEJSZY":"WYNIKI ZAPISANE  •  ULEPSZ POSTAĆ W SKLEPIE";
            skillLink.text=game.AtRest?"SKLEP    /    "+p.credits+" PD":"ZAKOŃCZ PRÓBĘ    /    +"+game.Rewards.Preview(game.GameTime)+" PD";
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
            Label(zone.transform,label,15,new Color(.8f,.9f,.96f,.75f),new Vector2(0,kind==MobileHoldTrigger.Kind.Move?-112:55),new Vector2(160,28));
            if(kind==MobileHoldTrigger.Kind.Move){var ring=Panel(zone.transform,"Touch joystick ring",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(0,-55),new Vector2(100,100),new Color(.65f,.92f,.9f,.8f));ring.sprite=MakeTouchCircle(false);ring.raycastTarget=false;var knob=Panel(ring.transform,"Touch joystick thumb",new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(42,42),new Color(.8f,1,.95f,.95f));knob.sprite=MakeTouchCircle(true);knob.raycastTarget=false;trigger.ThumbBase=ring.rectTransform;trigger.ThumbKnob=knob.rectTransform;}
            return zone.rectTransform;
        }
        void ButtonZone(Transform root,string label,Vector2 at,Vector2 size,MobileHoldTrigger.Kind kind,PlayerController player)
        {
            var btn=Panel(root,label,at,at,Vector2.zero,size,new Color(.24f,.105f,.055f,.94f));
            var trigger=btn.gameObject.AddComponent<MobileHoldTrigger>();trigger.Player=player;trigger.Control=kind;
            btn.sprite=plate;
            var caption=Label(btn.transform,label,16,ivory,Vector2.zero,size);
            if(kind==MobileHoldTrigger.Kind.Dash){dashButton=caption;btn.color=new Color(.045f,.24f,.28f,.97f);}
            if(kind==MobileHoldTrigger.Kind.Homing){homingButton=btn;homingLabel=caption;homingLabel.fontSize=13;}if(kind==MobileHoldTrigger.Kind.Ultimate){ultimateButton=btn;ultimateCaption=caption;ultimateCaption.fontSize=13;btn.gameObject.SetActive(false);}touchButtons.Add(btn.rectTransform);touchAnchors.Add(at);touchSizes.Add(size);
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
            SetSafeRoot(safeRoot,area,size);SetSafeRoot(menuRoot,area,size);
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
                p.SetTouchLayout(layout);ApplyTouchLayout();SetTouch(true);Canvas.ForceUpdateCanvases();all&=VerifySanityLayout();
                bool m=RoutePointer(moveZone,101,MobileHoldTrigger.Kind.Move,out var move,out var moveTarget);
                bool l=RoutePointer(lookZone,102,MobileHoldTrigger.Kind.Look,out var look,out var lookTarget);
                bool f=RoutePointer(touchButtons[0],103,MobileHoldTrigger.Kind.Fire,out var fire,out var fireTarget);
                if(m&&l&&f){move.position+=new Vector2(20,65);move.delta=new Vector2(20,65);ExecuteEvents.Execute(moveTarget,move,ExecuteEvents.dragHandler);look.position+=new Vector2(24,7);look.delta=new Vector2(24,7);ExecuteEvents.Execute(lookTarget,look,ExecuteEvents.dragHandler);all&=p.TouchMove.y>.2f&&p.TouchLook.x>10&&p.TouchFire;ExecuteEvents.Execute(moveTarget,move,ExecuteEvents.pointerUpHandler);all&=p.TouchMove==Vector2.zero&&p.TouchFire;ExecuteEvents.Execute(fireTarget,fire,ExecuteEvents.pointerUpHandler);all&=!p.TouchFire;ExecuteEvents.Execute(lookTarget,look,ExecuteEvents.pointerUpHandler);}
                else all=false;
                foreach(var trigger in touch.GetComponentsInChildren<MobileHoldTrigger>(true))trigger.Release();p.TouchLook=Vector2.zero;
            }
            p.SetTouchLayout(previous);ApplyTouchLayout();return all;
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
            FitCard(detailCard,bounds);FitCard(perkCard,bounds);FitCard(trainingCard,bounds);FitCard(shopCard,bounds);FitCard(rankingCard,bounds);FitCard(statsCard,bounds);FitCard(codexCard,bounds);FitCard(heroCard,bounds);
            if(menuCard&&menuCard.activeInHierarchy)UpdateMenuLayout();
        }
        public bool VerifySmokeMenuBounds(){
            if(!game.SmokeMode||!overlay.activeInHierarchy)return true;
            var corners=new Vector3[4];var bounds=menuRoot.rect;
            foreach(var card in new[]{menuCard,detailCard,perkCard,trainingCard,shopCard,rankingCard,statsCard,codexCard,heroCard}){
                if(!card||!card.activeInHierarchy)continue;
                ((RectTransform)card.transform).GetWorldCorners(corners);
                foreach(var corner in corners){
                    Vector3 local=menuRoot.InverseTransformPoint(corner);
                    if(local.x<bounds.xMin-.5f||local.x>bounds.xMax+.5f||local.y<bounds.yMin-.5f||local.y>bounds.yMax+.5f)return false;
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
            return boxes.Count==(game.AtRest?8:7)&&MenuDeckLayout.Fits(menuRoot.rect.width,menuRoot.rect.height,game.MainMenu);
        }
        static void FitCard(GameObject card,Rect bounds){
            if(!card||!card.activeSelf)return;
            var rect=(RectTransform)card.transform;
            float scale=Mathf.Min(1,Mathf.Min((bounds.width-16)/rect.rect.width,(bounds.height-16)/rect.rect.height));
            if(!Mathf.Approximately(scale,rect.localScale.x))rect.localScale=Vector3.one*scale;
        }
        void UpdateMenuLayout(){
            if(!menuCard||!game)return;
            var r=menuCard.GetComponent<RectTransform>();
            float width=menuRoot.rect.width,height=menuRoot.rect.height;
            if(width<=16||height<=16)return;
            float scale=MenuDeckLayout.Scale(width,height);
            float x=MenuDeckLayout.DockX(width,height,game.MainMenu);
            if(Mathf.Abs(r.anchoredPosition.x-x)>1)r.anchoredPosition=new Vector2(x,0);
            if(!Mathf.Approximately(r.localScale.x,scale))r.localScale=Vector3.one*scale;
        }
        public void SetTouch(bool visible){
            if(touch)touch.SetActive(visible);
            if(combatScore)combatScore.rectTransform.anchoredPosition=new Vector2(-126,-SanityHudLayout.ScoreY(visible));
            if(healthPanel)healthPanel.rectTransform.anchoredPosition=new Vector2(-113,-SanityHudLayout.HealthY(visible));
            if(sanityPanel)sanityPanel.rectTransform.anchoredPosition=new Vector2(-113,-SanityHudLayout.SanityY(visible));
        }
        // Feedback uses unscaled time so a brief dramatic slow-motion never stretches the hit marker.
        public bool MarkHit(bool weak=false){
            hitPulse=.15f;if(!weak)return false;
            float now=Time.unscaledTime;criticalUntil=now+.26f;UpdateCriticalMarker(now);
            if(now<nextCriticalCue)return false;
            nextCriticalCue=now+.12f;return true;
        }
        public void ClearHitFeedback(){hitPulse=criticalUntil=nextCriticalCue=0;UpdateCriticalMarker(Time.unscaledTime);}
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
        void UpdateUltimate(){
            var power=game.Ultimate;bool shown=power.Available;
            if(ultimateStatus.transform.parent.gameObject.activeSelf!=shown)ultimateStatus.transform.parent.gameObject.SetActive(shown);
            if(ultimateButton.gameObject.activeSelf!=shown)ultimateButton.gameObject.SetActive(shown);
            int key=power.Hero*101+power.Charge+(game.Player.TouchMode?1000:0);if(key==lastPowerKey)return;lastPowerKey=key;
            if(!shown)return;
            ultimateStatus.text=(game.Player.TouchMode?"":"[U] ")+ClassPower.Name(power.Hero)+"\n"+(power.Ready?"GOTOWE":power.Charge+"%");
            ultimateStatus.color=power.Ready?Gold:Ice;ultimateCaption.text=power.Ready?"ULT\nGOTOWE":"ULT\n"+power.Charge+"%";
            ultimateButton.color=power.Ready?new Color(.23f,.16f,.06f,.97f):new Color(.10f,.13f,.19f,.8f);
        }
        void UpdateSanityHud(){
            var sanity=game.Sanity;int points=Mathf.FloorToInt(sanity.Value),key=points+101*sanity.Stage;
            if(key==lastSanityKey)return;lastSanityKey=key;
            var tint=sanity.Stage==2?new Color(.85f,.55f,1):sanity.Stage==1?Gold:Ice;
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
            list.Add(new CaptionBox(0,h-299,225,299));list.Add(new CaptionBox(w-250,h-250,250,250));
            Reserve(w*.5f,h-48,282,96);Reserve(w*.5f,h-120,330,52);Reserve(w*.5f,h-165,340,30);Reserve(w*.5f,h-207,300,45);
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
            if(!captionsFit)return;
            PlaceCaption(verseCard.rectTransform,card);PlaceCaption(edgeWarning.rectTransform,warning);
            float scale=card.H/80f;
            verseName.rectTransform.anchoredPosition=new Vector2(0,29*scale);verseName.rectTransform.sizeDelta=new Vector2(card.W-12,16*scale);
            verse.rectTransform.anchoredPosition=new Vector2(0,-9*scale);verse.rectTransform.sizeDelta=new Vector2(card.W-14,56*scale);
            verseName.fontSize=Mathf.Max(9,Mathf.RoundToInt(11*scale));
            verse.fontSize=Mathf.Max(10,Mathf.RoundToInt((card.W<240?13:14)*scale));
            edgeWarning.fontSize=warning.W<240||warning.H<34?13:15;
        }
        void LateUpdate(){ReflowCaptions();}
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
        bool VerifySanityLayout(){
            var sanity=HudRect(sanityPanel.rectTransform);var health=HudRect(healthPanel.rectTransform);
            var score=HudRect(combatScore.rectTransform);var xp=HudRect(runXp.rectTransform);
            if(sanity.Overlaps(health)||sanity.Overlaps(score)||sanity.Overlaps(xp)||score.Overlaps(health))return false;
            if(touch.activeSelf)foreach(var button in touchButtons)
                if(button.gameObject.activeSelf&&(sanity.Overlaps(HudRect(button))||xp.Overlaps(HudRect(button))))return false;
            return true;
        }
        public bool VerifySmokeSanity(){
            if(!game.SmokeMode||!sanityText.text.Contains("MAGNES −15%"))return false;
            bool prior=touch.activeSelf;SetTouch(false);Canvas.ForceUpdateCanvases();bool valid=VerifySanityLayout();
            SetTouch(true);Canvas.ForceUpdateCanvases();valid&=VerifySanityLayout();
            SetTouch(prior);return valid;
        }
        public void Tick(float time,float record){UpdateSanityHud();
            UpdateUltimate();UpdateArenaEvent();UpdateStage(time);if(assistLabel.gameObject.activeSelf!=game.Player.AssistLocked)assistLabel.gameObject.SetActive(game.Player.AssistLocked);
            var vitality=game.Vitality;
            if(lastHp!=vitality.Hp){
                lastHp=vitality.Hp;
                healthText.text=(lastHp<=vitality.Capacity*.35f?"NISKIE ":"")+"PŻ "+lastHp+" / "+vitality.Capacity;
                healthText.color=lastHp<=35?new Color(1,.48f,.37f):ivory;
                healthFill.color=lastHp<=35?new Color(1,.18f,.12f):lastHp<=65?Gold:Ice;
                healthFill.rectTransform.sizeDelta=new Vector2(174*lastHp/(float)vitality.Capacity,0);
            }
            float danger=Mathf.Clamp01((35-vitality.Hp)/35f)*.24f;
            float pulse=game.Player.ReduceMotion?0:vitality.Flash*.45f;
            damageVignette.color=new Color(.73f,.025f,.06f,Mathf.Max(danger,pulse));
            UpdateCriticalMarker(Time.unscaledTime);hitPulse=Mathf.Max(0,hitPulse-Time.deltaTime);gemPulse=Mathf.Max(0,gemPulse-Time.deltaTime);
            var mode=game.Player.Weapon.Mode;Color modeTint=mode==FocusMode.Lance?new Color(.25f,.9f,1):mode==FocusMode.Scythe?new Color(.35f,1,.50f):mode==FocusMode.EmberStar?Gold:mode==FocusMode.StormOrb?new Color(.78f,.42f,1):ivory;focusRail.gameObject.SetActive(mode!=FocusMode.Daggers);focusFill.color=modeTint;focusFill.rectTransform.sizeDelta=new Vector2(44*game.Player.Weapon.FocusReady,0);float gap=game.Player.Weapon.Firing?10:6;gap+=hitPulse*36;if(mode==FocusMode.Scythe)gap+=4;
            if(game.Player.AssistLocked){gap*=.72f;modeTint=Color.Lerp(modeTint,new Color(.16f,1,.85f),.65f);}
            for(int i=0;i<4;i++){reticle[i].rectTransform.anchoredPosition=i==0?new Vector2(-gap,0):i==1?new Vector2(gap,0):i==2?new Vector2(0,-gap):new Vector2(0,gap);reticle[i].color=hitPulse>0?new Color(1,.48f,.12f):modeTint;}
            gemFeedback.color=new Color(.2f,1,.65f,gemPulse/.34f);
            Number(clock,Mathf.FloorToInt(time*1000),ref shown);Number(best,Mathf.FloorToInt(record*1000),ref shownBest);int value=Mathf.FloorToInt(record*1000);if(menuBest!=value){menuBest=value;if(game.RunMode==0&&game.RunDifficulty==0&&game.RunHero==0&&game.SelectedMode==0&&game.SelectedDifficulty==0&&game.Profile.selectedHero==0)recordLabel.text="REKORD PŻ  "+record.ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+" s   /   KLASYK "+game.ClassicBest.ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+" s";}
            int currentMode=(int)game.Player.Weapon.Mode+(game.Player.Weapon.Evolved?EvolutionRules.Forms:0);if(currentMode!=lastMode){lastMode=currentMode;modeLabel.text=game.Player.Weapon.ModeName;modeLabel.color=game.Player.Weapon.Evolved?Gold:new Color(.95f,.77f,.46f);}
            if(time>=threatAt||time==0){threatAt=time+.12f;var pl=game.Player.transform;Vector3 v=game.Pool.Threats(pl.position,pl.forward,pl.right);threatLabel.text=(v.x>.15f?"◀ LEWA  ":"")+(v.z>.15f?"▼ TYŁ  ":"")+(v.y>.15f?"PRAWA ▶":"");}
            UpdateFlow(time);
            var score=game.Score;int edge=Mathf.CeilToInt(ArenaControlRules.EdgeDanger(game.Player.transform.position.x,game.Player.transform.position.z)*10f);
            int wave=game.WaveNumber,eliteCount=game.Pool.ActiveElites;if(lastCombo!=score.Combo||lastKills!=score.Kills||lastWave!=wave||lastEliteCount!=eliteCount){lastCombo=score.Combo;lastKills=score.Kills;lastWave=wave;lastEliteCount=eliteCount;combatScore.text="FALA "+wave+"  •  POK. "+score.Kills+(score.Overdrive?"\nŻAR ×"+score.Combo+"   +25%":score.Combo>1?"\nSERIA ×"+score.Combo:"")+(eliteCount>0?"\nELITA "+eliteCount:"");
                comboBar.color=score.Overdrive?Gold:Ice;
            }
            if(lastEdge!=edge){lastEdge=edge;edgeWarning.text=edge>0?(game.Player.SafeArena?"BARIERA ARENY":"UWAGA / KRAWĘDŹ ARENY"):"";edgeWarning.color=new Color(1,.34f,.12f,.35f+edge*.065f);}
            var effects=game.Relics;int veil=Mathf.CeilToInt(effects.Remaining(RelicKind.Veil)),haste=Mathf.CeilToInt(effects.Remaining(RelicKind.Haste)),gravity=Mathf.CeilToInt(effects.Remaining(RelicKind.Gravity));int status=veil+32*haste+1024*gravity+32768*effects.Picks+(effects.WardReady?16384:0)+((int)effects.Pact<<24);
            if(lastRelic!=status){lastRelic=status;relicText.text="PERKI  "+effects.Picks+(effects.Pact!=PactKind.None?"  /  "+PactRules.ShortName(effects.Pact):effects.WardReady?"  /  TARCZA":"  /  RELIKTY")+"\n"+(veil>0?"OSŁONA "+veil+"s  ":"")+(haste>0?"PĘD "+haste+"s  ":"")+(gravity>0?"MAGNES "+gravity+"s":"");}
            var boss=game.Pool.ActiveBoss;int hp=boss?Mathf.CeilToInt(boss.HealthFraction*100):-1;
            string phase=boss?boss.PhaseLabel:"";
            if(phase!=previousPhase){phaseLabel.text=phase;previousPhase=phase;}
            string bossName=boss?boss.BossTitle+(boss.Enraged?" • FURIA":""):"";if(lastBoss!=hp||lastBossTitle!=bossName){lastBoss=hp;lastBossTitle=bossName;bossRail.gameObject.SetActive(hp>=0);if(hp>=0){bossFill.rectTransform.sizeDelta=new Vector2(248*hp/100f,0);bossText.text=bossName+"  "+hp+"%";bossFill.color=boss.Enraged?new Color(1,.28f,.12f):new Color(.65f,.2f,.98f);}}
            var rules=game.Rules;if(lastLevel==rules.Level&&lastGems==rules.Gems&&lastCharges==rules.Charges)return;
            lastLevel=rules.Level;lastGems=rules.Gems;lastCharges=rules.Charges;if(homingButton){homingButton.color=rules.HomingReady?new Color(.25f,.095f,.32f,.96f):new Color(.10f,.13f,.16f,.92f);homingLabel.color=rules.HomingReady?new Color(.91f,.74f,1):new Color(.72f,.76f,.80f);homingLabel.text=!rules.HomingEnabled?"MOC\nOD POZ. 3":rules.HomingReady?"MOC\n"+rules.Charges:"MOC\nBRAK";}
            string detail=rules.Level==1?rules.Gems+"/10":rules.Level==2?rules.Gems+"/70":rules.Level==3?rules.Charges+"/150 • HOMING":"MAX • HOMING: "+rules.Charges;
            progressLabel.text="MOC "+rules.Level+" / 4\n"+detail;
            float fraction=rules.Level==1?rules.Gems/10f:rules.Level==2?(rules.Gems-10)/60f:rules.Level==3?rules.Charges/150f:1;
            progressFill.rectTransform.sizeDelta=new Vector2(180*Mathf.Clamp01(fraction),0);
        }
        void BellOverlay(){
            var bell=game.Bell;
            int id=bell.CurrentLine;
            if(id!=previousVerse){
                previousVerse=id;verseCard.gameObject.SetActive(id>=0);
                if(id>=0){verseName.text=bellSpeakers[id];verse.text=bellDialogue[id];}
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
        public void MarkStage(){stageUntil=Time.unscaledTime+2.2f;lastStageKey=-1;}
        void UpdateStage(float time){
            BellOverlay();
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
            int key=stage*1000+seconds+(cleared?100:0)+game.RunMode*10000;
            if(lastStageKey==key)return;lastStageKey=key;
            string objective=game.RunMode==RunOptions.Rush?(stage<5?"Pokonaj bossa "+stage+"/4":"Rytuał bez końca"):stage==1?"Przetrwaj "+seconds+" s":stage==2?"Pokonaj Strażnika":stage==3?"Pokonaj Wyrocznię":stage==4?"Przetrwaj "+seconds+" s":"Próba bez końca";
            stageText.text=cleared?"ETAP ZALICZONY\n+20 PD • +20 PŻ":"ETAP "+stage+"/5\n"+objective;
            stageText.color=cleared?Gold:Ice;
        }
        void UpdateArenaEvent(){
            var clock=game.ArenaEvents;
            bool visible=clock.Phase!=ArenaEventPhase.Idle&&game.Playing;
            if(eventCard.gameObject.activeSelf!=visible)eventCard.gameObject.SetActive(visible);
            if(!visible){eventKey=-1;return;}
            int seconds=Mathf.CeilToInt(clock.Remaining);
            int key=(int)clock.Kind*1000+(int)clock.Phase*100+seconds;
            if(key!=eventKey){
                eventKey=key;bool warning=clock.Phase==ArenaEventPhase.Warning;
                string name=clock.Kind==ArenaEventKind.BloodSurge?"KRWAWY REZONANS":clock.Kind==ArenaEventKind.RiftGravity?"SZCZELINA GRAWITACYJNA":clock.Kind==ArenaEventKind.CrystalEcho?"ECHO KRYSZTAŁÓW":clock.Kind==ArenaEventKind.GemRain?"BURZA KRYSZTAŁÓW":clock.Kind==ArenaEventKind.Frenzy?"SZAŁ ROJU":"PRZEŁADOWANIE";
                string bonus=clock.Kind==ArenaEventKind.BloodSurge?"+20% tempo czarów":clock.Kind==ArenaEventKind.RiftGravity?"-28% grawitacja":clock.Kind==ArenaEventKind.CrystalEcho?"+4 m magnes":clock.Kind==ArenaEventKind.GemRain?"8 klejnotów w czasie":clock.Kind==ArenaEventKind.Frenzy?"+15% tempo wrogów / więcej klejnotów":"4 ładunki lub klejnoty / unik";
                eventText.text=name+"   "+(warning?"ZA ":"")+seconds+"s\n"+bonus;
                eventText.color=warning?Gold:clock.Kind==ArenaEventKind.BloodSurge?new Color(1,.48f,.36f):clock.Kind==ArenaEventKind.RiftGravity?new Color(.74f,.64f,1):Ice;
                eventFill.color=eventText.color;
            }
            eventFill.rectTransform.sizeDelta=new Vector2(270*Mathf.Clamp01(clock.Remaining/(clock.Phase==ArenaEventPhase.Warning?ArenaEventClock.WarningSeconds:ArenaEventClock.ActiveSeconds)),0);
        }
        public bool VerifySmokeArenaEvent()=>game.SmokeMode&&eventCard.gameObject.activeSelf&&eventText.text.Length>0;
        int lastFlow;
        void UpdateFlow(float time){
            var dash=game.Dash;
            int xp=game.Rewards.Preview(time);
            if(time==0)riskUntil=0;
            int flow=time<riskUntil?1:game.Relics.Primed>0?2:0;
            if(xp!=previousXp||flow!=lastFlow){
                runXp.color=flow==0?Ice:Gold;
                runXp.text="+"+xp+" PD"+(flow==1?"   /   RYZYKO +3":flow==2?"   /   SALWA +4":"   /   próba");
                previousXp=xp;lastFlow=flow;
            }
            int state=dash.Riposte>0?-2:dash.Dodging?-1:Mathf.CeilToInt(dash.Recharge*10);
            bool touchMode=game.Player.TouchMode;
            if(state!=previousDash||touchMode!=previousDashTouch){
                stepState.text=state==-2?"KONTRA   +50%":state==-1?"USKOK":state>0?"UNIK    "+(state*.1f).ToString("0.0")+" s":game.Player.TouchMode?"UNIK GOTOWY":"[F]  UNIK GOTOWY";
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
            PactMode=false;perkSubtitle.text="Dobieraj dary parami. Ewolucje działają do końca próby.";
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
                perkNames[i].text=(slot+1)+"   "+perks[i]+(rank==0?"":"  ×"+rank);
                perkEffects[i].text=i==4&&!game.Rules.HomingEnabled?"Zwrot ładunku za zabójstwo\nod III poziomu mocy":effectsText[i];
                int mask=game.Relics.EvolutionUnlocks(kind),count=0;string shortName="";
                for(int form=0;form<EvolutionRules.Forms;form++)if((mask&(1<<form))!=0){count++;shortName=EvolutionRules.ShortName((FocusMode)form);}
                perkEvolution[i].text=count==0?"":count==1?"EWOLUCJA\n"+shortName:"EWOLUCJE\n×"+count;
                rect.localScale=Vector3.one;
            }
            safeRoot.gameObject.SetActive(false);overlay.SetActive(true);menuCard.SetActive(false);
            trainingCard.SetActive(false);shopCard.SetActive(false);detailCard.SetActive(false);perkCard.SetActive(true);ReflowMenu();
        }
        public void ScreenState(string text,string action,bool display)
        {
            bool death=display&&game.AtRest&&!game.MainMenu;
            deathWash.gameObject.SetActive(death&&!game.Player.ReduceMotion);
            if(deathWash.gameObject.activeSelf){deathUntil=Time.unscaledTime+.55f;deathWash.color=new Color(.35f,.012f,.06f,.38f);}
            if(!display)PactMode=false;safeRoot.gameObject.SetActive(!display);overlay.SetActive(display);UpdateMenuLayout();if(display){RefreshAccount();trainingCard.SetActive(false);shopCard.SetActive(false);rankingCard.SetActive(false);statsCard.SetActive(false);codexCard.SetActive(false);heroCard.SetActive(false);menuCard.SetActive(true);detailCard.SetActive(false);perkCard.SetActive(false);reason.text=text;actionLabel.text=action;if(game.MainMenu&&(game.SelectedMode!=0||game.SelectedDifficulty!=0))RefreshRunOptions(true);}
        }
    }
}
