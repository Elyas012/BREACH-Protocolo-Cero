using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Prototipo autónomo: no requiere prefabs, escenas ni paquetes adicionales.
public partial class BreachGame : MonoBehaviour
{
    enum Phase { Menu, Playing, Task, Meeting, End }
    class Actor { public string name; public Vector2 pos, target, posicionCuerpo; public Color color; public bool blackhat, alive = true, expulsado, reportado; public int node, targetNode = -1, sospechoso = -1; public float moveTimer, killTimer; }
    class Node { public string name; public Vector2 pos; public bool down; public int tasks; public float repair; public Color color; }
    Phase phase = Phase.Menu;
    readonly List<Actor> actors = new List<Actor>();
    readonly List<Node> nodes = new List<Node>();
    readonly System.Random rng = new System.Random();
    Texture2D pixel;
    GUIStyle label, title, small, center, mapName, mapShadow, muted;
    Actor player;
    int selectedNode, tasksDone, meetingVote = -1;
    float panic, messageTime, meetingTime, killCooldown, sabotageCooldown, spoofTime;
    string message = "", result = "";
    bool playerBlackhat, won, stylesReady;
    UIManager preGame;
    int operatorColor;
    string operatorName = "TÚ";
    static readonly Color background = new Color(.025f,.045f,.075f), panel = new Color(.055f,.095f,.14f), line = new Color(.16f,.27f,.32f), white = new Color(.84f,.94f,.94f), cyan = new Color(.2f,.9f,.87f), red = new Color(1f,.36f,.35f), amber = new Color(1f,.72f,.3f);
    const float MapW = 1120, MapH = 680;
    Vector2 scroll;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (FindAnyObjectByType<BreachGame>() == null) new GameObject("BREACH Game").AddComponent<BreachGame>(); }
    void Awake()
    {
        Application.targetFrameRate = 60;
        pixel = new Texture2D(1, 1);
        pixel.SetPixel(0, 0, Color.white);
        pixel.Apply();
        CreateWorld();
        preGame = gameObject.AddComponent<UIManager>();
        preGame.Initialize(StartPreparedRound);
    }

    void StartPreparedRound(string alias, int colorIndex, bool blackHat)
    {
        operatorName = alias;
        operatorColor = colorIndex;
        StartGame(blackHat);
    }
    void OnDestroy()
    {
        ReleaseLook();
        if (pixel != null) Destroy(pixel);
        if (worldMaterial != null) Destroy(worldMaterial);
        if (perimeterGlass != null) Destroy(perimeterGlass);
        if (walkwayGrate != null) Destroy(walkwayGrate);
    }
    void SetupStyles() {
        if (stylesReady) return;
        label = new GUIStyle(GUI.skin.label) { font = Resources.Load<Font>("Breach/PixelifySans"), fontSize = 15, richText = true, normal = { textColor = white }, wordWrap = true };
        small = new GUIStyle(label) { fontSize = 12 }; title = new GUIStyle(label) { fontSize = 30, fontStyle = FontStyle.Bold };
        center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        muted = new GUIStyle(small) { fontSize = 14, normal = { textColor = new Color(.60f, .72f, .81f) } };
        mapName = new GUIStyle(center) { fontSize = 13, wordWrap = false, normal = { textColor = Color.white } };
        mapShadow = new GUIStyle(mapName) { normal = { textColor = new Color(.025f, .055f, .085f, .94f) } };
        stylesReady = true;
    }
    void StartGame(bool blackhat) {
        playerBlackhat = blackhat; actors.Clear(); nodes.Clear(); tasksDone = 0; panic = 0; killCooldown = 0; sabotageCooldown = 0; spoofTime = 0;
        CreateNodes();
        for (int i = 0; i <= UIManager.BotNames.Length; i++)
        {
            int colorIndex = i == 0 ? operatorColor : preGame.BotColor(i - 1);
            actors.Add(new Actor
            {
                name = i == 0 ? operatorName : UIManager.BotNames[i - 1],
                color = UIManager.Palette[colorIndex],
                pos = MeetingPoint + new Vector2(-85 + (i % 3) * 85, -55 + (i / 3) * 110),
                node = i % 4,
                killTimer = 18 + i * 2
            });
        }
        player=actors[0]; player.blackhat=blackhat;
        lookYaw = 77f; lookPitch = 8f; lookReleased = false;
        if (!blackhat) actors[rng.Next(1,actors.Count)].blackhat=true;
        CreateRoundModels(); phase=Phase.Playing; Notify(blackhat ? "ERES BLACK HAT: sabotea y elimina sin levantar sospechas." : "ERES ANALISTA SOC: completa tareas y encuentra al infiltrado.", 6);
    }
    void Notify(string text, float seconds=4) { message=text; messageTime=seconds; }
    bool Press(Key key) { return Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame; }
    bool Held(Key key) { return Keyboard.current != null && Keyboard.current[key].isPressed; }
    void OnApplicationFocus(bool focused)
    {
        if (!focused && phase == Phase.Playing) lookReleased = true;
    }

    void Update() {
        UpdateFirstPersonInput();
        float dt=Mathf.Min(Time.deltaTime,.05f); messageTime-=dt;
        if (phase==Phase.Meeting) { meetingTime-=dt; if(meetingTime<=0) ResolveMeeting(); return; }
        if (phase == Phase.Task)
        {
            if (Press(Key.Escape))
            {
                phase = Phase.Playing;
                Notify("Tarea interrumpida.");
            }
            else if (!nodes[selectedNode].down)
            {
                TickMinigame(dt);
            }
            return;
        }
        if (phase!=Phase.Playing || lookReleased) return;
        killCooldown=Mathf.Max(0,killCooldown-dt); sabotageCooldown=Mathf.Max(0,sabotageCooldown-dt); spoofTime=Mathf.Max(0,spoofTime-dt);
        Vector2 input=new Vector2((Held(Key.D)||Held(Key.RightArrow)?1:0)-(Held(Key.A)||Held(Key.LeftArrow)?1:0),(Held(Key.S)||Held(Key.DownArrow)?1:0)-(Held(Key.W)||Held(Key.UpArrow)?1:0));
        player.pos=MoveOnMap(player.pos, CameraRelativeMovement(input) * 145 * dt);
        if (Press(Key.E))
        {
            Interact();
            if (phase == Phase.Task) return;
        }
        if (Press(Key.R) && player.alive) Report();
        if (playerBlackhat && player.alive) {
            if (Press(Key.Q)) KillNearest();
            if (Press(Key.F)) Sabotage();
            if (Press(Key.X) && spoofTime<=0) { spoofTime=10; Notify("Spoofing activo durante 10 segundos."); }
        }
        if (phase!=Phase.Playing && phase!=Phase.Task) return;
        UpdateBots(dt);
        if (phase!=Phase.Playing && phase!=Phase.Task) return;
        if (phase!=Phase.Playing && phase!=Phase.Task) return;
        int down=0; foreach(var n in nodes) if(n.down) down++;
        panic=ReglasBreach.ActualizarPanico(panic,down,dt);
        if(panic>=40) { Finish(true,"KERNEL PANIC: tres nodos permanecieron fuera de servicio."); return; }
        CheckWin();
    }
    void Interact() {
        int nearest=-1; float distance=85;
        for(int i=0;i<nodes.Count;i++) { float d=Vector2.Distance(player.pos,nodes[i].pos); if(d<distance){distance=d;nearest=i;} }
        if(nearest<0) { Notify("Acércate a una consola y pulsa E."); return; }
        var n=nodes[nearest]; selectedNode=nearest;
        if(n.down) { if(!player.alive) { Notify("Un proceso zombi no puede reparar nodos."); return; } if(playerBlackhat) { Notify("Los Black Hats no pueden reparar nodos."); return; } n.repair=0; lastRepairFrame=-1; phase=Phase.Task; ReleaseLook(); return; }
        if(playerBlackhat) { Notify("Estás fingiendo trabajar en la consola."); return; }
        if(n.tasks>=3) { Notify("Auditoría de esta consola completada."); return; }
        StartMinigame(n.tasks); phase=Phase.Task; ReleaseLook();
    }
    void UpdateBots(float dt) {
        for(int i=1;i<actors.Count;i++) {
            Actor a=actors[i]; if(!a.alive) continue;
            if (!a.blackhat) {
                foreach (var cuerpo in actors) if (!cuerpo.alive && !cuerpo.expulsado && !cuerpo.reportado && Vector2.Distance(a.pos,cuerpo.posicionCuerpo)<45) {
                    cuerpo.reportado=true; BeginMeeting("INCIDENTE REPORTADO"); return;
                }
            }
            a.moveTimer-=dt; a.killTimer-=dt;
            bool arrived = a.targetNode >= 0 && Vector2.Distance(a.pos, a.target) < 8;
            if (arrived && !a.blackhat)
            {
                Node station = nodes[a.targetNode];
                if (station.down && rng.NextDouble() < .55)
                {
                    station.down = false;
                    Notify(a.name + " restauró " + station.name + ".");
                }
                else if (!station.down && station.tasks < 3 && rng.NextDouble() < .30)
                {
                    station.tasks++;
                    tasksDone++;
                }
            }

            if (arrived || a.moveTimer <= 0)
            {
                a.targetNode = rng.Next(nodes.Count);
                if (!a.blackhat)
                {
                    for (int j = 0; j < nodes.Count; j++)
                    {
                        if (!nodes[j].down || rng.NextDouble() >= .55) continue;
                        a.targetNode = j;
                        break;
                    }
                }

                Vector2 station = nodes[a.targetNode].pos;
                float approach = station.y < MeetingPoint.y ? 52f : -52f;
                a.target = station + new Vector2(UnityEngine.Random.Range(-32f, 32f), approach);
                a.moveTimer = Vector2.Distance(a.pos, a.target) / 80 + 3;
            }
            Vector2 destination = BotDestination(a.pos, a.target);
            a.pos = MoveOnMap(a.pos, Vector2.ClampMagnitude(destination - a.pos, 80 * dt));
            if(a.blackhat && a.killTimer<=0) {
                Actor victim=null; float dist=38;
                foreach(var other in actors) if(other!=a && other.alive && !other.blackhat && Vector2.Distance(a.pos,other.pos)<dist) { victim=other; dist=Vector2.Distance(a.pos,other.pos); }
                if(victim!=null) { Eliminate(victim,a); a.killTimer=28; }
            }
        }
    }
    void Eliminate(Actor victim, Actor attacker) {
        ReproducirSonido(4); victim.posicionCuerpo=victim.pos; victim.alive=false; nodes[victim.node].down=true;
        int culpable=actors.IndexOf(attacker);
        foreach(var testigo in actors) if(testigo!=victim && testigo!=attacker && testigo.alive && Vector2.Distance(testigo.pos,victim.pos)<180) testigo.sospechoso=culpable;
        Notify(nodes[victim.node].name+" está OFFLINE.",6);
    }
    void KillNearest() {
        if(killCooldown>0) { Notify("Exploit disponible en "+Mathf.CeilToInt(killCooldown)+" s."); return; }
        Actor target=null; float dist=55;
        foreach(var a in actors) if(a!=player && a.alive && !a.blackhat && Vector2.Distance(a.pos,player.pos)<dist) { target=a; dist=Vector2.Distance(a.pos,player.pos); }
        if(target==null) { Notify("No hay ningún analista cerca."); return; }
        Eliminate(target,player); killCooldown=28;
    }
    void Sabotage() {
        if(sabotageCooldown>0) { Notify("Sabotaje disponible en "+Mathf.CeilToInt(sabotageCooldown)+" s."); return; }
        int nearest=-1; float dist=float.MaxValue;
        for(int i=0;i<nodes.Count;i++) { float d=Vector2.Distance(player.pos,nodes[i].pos); if(d<dist && !nodes[i].down) { nearest=i; dist=d; } }
        if(nearest<0) { Notify("Todos los nodos ya están caídos."); return; }
        ReproducirSonido(6); nodes[nearest].down=true; sabotageCooldown=35;
        Notify("Malware inyectado: "+nodes[nearest].name+" OFFLINE.");
    }
    void Report() {
        foreach(var a in actors) if(!a.alive && !a.expulsado && !a.reportado && Vector2.Distance(player.pos,a.posicionCuerpo)<75) { a.reportado=true; BeginMeeting("INCIDENTE REPORTADO"); return; }
        if(Vector2.Distance(player.pos,MeetingPoint)<75) { BeginMeeting("COMITÉ DE CRISIS"); return; }
        Notify("Acércate a un cuerpo o a la mesa central para reportar.");
    }
    void BeginMeeting(string heading) { phase=Phase.Meeting; ReleaseLook(); meetingTime=25; meetingVote=-1; message=heading; }
    void ResolveMeeting() {
        if(phase!=Phase.Meeting) return;
        int[] votes=new int[actors.Count]; int abstenciones=0;
        if(player.alive) { if(meetingVote>=0 && meetingVote<actors.Count && actors[meetingVote].alive) votes[meetingVote]++; else abstenciones++; }
        for(int i=1;i<actors.Count;i++) if(actors[i].alive) {
            int vote=-1;
            if(!actors[i].blackhat && actors[i].sospechoso>=0 && actors[actors[i].sospechoso].alive) vote=actors[i].sospechoso;
            else if(rng.NextDouble()<.35) { abstenciones++; continue; }
            else { var options=new List<int>(); for(int j=0;j<actors.Count;j++) if(j!=i && actors[j].alive) options.Add(j); if(options.Count>0) vote=options[rng.Next(options.Count)]; }
            if(vote>=0) votes[vote]++;
        }
        int best=ReglasBreach.ResolverVotacion(votes,abstenciones);
        if(best>=0) { actors[best].alive=false; actors[best].expulsado=true; Notify(actors[best].name+" fue expulsado. "+(actors[best].blackhat?"Era Black Hat.":"Era analista."),6); }
        else Notify("Empate o abstención: nadie fue expulsado.",5);
        foreach(var a in actors) a.sospechoso=-1; phase=Phase.Playing; CheckWin();
    }
    void CheckWin() {
        if(phase!=Phase.Playing && phase!=Phase.Task) return;
        int good=0,bad=0; foreach(var a in actors) if(a.alive) { if(a.blackhat) bad++; else good++; }
        int ganador=ReglasBreach.Ganador(good,bad,tasksDone);
        if(ganador==1) Finish(false,bad==0 ? "Todos los Black Hats fueron expulsados." : "Auditoría de seguridad completada.");
        else if(ganador==2) Finish(true,"Los Black Hats alcanzaron la paridad.");
    }
    void Finish(bool blackhatWin,string reason) { if(phase==Phase.End)return; won=blackhatWin==playerBlackhat; ReleaseLook(); result=(blackhatWin?"VICTORIA BLACK HAT":"VICTORIA SOC")+"\n"+reason; phase=Phase.End; }
    void DrawRect(Rect r, Color c) { Color old=GUI.color; GUI.color=c; GUI.DrawTexture(r,pixel); GUI.color=old; }
    void Text(Rect r,string s,GUIStyle style=null) { GUI.Label(r,s,style??label); }
    void OnGUI() {
        if (phase == Phase.Menu) return;
        SetupStyles(); float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f); if(scale<=0)return;
        Matrix4x4 old=GUI.matrix; GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
        if (phase == Phase.End) DrawRect(new Rect(0,0,1280,720),background);
        if(phase==Phase.End) DrawEnd(); else { DrawGame(); if(phase==Phase.Task) DrawTask(); if(phase==Phase.Meeting) DrawMeeting(); }
        GUI.matrix=old;
    }
    void DrawGame() {
        DrawRect(new Rect(0, 0, 1280, 62), panel);
        DrawRect(new Rect(0, 60, 1280, 2), line);
        Text(new Rect(24, 18, 380, 32), "BREACH  /  PROTOCOLO CERO");
        Text(new Rect(459, 9, 300, 26), "AUDITORÍA   " + tasksDone + " / 12", small);
        ProgressBar(new Rect(460, 37, 350, 5), tasksDone / 12f, cyan);
        Text(new Rect(960, 18, 280, 32), playerBlackhat ? "ROL: BLACK HAT" : "ROL: ANALISTA SOC");
        GUI.BeginGroup(MapFrame);
        DrawWorldLabels();
        GUI.EndGroup();

        NeonFrame(new Rect(1020, 70, 250, 620), cyan, false);
        Text(new Rect(1040, 90, 210, 30), "ESTADO DE NODOS");
        for (int i = 0; i < nodes.Count; i++)
        {
            Node node = nodes[i];
            Color status = node.down ? red : node.color;
            float y = 128 + i * 67;
            DrawRect(new Rect(1035, y, 220, 56), Color.Lerp(panel, status, .065f));
            DrawRect(new Rect(1035, y, 3, 56), status);
            Text(new Rect(1048, y + 4, 197, 22), node.name, small);
            Text(new Rect(1048, y + 22, 197, 18), node.down ? "FUERA DE SERVICIO" : "EN LÍNEA  ·  " + node.tasks + "/3", small);
            ProgressBar(new Rect(1052, y + 44, 182, 3), node.tasks / 3f, status);
        }
        Text(new Rect(1040,425,210,100),"E  INTERACTUAR\nR  REPORTAR / REUNIÓN\n"+(playerBlackhat?"Q  EXPLOIT\nF  MALWARE\nX  SPOOFING":"WASD  MOVER\nRATÓN  MIRAR\nESC  LIBERAR CURSOR"),small);
        if(playerBlackhat) Text(new Rect(1040,540,210,65),"EXPLOIT: "+Mathf.CeilToInt(killCooldown)+"s\nMALWARE: "+Mathf.CeilToInt(sabotageCooldown)+"s",small);
        if(panic>0) Text(new Rect(1040,620,210,50),"KERNEL PANIC\n"+Mathf.CeilToInt(40-panic)+" segundos",label);
        if(messageTime>0) { DrawRect(new Rect(220,636,600,50),new Color(.02f,.04f,.06f,.94f)); Text(new Rect(235,642,570,40),message,center); }
    }
    void DrawMeeting() {
        DrawRect(new Rect(0,0,1280,720),new Color(0,0,0,.8f)); NeonFrame(new Rect(220,60,840,600), cyan);
        Text(new Rect(270,95,730,50),message,title); Text(new Rect(270,155,730,55),"Vota para revocar una credencial. Tiempo restante: "+Mathf.CeilToInt(meetingTime)+" s",label);
        for(int i=0;i<actors.Count;i++) { var a=actors[i]; int x=270+(i%2)*360,y=225+(i/2)*75; DrawRect(new Rect(x,y,340,60),new Color(.09f,.16f,.2f)); DrawRect(new Rect(x+12,y+15,25,25),a.color); Text(new Rect(x+48,y+15,130,35),a.name+(a.alive?"":" · DESCONECTADO"),small); if(a.alive && player.alive && i!=0 && Btn(new Rect(x+205,y+10,120,40),meetingVote==i?"SELECCIONADO":"VOTAR")) meetingVote=i; }
        if(Btn(new Rect(730,530,240,55),"FINALIZAR VOTACIÓN")) ResolveMeeting();
        Text(new Rect(270,535,400,60),player.alive?"Los demás agentes también votarán.":"Como proceso zombi, observas la reunión.",small);
    }
    void DrawEnd() {
        NeonFrame(new Rect(210,125,860,450), won ? cyan : red); Text(new Rect(260,175,760,90),won?"MISIÓN CUMPLIDA":"MISIÓN FALLIDA",title);
        Text(new Rect(260,265,740,100),result,label); Text(new Rect(260,370,740,50),"Auditoría completada: "+tasksDone+" / 12 tareas",label);
        if (Btn(new Rect(260,465,270,55), "VOLVER AL LOBBY"))
        {
            phase = Phase.Menu;
            preGame.ShowLobbyScreen();
        }
    }
}



