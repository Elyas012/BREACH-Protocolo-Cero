using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Prototipo autónomo: no requiere prefabs, escenas ni paquetes adicionales.
public partial class BreachGame : MonoBehaviour
{
    enum Phase { Menu, Sala, Rol, Playing, Task, Meeting, End }
    enum TaskKind { Sql, Firewall, Tls, Logs, Hash, Auth }
    class Actor { public string name; public Vector2 pos, target, posicionCuerpo; public Color color; public bool blackhat, alive = true; public int node; public float moveTimer, killTimer, caminandoHasta; public int direccion, sala, salaCuerpo, sospechoso = -1; public bool reportado, expulsado; }
    class Node { public string name; public Vector2 pos; public bool down; public int tasks; public float repair; public Color color; }
    Phase phase = Phase.Menu;
    readonly List<Actor> actors = new List<Actor>();
    readonly List<Node> nodes = new List<Node>();
    readonly System.Random rng = new System.Random();
    Texture2D pixel;
    GUIStyle label, title, small, button, center;
    Actor player;
    int selectedNode, step, taskTarget, tasksDone, meetingVote = -1;
    float taskTime, panic, messageTime, meetingTime, killCooldown, sabotageCooldown, spoofTime, recargaSpoof;
    int ultimoEncontrado=-1, identidadSuplantada=-1;
    string message = "", taskFeedback = "", result = "", taskCode = "";
    bool playerBlackhat, won, stylesReady;
    readonly string[] names = { "TÚ", "NOVA", "CIPHER", "PIXEL", "BYTE", "ECHO" };
    readonly Color[] colors = { new Color(.2f,.87f,.9f), new Color(.96f,.53f,.35f), new Color(.66f,.48f,.95f), new Color(.92f,.77f,.31f), new Color(.35f,.84f,.55f), new Color(.94f,.49f,.67f) };
    static readonly Color background = new Color(.025f,.045f,.075f), panel = new Color(.055f,.095f,.14f), line = new Color(.16f,.27f,.32f), white = new Color(.84f,.94f,.94f), cyan = new Color(.2f,.9f,.87f), red = new Color(1f,.36f,.35f), amber = new Color(1f,.72f,.3f);
    const float MapW = 1000, MapH = 620;
    Vector2 scroll;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (FindAnyObjectByType<BreachGame>() == null) new GameObject("BREACH Game").AddComponent<BreachGame>(); }
    void Awake() { DontDestroyOnLoad(gameObject); CargarRecursos(); Application.targetFrameRate = 60; pixel = new Texture2D(1,1); pixel.SetPixel(0,0,Color.white); pixel.Apply(); }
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
        ReproducirSonido(2);
        playerBlackhat = blackhat; actors.Clear(); nodes.Clear(); tasksDone = 0; panic = 0; killCooldown = 0; sabotageCooldown = 0; spoofTime = 0; recargaSpoof=0; ultimoEncontrado=-1; identidadSuplantada=-1;
        nodes.Add(new Node { name="BASE DE DATOS", pos=new Vector2(460,300), color=cyan });
        nodes.Add(new Node { name="FIREWALL", pos=new Vector2(460,300), color=amber });
        nodes.Add(new Node { name="AUTENTICACIÓN", pos=new Vector2(460,300), color=new Color(.7f,.55f,1f) });
        nodes.Add(new Node { name="ENERGÍA Y RED", pos=new Vector2(460,300), color=new Color(.4f,.9f,.57f) });
        for(int i=0;i<6;i++) actors.Add(new Actor { name=names[i], color=colors[i], pos=new Vector2(260+i*85,400), sala=i==0 ? 0 : rng.Next(0,6), node=i%4, killTimer=18+i*2 });
        player=actors[0]; player.blackhat=blackhat;
        if (!blackhat) actors[rng.Next(1,actors.Count)].blackhat=true;
        phase=Phase.Playing; Notify(blackhat ? "ERES BLACK HAT: sabotea y elimina sin levantar sospechas." : "ERES ANALISTA SOC: completa tareas y encuentra al infiltrado.", 6);
    }
    void Notify(string text, float seconds=4) { message=text; messageTime=seconds; }
    bool Press(Key key) { return Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame; }
    bool Held(Key key) { return Keyboard.current != null && Keyboard.current[key].isPressed; }
    void Update() {
        if (ProcesarCambioDeSala()) return;
        if (phase==Phase.Playing || phase==Phase.Task || phase==Phase.Meeting) PrepararVistaSala();
        float dt=Time.deltaTime; messageTime-=dt;
        if (phase==Phase.Meeting) { meetingTime-=dt; if(meetingTime<=0) ResolveMeeting(); return; }
        if (phase!=Phase.Playing && phase!=Phase.Task) return;
        killCooldown=Mathf.Max(0,killCooldown-dt); sabotageCooldown=Mathf.Max(0,sabotageCooldown-dt); spoofTime=Mathf.Max(0,spoofTime-dt); recargaSpoof=Mathf.Max(0,recargaSpoof-dt);
        if (phase==Phase.Task) {
            taskTime+=dt;
            if (Press(Key.Escape)) { phase=Phase.Playing; Notify("Tarea interrumpida."); }
        } else if (!selectorSalas) {
            Vector2 input=new Vector2((Held(Key.D)||Held(Key.RightArrow)?1:0)-(Held(Key.A)||Held(Key.LeftArrow)?1:0),(Held(Key.S)||Held(Key.DownArrow)?1:0)-(Held(Key.W)||Held(Key.UpArrow)?1:0));
            ActualizarDireccion(player, input); player.pos=Clamp(player.pos+input.normalized*145*dt);
            if (Press(Key.E)) Interact();
            if (phase==Phase.Playing && Press(Key.R) && player.alive) Report();
            if (phase==Phase.Playing && playerBlackhat && player.alive) {
                for(int i=1;i<actors.Count;i++) if(actors[i].alive && actors[i].sala==player.sala && Vector2.Distance(player.pos,actors[i].pos)<65) ultimoEncontrado=i;
                if (Press(Key.Q)) KillNearest();
                if (Press(Key.F)) Sabotage();
                if (Press(Key.X)) {
                    if (recargaSpoof>0) Notify("Spoofing disponible en "+Mathf.CeilToInt(recargaSpoof)+" s.");
                    else if (ultimoEncontrado<0) Notify("Acércate primero a otro operador para copiar su apariencia.");
                    else { identidadSuplantada=ultimoEncontrado; spoofTime=10; recargaSpoof=45; Notify("Identidad suplantada durante 10 segundos."); }
                }
            }
        }
        if (phase!=Phase.Playing && phase!=Phase.Task) return;
        UpdateBots(dt);
        if (phase!=Phase.Playing && phase!=Phase.Task) return;
        if (phase==Phase.Task) ActualizarTarea(dt);
        if (phase!=Phase.Playing && phase!=Phase.Task) return;
        int down=0; foreach(var n in nodes) if(n.down) down++;
        panic=ReglasBreach.ActualizarPanico(panic,down,dt);
        if(panic>=40) { Finish(true,"KERNEL PANIC: tres nodos permanecieron fuera de servicio."); return; }
        CheckWin();
    }
    void ActualizarTarea(float dt) {
        Node n=nodes[selectedNode];
        if (step==-1) {
            if (!n.down || !player.alive) { phase=Phase.Playing; Notify(n.down ? "La reparación fue interrumpida." : "El nodo ya fue restaurado."); return; }
            bool presionado=BotonReparacionPresionado();
            n.repair=ReglasBreach.ActualizarReparacion(n.repair,dt,presionado);
            if(n.repair>=12) { ReproducirSonido(5); ActivarEfecto(2,selectedNode); n.down=false; phase=Phase.Playing; Notify(n.name+" restaurado."); }
        } else if (n.down || n.tasks>=3 || playerBlackhat) {
            phase=Phase.Playing; Notify(n.down ? "La consola está fuera de servicio." : "La auditoría de esta consola ya finalizó.");
        }
    }
    bool BotonReparacionPresionado() {
        if (Mouse.current==null || !Mouse.current.leftButton.isPressed) return false;
        float escala=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        if (escala<=0) return false;
        Vector2 raton=Mouse.current.position.ReadValue();
        float x=(raton.x-(Screen.width-1280*escala)/2f)/escala;
        float y=(Screen.height-raton.y-(Screen.height-720*escala)/2f)/escala;
        return new Rect(350,320,580,65).Contains(new Vector2(x,y));
    }
    Vector2 Clamp(Vector2 p) { return new Vector2(Mathf.Clamp(p.x,35,965),Mathf.Clamp(p.y,35,585)); }
    void Interact() {
        if (Vector2.Distance(player.pos, puertaSala)<85) { selectorSalas=true; return; }
        int nearest=-1; float distance=85;
        for(int i=0;i<nodes.Count;i++) { if (SalaDelNodo(i)!=player.sala) continue; float d=Vector2.Distance(player.pos,nodes[i].pos); if(d<distance){distance=d;nearest=i;} }
        if(nearest<0) { Notify("Acércate a una consola y pulsa E."); return; }
        var n=nodes[nearest]; selectedNode=nearest;
        if(n.down) { if(!player.alive) { Notify("Un proceso zombi no puede reparar nodos."); return; } if(playerBlackhat) { Notify("Los Black Hats no pueden reparar nodos."); return; } n.repair=0; step=-1; taskTime=0; phase=Phase.Task; return; }
        if(playerBlackhat) { Notify("Estás fingiendo trabajar en la consola."); return; }
        if(n.tasks>=3) { Notify("Auditoría de esta consola completada."); return; }
        step=0; taskTime=0; taskFeedback=""; taskTarget=rng.Next(0,3); taskCode=rng.Next(1000,9999).ToString(); phase=Phase.Task;
    }
    void UpdateBots(float dt) {
        for(int i=1;i<actors.Count;i++) {
            Actor a=actors[i]; if(!a.alive) continue;
            if (!a.blackhat) {
                foreach (var cuerpo in actors) if (!cuerpo.alive && !cuerpo.expulsado && !cuerpo.reportado && cuerpo.salaCuerpo==a.sala && Vector2.Distance(a.pos,cuerpo.posicionCuerpo)<45) {
                    cuerpo.reportado=true; BeginMeeting("INCIDENTE REPORTADO"); return;
                }
            }
            a.moveTimer-=dt; a.killTimer-=dt;
            if(a.moveTimer<=0 || Vector2.Distance(a.pos,a.target)<8) {
                a.moveTimer=5+UnityEngine.Random.value*5;
                if (rng.NextDouble()<.38) {
                    int siguiente=rng.Next(6);
                    if(!a.blackhat && rng.NextDouble()<.4) for(int j=0;j<nodes.Count;j++) if(nodes[j].down) { siguiente=SalaDelNodo(j); break; }
                    a.sala=siguiente; a.pos=new Vector2(500,480);
                }
                int nodo=NodoDeSala(a.sala);
                if(!a.blackhat && nodo>=0 && Vector2.Distance(a.pos,nodes[nodo].pos)<100) {
                    if(nodes[nodo].down && rng.NextDouble()<.55) { nodes[nodo].down=false; Notify(nodes[nodo].name+" restaurado."); }
                    else if(!nodes[nodo].down && nodes[nodo].tasks<3 && rng.NextDouble()<.35) { nodes[nodo].tasks++; tasksDone++; }
                }
                a.target=nodo>=0 && rng.NextDouble()<.65 ? nodes[nodo].pos+new Vector2(UnityEngine.Random.Range(-40f,40f),UnityEngine.Random.Range(-35f,35f)) : new Vector2(UnityEngine.Random.Range(150f,850f),UnityEngine.Random.Range(170f,460f));
            }
            ActualizarDireccion(a, a.target-a.pos); a.pos=Vector2.MoveTowards(a.pos,a.target,80*dt);
            if(a.blackhat && a.killTimer<=0) {
                Actor victim=null; float dist=38;
                foreach(var other in actors) if(other!=a && other.alive && !other.blackhat && other.sala==a.sala && Vector2.Distance(a.pos,other.pos)<dist) { victim=other; dist=Vector2.Distance(a.pos,other.pos); }
                if(victim!=null) { Eliminate(victim,a); a.killTimer=28; }
            }
        }
    }
    void Eliminate(Actor victim, Actor attacker) {
        ReproducirSonido(4); ActivarEfecto(0,victim.node); victim.posicionCuerpo=victim.pos; victim.salaCuerpo=victim.sala; victim.alive=false; nodes[victim.node].down=true;
        int culpable=attacker==player && spoofTime>0 && identidadSuplantada>=0 ? identidadSuplantada : actors.IndexOf(attacker);
        foreach(var testigo in actors) if(testigo!=victim && testigo!=attacker && testigo.alive && testigo.sala==victim.sala && Vector2.Distance(testigo.pos,victim.pos)<180) testigo.sospechoso=culpable;
        Notify(nodes[victim.node].name+" está OFFLINE.",6);
    }
    void KillNearest() {
        if(killCooldown>0) { Notify("Exploit disponible en "+Mathf.CeilToInt(killCooldown)+" s."); return; }
        Actor target=null; float dist=55;
        foreach(var a in actors) if(a!=player && a.alive && !a.blackhat && a.sala==player.sala && Vector2.Distance(a.pos,player.pos)<dist) { target=a; dist=Vector2.Distance(a.pos,player.pos); }
        if(target==null) { Notify("No hay ningún analista cerca."); return; }
        Eliminate(target,player); killCooldown=28;
    }
    void Sabotage() {
        if(sabotageCooldown>0) { Notify("Sabotaje disponible en "+Mathf.CeilToInt(sabotageCooldown)+" s."); return; }
        int nodo=NodoDeSala(player.sala);
        if(nodo<0) { Notify("Esta sala no tiene un nodo para sabotear."); return; }
        if(nodes[nodo].down) { Notify("El nodo de esta sala ya está caído."); return; }
        ReproducirSonido(6); ActivarEfecto(0,nodo); nodes[nodo].down=true; sabotageCooldown=35; Notify("Malware inyectado: "+nodes[nodo].name+" OFFLINE.");
    }
    void Report() {
        foreach(var a in actors) if(!a.alive && !a.reportado && !a.expulsado && a.salaCuerpo==player.sala && Vector2.Distance(player.pos,a.posicionCuerpo)<75) { a.reportado=true; BeginMeeting("INCIDENTE REPORTADO"); return; }
        if(player.sala==0 && Vector2.Distance(player.pos,puntoReunion)<100) { BeginMeeting("COMITÉ DE CRISIS"); return; }
        Notify("Acércate a un cuerpo o a la mesa central para reportar.");
    }
    void BeginMeeting(string heading) { selectorSalas=false; ReproducirSonido(9); phase=Phase.Meeting; meetingTime=25; meetingVote=-1; message=heading; }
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
    void Finish(bool blackhatWin,string reason) { if(phase==Phase.End)return; selectorSalas=false; if (panic>=40) ReproducirSonido(3); won=blackhatWin==playerBlackhat; result=(blackhatWin?"VICTORIA BLACK HAT":"VICTORIA SOC")+"\n"+reason; phase=Phase.End; }
    void DrawRect(Rect r, Color c) { Color old=GUI.color; GUI.color=c; GUI.DrawTexture(r,pixel); GUI.color=old; }
    void Text(Rect r,string s,GUIStyle style=null) { GUI.Label(r,s,style??label); }
    bool Btn(Rect r,string s) { return GUI.Button(r,s,button); }
    void OnGUI() {
        SetupStyles(); float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f); if(scale<=0)return;
        Matrix4x4 old=GUI.matrix; GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
        if ((phase!=Phase.Playing && phase!=Phase.Task && phase!=Phase.Meeting) || !PrepararVistaSala()) DrawRect(new Rect(0,0,1280,720),background);
        if(phase==Phase.Menu) DibujarAcceso(); else if(phase==Phase.Sala) DibujarSala(); else if(phase==Phase.Rol) DibujarRol(); else if(phase==Phase.End) DrawEnd(); else { DrawGame(); if(selectorSalas && phase==Phase.Playing) DibujarSelectorSalas(); if(phase==Phase.Task) DrawTask(); if(phase==Phase.Meeting) DrawMeeting(); }
        GUI.matrix=old;
    }
    void DrawMenu() {
        DrawRect(new Rect(75,80,7,500),cyan); Text(new Rect(110,100,900,55),"BREACH  /  PROTOCOLO CERO",title);
        Text(new Rect(112,160,720,70),"DEDUCCIÓN SOCIAL  ·  CIBERSEGURIDAD  ·  SUPERVIVENCIA",label);
        Text(new Rect(112,225,650,95),"Una infraestructura crítica. Un infiltrado. Cada baja puede derribar un servicio y acercar al sistema al colapso.",label);
        Text(new Rect(112,332,650,65),"Elige tu rol para una partida local contra bots:",label);
        if(Btn(new Rect(112,395,260,58),"JUGAR COMO ANALISTA")) StartGame(false);
        if(Btn(new Rect(390,395,260,58),"JUGAR COMO BLACK HAT")) StartGame(true);
        Text(new Rect(112,510,850,80),"WASD / flechas: mover   •   E: interactuar   •   R: reportar o reunión\nBlack Hat: Q eliminar  ·  F sabotear  ·  X suplantar",small);
        DrawRect(new Rect(855,110,300,430),panel); Text(new Rect(885,145,230,50),"ESTADO DEL SISTEMA",center);
        for(int i=0;i<4;i++){ DrawRect(new Rect(885,220+i*58,18,18),i==2?red:cyan); Text(new Rect(920,216+i*58,210,30),new[]{"BASE DE DATOS","FIREWALL","AUTENTICACIÓN","ENERGÍA / RED"}[i],small); }
        Text(new Rect(885,470,240,40),"PARTIDA LOCAL / 6 AGENTES",small);
    }
    void DrawGame() {
        DrawRect(new Rect(0,0,1280,62),panel); Text(new Rect(24,17,400,35),"BREACH  /  "+NombreSala(player.sala),label);
        Text(new Rect(460,17,320,35),"AUDITORÍA  "+tasksDone+" / 12",label);
        Text(new Rect(960,17,300,35),playerBlackhat?"ROL: BLACK HAT":"ROL: ANALISTA SOC",label);
        GUI.BeginGroup(new Rect(10,70,1000,620)); DrawMap(); GUI.EndGroup();
        DrawRect(new Rect(1020,70,250,620),panel); Text(new Rect(1040,90,210,30),"ESTADO DE NODOS",label);
        for(int i=0;i<nodes.Count;i++) { Node n=nodes[i]; DrawRect(new Rect(1040,132+i*67,9,34),n.down?red:n.color); Text(new Rect(1058,130+i*67,190,42),n.name+"\n"+(n.down?"OFFLINE":"ONLINE  ·  "+n.tasks+"/3"),small); }
        Text(new Rect(1040,425,210,100),"E  CONSOLA / CAMBIAR SALA\nR  REPORTAR / REUNIÓN\n"+(playerBlackhat?"Q  EXPLOIT\nF  MALWARE\nX  SPOOFING":"WASD  MOVER"),small);
        if(playerBlackhat) Text(new Rect(1040,540,210,65),"EXPLOIT: "+Mathf.CeilToInt(killCooldown)+"s\nMALWARE: "+Mathf.CeilToInt(sabotageCooldown)+"s\nSPOOFING: "+Mathf.CeilToInt(recargaSpoof)+"s",small);
        if(panic>0) Text(new Rect(1040,620,210,50),"KERNEL PANIC\n"+Mathf.CeilToInt(40-panic)+" segundos",label);
        if(messageTime>0) { DrawRect(new Rect(220,636,600,50),new Color(.02f,.04f,.06f,.94f)); Text(new Rect(235,642,570,40),message,center); }
    }
    void DrawMap() {
        DibujarSalaActual();
        int nodo=NodoDeSala(player.sala);
        if(nodo>=0) {
            Node n=nodes[nodo]; DibujarEfecto(nodo);
            if(n.down) { DrawRect(new Rect(n.pos.x-58,n.pos.y-18,116,32),new Color(.38f,.03f,.08f,.9f)); Text(new Rect(n.pos.x-54,n.pos.y-14,108,25),"OFFLINE",center); }
            if(Vector2.Distance(player.pos,n.pos)<85) Text(new Rect(n.pos.x-65,n.pos.y+32,170,28),n.down?"[E] REPARAR":"[E] INTERACTUAR",small);
        }
        if(player.sala==0 && Vector2.Distance(player.pos,puntoReunion)<100) Text(new Rect(puntoReunion.x-70,puntoReunion.y+35,180,28),"[R] REUNIÓN",center);
        Marco(new Rect(puertaSala.x-110,puertaSala.y-25,220,50),colorCian,1);
        Text(new Rect(puertaSala.x-100,puertaSala.y-18,200,35),"[E] CAMBIAR SALA",center);
        for(int i=0;i<actors.Count;i++) {
            Actor a=actors[i]; if(a.expulsado) continue;
            if (!a.alive && !a.reportado && a.salaCuerpo==player.sala) {
                DibujarCuerpo(new Rect(a.posicionCuerpo.x-32,a.posicionCuerpo.y-34,64,64),i);
                Text(new Rect(a.posicionCuerpo.x-35,a.posicionCuerpo.y-48,105,20),a.name+" +",small);
            }
            if(a.sala!=player.sala || (!a.alive && a!=player)) continue;
            bool suplantado=a==player && spoofTime>0 && identidadSuplantada>=0;
            int apariencia=suplantado?identidadSuplantada:i;
            if (!TienePersonajeAnimado(i)) DibujarPersonaje(new Rect(a.pos.x-32,a.pos.y-34,64,64),apariencia,a);
            Text(new Rect(a.pos.x-35,a.pos.y-48,105,20),suplantado?actors[identidadSuplantada].name:a.name,small);
        }
        if(nodes[3].down && !playerBlackhat) DrawRect(new Rect(0,0,1000,620),new Color(.005f,.015f,.03f,.36f));
        if(panic>0) { Marco(new Rect(280,6,440,55),colorRojo,2); Text(new Rect(290,12,420,42),"KERNEL PANIC   00:"+Mathf.CeilToInt(40-panic).ToString("00"),center); }
    }
    void DrawTask() {
        DrawRect(new Rect(0,0,1280,720),new Color(0,0,0,.72f)); DrawRect(new Rect(280,100,720,520),panel);
        Marco(new Rect(280,100,720,520),colorCian,2);
        Node n=nodes[selectedNode]; Text(new Rect(320,130,620,45),step==-1?"REINICIO DE EMERGENCIA":n.name+" / AUDITORÍA",title);
        if(step==-1) {
            Text(new Rect(320,220,620,60),"Mantén pulsado el botón hasta restaurar el servicio.",label);
            Rect hold=new Rect(350,320,580,65); GUI.RepeatButton(hold,"MANTENER PARA REINICIAR  ·  "+Mathf.FloorToInt(n.repair)+" / 12 s",button);
            DrawRect(new Rect(350,400,580*Mathf.Clamp01(n.repair/12),12),cyan);
        } else {
            DibujarMinijuego(n);
        }
        if(Btn(new Rect(780,555,170,38),"CERRAR [ESC]")) { phase=Phase.Playing; }
    }
    void DrawMeeting() {
        DrawRect(new Rect(0,0,1280,720),new Color(0,0,0,.86f));
        Marco(new Rect(55,55,1170,600),colorCian,1);
        Marco(new Rect(75,75,1130,44),colorCian,1);
        Text(new Rect(95,84,1060,30),"REUNIÓN DE INCIDENTE",label);
        Text(new Rect(95,130,1060,25),"Equipo · debate de evidencias y votación",small);
        Marco(new Rect(75,170,800,370),colorCian,1);
        Text(new Rect(95,185,700,30),"¿A QUIÉN REVOCARLE EL ACCESO?",label);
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
        Text(new Rect(915,240,265,170),"SISTEMA\n"+message+"\n\nOPERADORES\nAnalicen los nodos caídos y seleccionen un sospechoso.\n\nVOTACIÓN  "+Mathf.CeilToInt(meetingTime)+" s",small);
        if(BotonColor(new Rect(900,485,300,40),"REVOCAR ACCESO",colorRojo)) ResolveMeeting();
        Text(new Rect(95,565,750,55),player.alive?"Selecciona un operador o continúa sin votar.":"Como proceso zombi, observas la reunión.",small);
        if(Btn(new Rect(790,565,400,45),"VOTAR / OMITIR VOTO")) ResolveMeeting();
    }
    void DrawEnd() {
        Encabezado(won?"MISIÓN COMPLETADA":"SISTEMA COMPROMETIDO", "REPORTE DE PARTIDA · PROTOCOLO CERO");
        Marco(new Rect(380,145,520,450),won?colorVerde:colorRojo,2);
        Text(new Rect(410,165,460,60),won?"MISIÓN COMPLETADA":"BRECHA TOTAL",title);
        Avatar(555,230,170,playerBlackhat?colorRojo:new Color(.88f,.95f,.95f),playerBlackhat);
        Text(new Rect(420,415,440,80),result,center);
        Text(new Rect(440,505,400,38),"AUDITORÍA: "+tasksDone+" / 12 TAREAS",center);
        if(BotonColor(new Rect(455,620,370,48),"VOLVER AL ACCESO",colorVerde)) phase=Phase.Menu;
    }
}



