using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Prototipo autÃ³nomo: no requiere prefabs, escenas ni paquetes adicionales.
public partial class BreachGame : MonoBehaviour
{
    enum Phase { Menu, Sala, Rol, Playing, Task, Meeting, End }
    enum TaskKind { Sql, Firewall, Tls, Logs, Hash, Auth }
    class Actor { public string name; public Vector2 pos, target; public Color color; public bool blackhat, alive = true; public int node; public float moveTimer, killTimer; }
    class Node { public string name; public Vector2 pos; public bool down; public int tasks; public float repair; public Color color; }
    Phase phase = Phase.Menu;
    readonly List<Actor> actors = new List<Actor>();
    readonly List<Node> nodes = new List<Node>();
    readonly System.Random rng = new System.Random();
    Texture2D pixel;
    GUIStyle label, title, small, button, center;
    Actor player;
    int selectedNode, step, taskTarget, tasksDone, meetingVote = -1, lastKiller = -1;
    float taskTime, panic, messageTime, meetingTime, killCooldown, sabotageCooldown, spoofTime;
    string message = "", taskFeedback = "", result = "", taskCode = "";
    bool playerBlackhat, won, stylesReady;
    readonly string[] names = { "TÃš", "NOVA", "CIPHER", "PIXEL", "BYTE", "ECHO" };
    readonly Color[] colors = { new Color(.2f,.87f,.9f), new Color(.96f,.53f,.35f), new Color(.66f,.48f,.95f), new Color(.92f,.77f,.31f), new Color(.35f,.84f,.55f), new Color(.94f,.49f,.67f) };
    static readonly Color background = new Color(.025f,.045f,.075f), panel = new Color(.055f,.095f,.14f), line = new Color(.16f,.27f,.32f), white = new Color(.84f,.94f,.94f), cyan = new Color(.2f,.9f,.87f), red = new Color(1f,.36f,.35f), amber = new Color(1f,.72f,.3f);
    const float MapW = 1000, MapH = 620;
    Vector2 scroll;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (FindAnyObjectByType<BreachGame>() == null) new GameObject("BREACH Game").AddComponent<BreachGame>(); }
    void Awake() { Application.targetFrameRate = 60; pixel = new Texture2D(1,1); pixel.SetPixel(0,0,Color.white); pixel.Apply(); }
    void OnDestroy() { if (pixel != null) Destroy(pixel); if (texturaCirculo != null) Destroy(texturaCirculo); }
    void SetupStyles() {
        if (stylesReady) return;
        label = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true, normal = { textColor = white }, wordWrap = true };
        small = new GUIStyle(label) { fontSize = 12 }; title = new GUIStyle(label) { fontSize = 30, fontStyle = FontStyle.Bold };
        center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        button = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold, wordWrap = true };
        stylesReady = true;
    }
    void StartGame(bool blackhat) {
        playerBlackhat = blackhat; actors.Clear(); nodes.Clear(); tasksDone = 0; panic = 0; killCooldown = 0; sabotageCooldown = 0; spoofTime = 0; lastKiller = -1;
        nodes.Add(new Node { name="BASE DE DATOS", pos=new Vector2(160,145), color=cyan });
        nodes.Add(new Node { name="FIREWALL", pos=new Vector2(835,145), color=amber });
        nodes.Add(new Node { name="AUTENTICACIÃ“N", pos=new Vector2(160,480), color=new Color(.7f,.55f,1f) });
        nodes.Add(new Node { name="ENERGÃA Y RED", pos=new Vector2(835,480), color=new Color(.4f,.9f,.57f) });
        for(int i=0;i<6;i++) actors.Add(new Actor { name=names[i], color=colors[i], pos=new Vector2(440+i*24,310), node=i%4, killTimer=18+i*2 });
        player=actors[0]; player.blackhat=blackhat;
        if (!blackhat) actors[rng.Next(1,actors.Count)].blackhat=true;
        phase=Phase.Playing; Notify(blackhat ? "ERES BLACK HAT: sabotea y elimina sin levantar sospechas." : "ERES ANALISTA SOC: completa tareas y encuentra al infiltrado.", 6);
    }
    void Notify(string text, float seconds=4) { message=text; messageTime=seconds; }
    bool Press(Key key) { return Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame; }
    bool Held(Key key) { return Keyboard.current != null && Keyboard.current[key].isPressed; }
    void Update() {
        float dt=Mathf.Min(Time.deltaTime,.05f); messageTime-=dt;
        if (phase==Phase.Meeting) { meetingTime-=dt; if(meetingTime<=0) ResolveMeeting(); return; }
        if (phase==Phase.Task) { taskTime+=dt; if(Press(Key.Escape)) { phase=Phase.Playing; Notify("Tarea interrumpida."); } return; }
        if (phase!=Phase.Playing) return;
        killCooldown=Mathf.Max(0,killCooldown-dt); sabotageCooldown=Mathf.Max(0,sabotageCooldown-dt); spoofTime=Mathf.Max(0,spoofTime-dt);
        Vector2 input=new Vector2((Held(Key.D)||Held(Key.RightArrow)?1:0)-(Held(Key.A)||Held(Key.LeftArrow)?1:0),(Held(Key.S)||Held(Key.DownArrow)?1:0)-(Held(Key.W)||Held(Key.UpArrow)?1:0));
        player.pos=Clamp(player.pos+input.normalized*145*dt);
        if (Press(Key.E)) Interact();
        if (Press(Key.R) && player.alive) Report();
        if (playerBlackhat && player.alive) {
            if (Press(Key.Q)) KillNearest();
            if (Press(Key.F)) Sabotage();
            if (Press(Key.X) && spoofTime<=0) { spoofTime=10; Notify("Spoofing activo durante 10 segundos."); }
        }
        UpdateBots(dt);
        int down=0; foreach(var n in nodes) if(n.down) down++;
        if(down>=3) { panic+=dt; if(panic>=40) Finish(true,"KERNEL PANIC: tres nodos permanecieron fuera de servicio."); } else panic=0;
        CheckWin();
    }
    Vector2 Clamp(Vector2 p) { return new Vector2(Mathf.Clamp(p.x,35,965),Mathf.Clamp(p.y,35,585)); }
    void Interact() {
        int nearest=-1; float distance=85;
        for(int i=0;i<nodes.Count;i++) { float d=Vector2.Distance(player.pos,nodes[i].pos); if(d<distance){distance=d;nearest=i;} }
        if(nearest<0) { Notify("AcÃ©rcate a una consola y pulsa E."); return; }
        var n=nodes[nearest]; selectedNode=nearest;
        if(n.down) { if(!player.alive) { Notify("Un proceso zombi no puede reparar nodos."); return; } if(playerBlackhat) { Notify("Los Black Hats no pueden reparar nodos."); return; } n.repair=0; step=-1; taskTime=0; phase=Phase.Task; return; }
        if(playerBlackhat) { Notify("EstÃ¡s fingiendo trabajar en la consola."); return; }
        if(n.tasks>=3) { Notify("AuditorÃ­a de esta consola completada."); return; }
        step=0; taskTime=0; taskFeedback=""; taskTarget=rng.Next(0,3); taskCode=rng.Next(1000,9999).ToString(); phase=Phase.Task;
    }
    void UpdateBots(float dt) {
        for(int i=1;i<actors.Count;i++) {
            Actor a=actors[i]; if(!a.alive) continue;
            a.moveTimer-=dt; a.killTimer-=dt;
            if(a.moveTimer<=0 || Vector2.Distance(a.pos,a.target)<8) {
                a.moveTimer=3+UnityEngine.Random.value*3;
                int target=rng.Next(nodes.Count);
                if(!a.blackhat) for(int j=0;j<nodes.Count;j++) if(nodes[j].down && rng.NextDouble()<.55) { target=j; break; }
                a.target=nodes[target].pos+new Vector2(UnityEngine.Random.Range(-40f,40f),UnityEngine.Random.Range(-35f,35f));
                if(!a.blackhat && Vector2.Distance(a.pos,nodes[target].pos)<85) {
                    if(nodes[target].down && rng.NextDouble()<.55) { nodes[target].down=false; Notify(a.name+" restaurÃ³ "+nodes[target].name+"."); }
                    else if(!nodes[target].down && nodes[target].tasks<3 && rng.NextDouble()<.30) { nodes[target].tasks++; tasksDone++; }
                }
            }
            a.pos=Vector2.MoveTowards(a.pos,a.target,80*dt);
            if(a.blackhat && a.killTimer<=0) {
                Actor victim=null; float dist=38;
                foreach(var other in actors) if(other!=a && other.alive && !other.blackhat && Vector2.Distance(a.pos,other.pos)<dist) { victim=other; dist=Vector2.Distance(a.pos,other.pos); }
                if(victim!=null) { Eliminate(victim,a); a.killTimer=28; }
            }
        }
    }
    void Eliminate(Actor victim, Actor attacker) {
        victim.alive=false; nodes[victim.node].down=true; lastKiller=actors.IndexOf(attacker);
        Notify(victim.name+" fue desconectado. "+nodes[victim.node].name+" estÃ¡ OFFLINE.",6);
    }
    void KillNearest() {
        if(killCooldown>0) { Notify("Exploit disponible en "+Mathf.CeilToInt(killCooldown)+" s."); return; }
        Actor target=null; float dist=55;
        foreach(var a in actors) if(a!=player && a.alive && !a.blackhat && Vector2.Distance(a.pos,player.pos)<dist) { target=a; dist=Vector2.Distance(a.pos,player.pos); }
        if(target==null) { Notify("No hay ningÃºn analista cerca."); return; }
        Eliminate(target,player); killCooldown=28;
    }
    void Sabotage() {
        if(sabotageCooldown>0) { Notify("Sabotaje disponible en "+Mathf.CeilToInt(sabotageCooldown)+" s."); return; }
        int nearest=0; float dist=float.MaxValue; for(int i=0;i<nodes.Count;i++) { float d=Vector2.Distance(player.pos,nodes[i].pos); if(d<dist&&!nodes[i].down) {nearest=i;dist=d;} }
        if(dist==float.MaxValue) { Notify("Todos los nodos ya estÃ¡n caÃ­dos."); return; }
        nodes[nearest].down=true; sabotageCooldown=35; Notify("Malware inyectado: "+nodes[nearest].name+" OFFLINE.");
    }
    void Report() {
        foreach(var a in actors) if(!a.alive && Vector2.Distance(player.pos,a.pos)<75) { BeginMeeting("INCIDENTE REPORTADO"); return; }
        if(Vector2.Distance(player.pos,new Vector2(500,310))<75) { BeginMeeting("COMITÃ‰ DE CRISIS"); return; }
        Notify("AcÃ©rcate a un cuerpo o a la mesa central para reportar.");
    }
    void BeginMeeting(string heading) { phase=Phase.Meeting; meetingTime=25; meetingVote=-1; message=heading; }
    void ResolveMeeting() {
        if(phase!=Phase.Meeting) return;
        int[] votes=new int[actors.Count];
        if(meetingVote>=0 && meetingVote<actors.Count && actors[meetingVote].alive) votes[meetingVote]++;
        for(int i=1;i<actors.Count;i++) if(actors[i].alive) {
            int vote=-1;
            if(!actors[i].blackhat && lastKiller>0 && actors[lastKiller].alive && rng.NextDouble()<.55) vote=lastKiller;
            else { var options=new List<int>(); for(int j=0;j<actors.Count;j++) if(j!=i && actors[j].alive) options.Add(j); if(options.Count>0) vote=options[rng.Next(options.Count)]; }
            if(vote>=0) votes[vote]++;
        }
        int best=-1,max=0; bool tie=false; for(int i=0;i<votes.Length;i++) { if(votes[i]>max){max=votes[i];best=i;tie=false;} else if(votes[i]==max && max>0) tie=true; }
        if(best>=0&&!tie) { actors[best].alive=false; Notify(actors[best].name+" fue expulsado. "+(actors[best].blackhat?"Era Black Hat.":"Era analista."),6); }
        else Notify("Empate: nadie fue expulsado.",5);
        lastKiller=-1; phase=Phase.Playing; CheckWin();
    }
    void CheckWin() {
        if(phase!=Phase.Playing) return;
        int good=0,bad=0; foreach(var a in actors) if(a.alive) { if(a.blackhat) bad++; else good++; }
        if(bad==0) Finish(false,"Todos los Black Hats fueron expulsados.");
        else if(bad>=good) Finish(true,"Los Black Hats alcanzaron la paridad.");
        else if(tasksDone>=12) Finish(false,"AuditorÃ­a de seguridad completada.");
    }
    void Finish(bool blackhatWin,string reason) { if(phase==Phase.End)return; won=blackhatWin==playerBlackhat; result=(blackhatWin?"VICTORIA BLACK HAT":"VICTORIA SOC")+"\n"+reason; phase=Phase.End; }
    void DrawRect(Rect r, Color c) { Color old=GUI.color; GUI.color=c; GUI.DrawTexture(r,pixel); GUI.color=old; }
    void Text(Rect r,string s,GUIStyle style=null) { GUI.Label(r,s,style??label); }
    bool Btn(Rect r,string s) { return GUI.Button(r,s,button); }
    void OnGUI() {
        SetupStyles(); float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f); if(scale<=0)return;
        Matrix4x4 old=GUI.matrix; GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
        DrawRect(new Rect(0,0,1280,720),background);
        if(phase==Phase.Menu) DibujarAcceso(); else if(phase==Phase.Sala) DibujarSala(); else if(phase==Phase.Rol) DibujarRol(); else if(phase==Phase.End) DrawEnd(); else { DrawGame(); if(phase==Phase.Task) DrawTask(); if(phase==Phase.Meeting) DrawMeeting(); }
        GUI.matrix=old;
    }
    void DrawMenu() {
        DrawRect(new Rect(75,80,7,500),cyan); Text(new Rect(110,100,900,55),"BREACH  /  PROTOCOLO CERO",title);
        Text(new Rect(112,160,720,70),"DEDUCCIÃ“N SOCIAL  Â·  CIBERSEGURIDAD  Â·  SUPERVIVENCIA",label);
        Text(new Rect(112,225,650,95),"Una infraestructura crÃ­tica. Un infiltrado. Cada baja puede derribar un servicio y acercar al sistema al colapso.",label);
        Text(new Rect(112,332,650,65),"Elige tu rol para una partida local contra bots:",label);
        if(Btn(new Rect(112,395,260,58),"JUGAR COMO ANALISTA")) StartGame(false);
        if(Btn(new Rect(390,395,260,58),"JUGAR COMO BLACK HAT")) StartGame(true);
        Text(new Rect(112,510,850,80),"WASD / flechas: mover   â€¢   E: interactuar   â€¢   R: reportar o reuniÃ³n\nBlack Hat: Q eliminar  Â·  F sabotear  Â·  X suplantar",small);
        DrawRect(new Rect(855,110,300,430),panel); Text(new Rect(885,145,230,50),"ESTADO DEL SISTEMA",center);
        for(int i=0;i<4;i++){ DrawRect(new Rect(885,220+i*58,18,18),i==2?red:cyan); Text(new Rect(920,216+i*58,210,30),new[]{"BASE DE DATOS","FIREWALL","AUTENTICACIÃ“N","ENERGÃA / RED"}[i],small); }
        Text(new Rect(885,470,240,40),"PARTIDA LOCAL / 6 AGENTES",small);
    }
    void DrawGame() {
        DrawRect(new Rect(0,0,1280,62),panel); Text(new Rect(24,17,400,35),"BREACH  /  PROTOCOLO CERO",label);
        Text(new Rect(460,17,320,35),"AUDITORÃA  "+tasksDone+" / 12",label);
        Text(new Rect(960,17,300,35),playerBlackhat?"ROL: BLACK HAT":"ROL: ANALISTA SOC",label);
        GUI.BeginGroup(new Rect(10,70,1000,620)); DrawMap(); GUI.EndGroup();
        DrawRect(new Rect(1020,70,250,620),panel); Text(new Rect(1040,90,210,30),"ESTADO DE NODOS",label);
        for(int i=0;i<nodes.Count;i++) { Node n=nodes[i]; DrawRect(new Rect(1040,132+i*67,9,34),n.down?red:n.color); Text(new Rect(1058,130+i*67,190,42),n.name+"\n"+(n.down?"OFFLINE":"ONLINE  Â·  "+n.tasks+"/3"),small); }
        Text(new Rect(1040,425,210,100),"E  INTERACTUAR\nR  REPORTAR / REUNIÃ“N\n"+(playerBlackhat?"Q  EXPLOIT\nF  MALWARE\nX  SPOOFING":"WASD  MOVER"),small);
        if(playerBlackhat) Text(new Rect(1040,540,210,65),"EXPLOIT: "+Mathf.CeilToInt(killCooldown)+"s\nMALWARE: "+Mathf.CeilToInt(sabotageCooldown)+"s",small);
        if(panic>0) Text(new Rect(1040,620,210,50),"KERNEL PANIC\n"+Mathf.CeilToInt(40-panic)+" segundos",label);
        if(messageTime>0) { DrawRect(new Rect(220,636,600,50),new Color(.02f,.04f,.06f,.94f)); Text(new Rect(235,642,570,40),message,center); }
    }
    void DrawMap() {
        DrawRect(new Rect(0,0,1000,620),new Color(.025f,.055f,.10f));
        for(int x=0;x<1000;x+=40) for(int y=0;y<620;y+=40)
            if(((x+y)/40)%2==0) DrawRect(new Rect(x,y,40,40),new Color(.04f,.08f,.13f));
        DrawRect(new Rect(0,285,1000,50),new Color(.12f,.19f,.24f));
        for(int x=0;x<1000;x+=65) DrawRect(new Rect(x,309,35,4),new Color(.2f,.36f,.40f));
        foreach(var n in nodes) {
            Color borde=n.down?colorRojo:n.color;
            Rect sala=new Rect(n.pos.x-120,n.pos.y-90,240,180);
            Marco(sala,borde,2);
            DrawRect(new Rect(sala.x+4,sala.y+27,232,2),borde);
            Text(new Rect(sala.x+10,sala.y+5,220,24),n.name,center);
            for(int rack=0;rack<3;rack++) {
                float rx=sala.x+35+rack*61;
                DrawRect(new Rect(rx,sala.y+49,37,90),new Color(.09f,.18f,.22f));
                for(int luz=0;luz<6;luz++) DrawRect(new Rect(rx+6,sala.y+57+luz*12,4,4),n.down?colorRojo:colorVerde);
            }
            Text(new Rect(n.pos.x-70,n.pos.y+52,160,26),n.down?"OFFLINE ? [E] REPARAR":"[E] INTERACTUAR",small);
        }
        Marco(new Rect(380,205,240,72),colorCian,1);
        Text(new Rect(395,218,210,40),"CENTRO DE OPERACIONES",center);
        Marco(new Rect(430,280,140,65),colorCian,1);
        Text(new Rect(442,368,120,35),"REUNI?N [R]",center);
        foreach(var a in actors) {
            Color c=a.color; if(!a.alive)c.a=.4f; if(a==player && spoofTime>0)c=colors[1];
            Avatar(a.pos.x-18,a.pos.y-22,36,c,a.blackhat && (playerBlackhat || !a.alive));
            Text(new Rect(a.pos.x-34,a.pos.y-40,105,20),a.name+(a.alive?"":" ?"),small);
        }
        if(nodes[3].down && !playerBlackhat) {
            DrawRect(new Rect(0,0,1000,620),new Color(.005f,.015f,.03f,.36f));
            Text(new Rect(360,10,350,35),"ENERG?A CR?TICA ? VISIBILIDAD REDUCIDA",small);
        }
        if(panic>0) {
            Marco(new Rect(280,6,440,55),colorRojo,2);
            Text(new Rect(290,12,420,42),"?KERNEL PANIC!   00:"+Mathf.CeilToInt(40-panic).ToString("00"),center);
        }
    }
    void DrawTask() {
        DrawRect(new Rect(0,0,1280,720),new Color(0,0,0,.72f)); DrawRect(new Rect(280,100,720,520),panel);
        Marco(new Rect(280,100,720,520),colorCian,2);
        Node n=nodes[selectedNode]; Text(new Rect(320,130,620,45),step==-1?"REINICIO DE EMERGENCIA":n.name+" / AUDITORÃA",title);
        if(step==-1) {
            Text(new Rect(320,220,620,60),"MantÃ©n pulsado el botÃ³n hasta restaurar el servicio.",label);
            Rect hold=new Rect(350,320,580,65); bool held=GUI.RepeatButton(hold,"MANTENER PARA REINICIAR  Â·  "+Mathf.FloorToInt(n.repair)+" / 12 s",button);
            if(held) n.repair+=Time.deltaTime; else n.repair=Mathf.Max(0,n.repair-Time.deltaTime*.3f);
            DrawRect(new Rect(350,400,580*Mathf.Clamp01(n.repair/12),12),cyan);
            if(n.repair>=12) { n.down=false; phase=Phase.Playing; Notify(n.name+" restaurado."); }
        } else {
            TaskKind kind=(TaskKind)((selectedNode*3+n.tasks)%6);
            string prompt=""; string[] options=null; int correct=0;
            switch(kind) {
                case TaskKind.Sql: prompt="BLINDAJE SQL\nSelecciona la consulta parametrizada."; options=new[]{"SELECT * FROM users WHERE id = ' + id","SELECT * FROM users WHERE id = @id","SELECT * FROM users WHERE id = ' OR 1=1"}; correct=1; break;
                case TaskKind.Firewall: prompt="ESCUDO DE PAQUETES\nBloquea la fuente con trÃ¡fico anÃ³malo."; options=new[]{"192.168.1.8  Â·  2 solicitudes/s","10.0.0.4  Â·  1 solicitud/s","203.0.113.9  Â·  9000 solicitudes/s"}; correct=2; break;
                case TaskKind.Tls: prompt="CERTIFICADOS TLS\nSelecciona el certificado vigente."; options=new[]{"Certificado revocado","Certificado vÃ¡lido y confiable","Certificado caducado"}; correct=1; break;
                case TaskKind.Logs: prompt="INSPECCIÃ“N DE LOGS\nIdentifica el evento sospechoso."; options=new[]{"LOGIN_SUCCESS  Â·  1 intento","FILE_READ  Â·  usuario autorizado","FAILED_LOGIN  Â·  50 intentos"}; correct=2; break;
                case TaskKind.Hash: prompt="VERIFICACIÃ“N DE INTEGRIDAD\nOriginal: A7F3-8B12    Descarga: A7F3-8B1F"; options=new[]{"VALIDAR: coinciden","CUARENTENA: no coinciden","IGNORAR el resultado"}; correct=1; break;
                default: prompt="AUTENTICACIÃ“N MULTIFACTOR\nÂ¿CuÃ¡l aÃ±ade un segundo factor?"; options=new[]{"Otra contraseÃ±a igual","ContraseÃ±a + cÃ³digo temporal","Solo el nombre de usuario"}; correct=1; break;
            }
            Text(new Rect(320,205,640,75),prompt,label);
            for(int i=0;i<options.Length;i++) if(Btn(new Rect(330,300+i*60,620,48),options[i])) { if(i==correct) { n.tasks++; tasksDone++; phase=Phase.Playing; Notify("Tarea completada: "+n.name+"."); CheckWin(); } else taskFeedback="Respuesta incorrecta. Analiza la pista y vuelve a intentarlo."; }
            Text(new Rect(330,500,620,45),taskFeedback,small);
        }
        if(Btn(new Rect(780,555,170,38),"CERRAR [ESC]")) phase=Phase.Playing;
    }
    void DrawMeeting() {
        DrawRect(new Rect(0,0,1280,720),new Color(0,0,0,.86f));
        Marco(new Rect(55,55,1170,600),colorCian,1);
        Marco(new Rect(75,75,1130,44),colorCian,1);
        Text(new Rect(95,84,1060,30),"REUNI?N DE INCIDENTE",label);
        Text(new Rect(95,130,1060,25),"Equipo ? debate de evidencias y votaci?n",small);
        Marco(new Rect(75,170,800,370),colorCian,1);
        Text(new Rect(95,185,700,30),"?A QUI?N REVOCARLE EL ACCESO?",label);
        for(int i=0;i<actors.Count;i++) {
            Actor a=actors[i]; float x=95+i*128;
            Marco(new Rect(x,245,112,205),meetingVote==i?colorRojo:line,1);
            Avatar(x+15,270,82,a.color,a.blackhat && playerBlackhat);
            Text(new Rect(x+5,365,102,28),a.name,center);
            if(!a.alive) Text(new Rect(x+5,405,102,25),"DESCONECTADO",small);
            else if(player.alive && i!=0 && Btn(new Rect(x+6,402,100,32),meetingVote==i?"ELEGIDO":"VOTAR")) meetingVote=i;
        }
        Marco(new Rect(895,170,310,370),colorCian,1);
        Text(new Rect(915,185,270,35),"CHAT / EVIDENCIAS",label);
        Text(new Rect(915,240,265,170),"SISTEMA\n"+message+"\n\nOPERADORES\nAnalicen los nodos ca?dos y seleccionen un sospechoso.\n\nVOTACI?N  "+Mathf.CeilToInt(meetingTime)+" s",small);
        if(BotonColor(new Rect(900,485,300,40),"REVOCAR ACCESO",colorRojo)) ResolveMeeting();
        Text(new Rect(95,565,750,55),player.alive?"Selecciona un operador o contin?a sin votar.":"Como proceso zombi, observas la reuni?n.",small);
        if(Btn(new Rect(790,565,400,45),"VOTAR / OMITIR VOTO")) ResolveMeeting();
    }
    void DrawEnd() {
        Encabezado(won?"MISI?N COMPLETADA":"SISTEMA COMPROMETIDO", "REPORTE DE PARTIDA ? PROTOCOLO CERO");
        Marco(new Rect(380,145,520,450),won?colorVerde:colorRojo,2);
        Text(new Rect(410,165,460,60),won?"MISI?N COMPLETADA":"BRECHA TOTAL",title);
        Avatar(555,230,170,playerBlackhat?colorRojo:new Color(.88f,.95f,.95f),playerBlackhat);
        Text(new Rect(420,415,440,80),result,center);
        Text(new Rect(440,505,400,38),"AUDITOR?A: "+tasksDone+" / 12 TAREAS",center);
        if(BotonColor(new Rect(455,620,370,48),"VOLVER AL ACCESO",colorVerde)) phase=Phase.Menu;
    }
}



