using System;
namespace EmberArena
{
    // Field knowledge is derived from existing kills. No currency, combat multipliers,
    // profile schema changes, or ranking changes are introduced by study.
    public static class BestiaryRules
    {
        static bool Boss(EnemyKind kind)=>kind==EnemyKind.VeilBoss||kind==EnemyKind.OracleBoss||kind==EnemyKind.TideLord;
        static int Target(EnemyKind kind,int rank)=>Boss(kind)?(rank==1?1:rank==2?3:10):kind==EnemyKind.TideWarden?(rank==1?1:rank==2?5:20):(rank==1?5:rank==2?25:100);
        public static int Rank(EnemyKind kind,int kills)=>kills>=Target(kind,3)?3:kills>=Target(kind,2)?2:kills>=Target(kind,1)?1:0;
        public static int Next(EnemyKind kind,int kills)=>Target(kind,Math.Min(3,Rank(kind,kills)+1));
        public static string Mastery(EnemyKind kind,int kills)=>kills<=0?"NIEODKRYTY":Rank(kind,kills)==0?"OBSERWATOR":Rank(kind,kills)==1?"BADACZ":Rank(kind,kills)==2?"ŁOWCA":"ARCHIWISTA";
        public static float Progress(EnemyKind kind,int kills)=>Math.Max(0,Math.Min(1,(float)kills/Next(kind,kills)));
        public static string Threat(EnemyKind kind)=>kind==EnemyKind.AbyssStitcher?"MEDYK / WSPARCIE":kind==EnemyKind.RiftFission?"ROZSZCZEPIENIE / RÓJ":kind==EnemyKind.VeilBoss||kind==EnemyKind.OracleBoss||kind==EnemyKind.TideLord?"BOSS / WIELKA ISTOTA":kind==EnemyKind.TideWarden?"MINIBOSS / RYTUAŁ":kind==EnemyKind.Squid||kind==EnemyKind.Spider||kind==EnemyKind.BellPriest?"PRZYZYWAJĄCY":kind==EnemyKind.Wraith||kind==EnemyKind.EchoStalker||kind==EnemyKind.Undertow?"DYSTANS / CZAR":kind==EnemyKind.Maw||kind==EnemyKind.AbyssKnight?"PANCERNY":kind==EnemyKind.Shatterling?"WYBUCHOWY":"POŚCIG / RUCH";
        public static bool HasWeakPoint(EnemyKind kind)=>(uint)kind<ArenaCodex.EnemyCount&&kind!=EnemyKind.SkullI&&kind!=EnemyKind.SkullII&&kind!=EnemyKind.Spider&&kind!=EnemyKind.SpiderEgg&&kind!=EnemyKind.Spiderling&&kind!=EnemyKind.Wraith;
        static readonly string[] weak={
            "Kryształ z boku. Pancerz odbija ataki.","Brak osobnego słabego punktu.","Brak osobnego słabego punktu.","Każdy z dziewięciu segmentów ma osobny cel.","Brak osobnego słabego punktu.","Całe jajo jest podatne.","Brak osobnego słabego punktu.","Oko. Obserwuj fazę szarży.","Oko wyłącznie w fazie otwarcia.","Brak osobnego słabego punktu.","Rdzeń w paszczy po zakończeniu szarży.","Świecący rdzeń.","Serce dzwonu. Słaby punkt omija ochronę.","Pulsujący ognisty rdzeń.","Rdzeń na plecach, poza tarczą.","Perłowe oko przerywa rytuał.","Perłowe oko przerywa rytuał.","Perłowe oko przerywa rytuał.","Oko w centrum latarni.","Oko na przedzie pancerza.","Zielona gardziel; trafienie przerywa zszywanie.","Gardziel między szczękami; kończący cios blokuje rozdwojenie."};
        static readonly string[] attack={
            "Przyzywa kolejne czaszki; później rzuca pociski.","Płynie wprost do ciebie, naciska w grupie.","Cofnięcie i złożone skrzydła zapowiadają szarżę.","Wije się i atakuje długim ciałem.","Podskakuje za klejnotami, kradnie je i składa jaja.","Po kilku sekundach uwalnia dwa pajączki.","Dogania gracza i zbiera klejnoty.","Narastające ostrzeżenie przed szarżą; w furii dwie.","Oko otwiera się przed pociskiem; w furii dwa ostrzeżenia.","Krąży, odwraca kierunek i rzuca pociski.","Zatrzymuje się przed atakiem; po ataku otwiera szczęki.","Rozkłada skrzydła, blokuje kierunek, nurkuje.","Fioletowy krąg chroni pobliskich wrogów; przywołuje czaszki.","Czerwony pierścień zapowiada wybuch obszarowy.","Blokuje przód, potem szarżuje i otwiera gardę.","Turkusowa pieczęć zaciska się pod graczem.","Dwie pieczęcie podczas rytuału.","Trzy pieczęcie i pociski; w furii szybszy rytuał.","Rozbłysk oka zapowiada pocisk.","Rozbłysk oka przed szarżą, po niej pocisk.","Zielona nić zapowiada leczenie jednego sojusznika.","Po śmierci ciała próbuje przyzwać dwie czaszki; słaby punkt to blokuje."};
        public static string Weak(EnemyKind kind)=>(uint)kind<weak.Length?weak[(int)kind]:"Brak danych";
        public static string Attack(EnemyKind kind)=>(uint)kind<attack.Length?attack[(int)kind]:"Brak danych";
    }
}
